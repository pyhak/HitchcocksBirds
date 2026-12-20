using System;
using System.Collections.Generic;
using HitchcocksBirds.Core;
using UnityEngine;

namespace HitchcocksBirds.General
{
    // DistantDecoTree models are owned by DecoManager even when the chunk has no tree block.
    // A perch is a point on actual branch geometry, in world coordinates (including floating origin).
    internal static class TreePerches
    {
        const string Tag = "[HB.E6.5] ";
        static int examined, withoutModel, withoutBranch;
        // Branch point rejects: scale/thickness, height band, trunk, flyable/avoid, visible, clear space.
        static readonly int[] branchRejects = new int[6];
        static readonly HashSet<string> reportedModels = new HashSet<string>();

        internal static Transform Model(World world, Vector3i root)
        {
            var deco = DecoManager.Instance;
            var model = deco != null ? deco.GetDecorationTransform(root, false) : null;
            if (model != null) return model;
            var chunk = world.GetChunkFromWorldPos(root.x, root.z);
            var entity = chunk != null ? chunk.GetBlockEntity(root) : null;
            return entity != null ? entity.transform : null;
        }

        // Whether a tree still stands at root, without needing its model transform (which on a listen host
        // exists only near the host's camera). loaded=false: the chunk is not loaded, so nothing is known.
        static readonly List<SBlockPosValue> standingScratch = new List<SBlockPosValue>();
        internal static bool Standing(World world, Vector3i root, out bool loaded)
        {
            var chunk = world.GetChunkFromWorldPos(root.x, root.z) as Chunk;
            loaded = chunk != null;
            if (!loaded) return false;
            var block = world.GetBlock(root);
            if (IsTree(block.Block)) return true;
            if (chunk.GetBlockEntity(root) != null) return true;
            var deco = DecoManager.Instance;
            if (deco == null) return true;          // no decoration store to ask: keep the bird
            deco.GetDecorationsOnChunk(World.toChunkXZ(root.x), World.toChunkXZ(root.z), standingScratch);
            foreach (var d in standingScratch)
                if (d.blockPos == root && IsTree(d.blockValue.Block)) return true;
            return false;
        }

        internal static bool Find(World world, WorldVoxels voxels, Vector3 centre, float min, float max, Cell? avoid,
            out Vector3 at, out Vector3i root, Vector3? restore = null, EntityAlive ignore = null)
        {
            at = Vector3.zero;
            root = default(Vector3i);
            var candidates = new List<SBlockPosValue>();
            var decorations = new List<SBlockPosValue>();
            var deco = DecoManager.Instance;
            for (int cz = World.toChunkXZ(Mathf.FloorToInt(centre.z - max)); cz <= World.toChunkXZ(Mathf.FloorToInt(centre.z + max)); cz++)
                for (int cx = World.toChunkXZ(Mathf.FloorToInt(centre.x - max)); cx <= World.toChunkXZ(Mathf.FloorToInt(centre.x + max)); cx++)
                {
                    var chunk = world.GetChunkSync(cx, cz) as Chunk;
                    if (chunk == null) continue;
                    if (deco != null)
                    {
                        deco.GetDecorationsOnChunk(cx, cz, decorations);
                        candidates.AddRange(decorations);
                    }
                    // Placed/model trees have a block entity even if they are absent from the decoration store.
                    var indexed = chunk.IndexedBlocks["quest_wood_trees"];
                    if (indexed != null)
                        foreach (var local in indexed)
                        {
                            var block = chunk.GetBlock(local);
                            if (IsTree(block.Block) && !block.ischild)
                                candidates.Add(new SBlockPosValue(chunk.ToWorldPos(local), block));
                        }
                    foreach (var e in chunk.blockEntityStubs.list)
                        if (IsTree(e.blockValue.Block) && !e.blockValue.ischild)
                            candidates.Add(new SBlockPosValue(e.pos, e.blockValue));
                }
            candidates.Sort((a, b) => DistanceSquared(a.blockPos, centre).CompareTo(DistanceSquared(b.blockPos, centre)));
            var seen = new HashSet<Vector3i>();
            foreach (var c in candidates)
            {
                var p = c.blockPos;
                if (!IsTree(c.blockValue.Block) || !seen.Add(p)) continue;
                float d = DistanceSquared(p, centre);
                if (d < min * min || d > max * max) continue;
                var model = Model(world, p);
                examined++;
                if (model == null) { withoutModel++; continue; }
                if (!Branch(world, voxels, model, avoid, restore, ignore, out at)) { withoutBranch++; continue; }
                root = p;
                Log.Out(Tag + "tree branch model=" + model.name + " block=" + c.blockValue.Block.GetBlockName() +
                    " root=" + root + " at=" + at.ToString("0.00") + " examined=" + examined + " noModel=" + withoutModel + " noBranch=" + withoutBranch);
                return true;
            }
            Log.Out(Tag + "tree search candidates=" + candidates.Count + " examined=" + examined + " noModel=" + withoutModel + " noBranch=" + withoutBranch +
                " branchRejects scale/height/trunk/flyable/visible/clear=" + string.Join("/", Array.ConvertAll(branchRejects, x => x.ToString())));
            return false;
        }

        static bool IsTree(Block b) { return b is BlockModelTree || b != null && b.shape is BlockShapeDistantDecoTree; }

        static float DistanceSquared(Vector3i p, Vector3 centre)
        {
            float x = p.x + .5f - centre.x, z = p.z + .5f - centre.z;
            return x * x + z * z;
        }

        static bool Branch(World world, WorldVoxels voxels, Transform model, Cell? avoid, Vector3? restore, EntityAlive ignore, out Vector3 result)
        {
            result = Vector3.zero;
            var meshes = model.GetComponentsInChildren<MeshFilter>();
            var lod0 = new HashSet<Renderer>();
            foreach (var lod in model.GetComponentsInChildren<LODGroup>())
            {
                var levels = lod.GetLODs();
                if (levels.Length > 0) foreach (var r in levels[0].renderers) lod0.Add(r);
            }
            Bounds bounds = default(Bounds);
            bool hasBounds = false;
            foreach (var r in model.GetComponentsInChildren<MeshRenderer>())
            {
                if (lod0.Count > 0 && !lod0.Contains(r)) continue;
                if (!hasBounds) { bounds = r.bounds; hasBounds = true; }
                else bounds.Encapsulate(r.bounds);
            }
            if (!hasBounds || bounds.size.y < 4f) return false;
            if (reportedModels.Count < 12 && reportedModels.Add(model.name))
            {
                var info = new List<string>();
                foreach (var filter in meshes)
                {
                    var mesh = filter.sharedMesh;
                    var renderer = filter.GetComponent<MeshRenderer>();
                    if (mesh == null || renderer == null) continue;
                    info.Add(mesh.name + ":readable=" + mesh.isReadable + ":" + string.Join(",", Array.ConvertAll(renderer.sharedMaterials, m => m != null ? m.name : "?")));
                }
                Log.Out(Tag + "tree model " + model.name + " bounds=" + bounds.size.ToString("0.0") + " meshes=" + string.Join(";", info.ToArray()));
            }
            // The highest-detail mesh represents the branch geometry. Lower LODs and billboard
            // impostors may have surfaces at positions where the real tree has no branch.
            float best = float.MaxValue;
            foreach (var filter in meshes)
            {
                var mesh = filter.sharedMesh;
                var renderer = filter.GetComponent<MeshRenderer>();
                if (mesh == null || renderer == null || !renderer.enabled) continue;
                if (lod0.Count > 0 && !lod0.Contains(renderer)) continue;
                float scale = filter.transform.lossyScale.y;
                foreach (var support in BranchMesh.Supports(mesh))
                {
                    if (!BranchSurface.Perchable(support.Thick, support.Over, scale)) { branchRejects[0]++; continue; }
                    var foot = filter.transform.TransformPoint(support.Foot);
                    float relativeHeight = (foot.y - bounds.min.y) / bounds.size.y;
                    if (relativeHeight < .3f || relativeHeight > .85f || foot.y - bounds.min.y < 3f) { branchRejects[1]++; continue; }
                    var horizontal = foot - model.position;
                    horizontal.y = 0;
                    if (horizontal.sqrMagnitude < .8f * .8f) { branchRejects[2]++; continue; }
                    var at = foot + Origin.position + Vector3.up * .05f;
                    float score = restore.HasValue ? Vector3.Distance(restore.Value, at) : Mathf.Abs(relativeHeight - .65f);
                    if (score >= best || restore.HasValue && score > .65f) continue;
                    var cell = CellOf(at);
                    if (avoid.HasValue && avoid.Value.Equals(cell) || !FlightPath.Flyable(voxels, cell)) { branchRejects[3]++; continue; }
                    if (!restore.HasValue && Visible(world, at)) { branchRejects[4]++; continue; }
                    if (!ClearAbove(foot, ignore)) { branchRejects[5]++; continue; }
                    best = score;
                    result = at;
                }
            }
            return best < float.MaxValue;
        }

        static bool ClearAbove(Vector3 foot, EntityAlive ignore)
        {
            var body = foot + Vector3.up * .45f;
            if (ignore == null)
                return !Physics.CheckSphere(body, .22f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) &&
                    !Physics.Linecast(body, foot + Vector3.up * 2f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            foreach (var collider in Physics.OverlapSphere(body, .22f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                if (collider.GetComponentInParent<Entity>() != ignore) return false;
            foreach (var hit in Physics.RaycastAll(body, Vector3.up, 1.55f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                if (hit.collider.GetComponentInParent<Entity>() != ignore) return false;
            return true;
        }

        static bool Visible(World world, Vector3 at)
        {
            foreach (var player in world.Players.list)
            {
                if (player == null || player.IsDead()) continue;
                var head = player.getHeadPosition();
                var delta = at - head;
                if (delta.sqrMagnitude > 150f * 150f) continue;
                // A generous rear hemisphere means the point cannot enter the current view at spawn.
                if (delta.sqrMagnitude > 25f * 25f && Vector3.Dot(delta.normalized, player.GetLookVector()) < -.25f) continue;
                if (!EarlyBird.Hidden(world, head, at)) return true;
            }
            return false;
        }

        internal static Cell CellOf(Vector3 p) { return new Cell(Mathf.FloorToInt(p.x), Mathf.FloorToInt(p.y + .1f), Mathf.FloorToInt(p.z)); }
    }
}
