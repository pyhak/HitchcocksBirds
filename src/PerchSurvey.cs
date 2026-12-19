using System;
using System.Collections.Generic;
using UnityEngine;

namespace HitchcocksBirds
{
    // E1d.1: read-only, one-time survey of house_burnt_01. Lists every sleeper volume and every
    // exposed flat top surface (porch roof, main roof, outbuildings) as height patches. No world,
    // entity or volume state is changed.
    internal static class PerchSurvey
    {
        const string Tag = "[HB.E1d.1] ";
        static World current;
        static bool done;
        static double next;

        internal static void Frame(EntityPlayerLocal player)
        {
            if (Environment.GetEnvironmentVariable("HB_E1C") != "1") return;
            var w = player.world;
            if (w == null || w.IsRemote()) return;
            if (!ReferenceEquals(w, current)) { current = w; done = false; next = 0; }
            double now = Time.realtimeSinceStartupAsDouble;
            if (done || now < next) return;
            next = now + 2;
            try
            {
                var p = GameManager.Instance.GetDynamicPrefabDecorator().GetPrefabFromWorldPos(228, -892);
                if (Diagnostics.Area(p) != 2) return;
                if (!Loaded(w, p)) return;
                done = true;
                Volumes(p);
                Surfaces(w, p);
            }
            catch (Exception ex)
            {
                done = true;
                Log.Out(Tag + "failed reason=" + ex.GetType().Name);
            }
        }

        // The whole footprint has colliders.
        internal static bool Loaded(World w, PrefabInstance p)
        {
            var b = p.boundingBoxPosition;
            var s = p.boundingBoxSize;
            for (int x = 0; x <= s.x; x += 4)
                for (int z = 0; z <= s.z; z += 4)
                    if (!w.IsChunkAreaCollidersLoaded(new Vector3(b.x + x, b.y + s.y, b.z + z))) return false;
            return true;
        }

        static void Volumes(PrefabInstance p)
        {
            Log.Out(Tag + "prefab bounds=" + p.boundingBoxPosition + " size=" + p.boundingBoxSize +
                " volumes=" + p.sleeperVolumes.Count);
            for (int i = 0; i < p.sleeperVolumes.Count; i++)
            {
                var v = p.sleeperVolumes[i];
                Log.Out(Tag + "volume i=" + i + " min=" + v.BoxMin + " max=" + v.BoxMax +
                    " group=" + v.groupName + "/" + v.groupId + " count=" + v.spawnCountMin + "-" + v.spawnCountMax +
                    " points=" + v.spawnPointList.Count + " flags=" + v.flags + " questExclude=" + v.isQuestExclude +
                    " triggeredBy=" + v.TriggeredByIndices.Count);
            }
        }

        internal struct Cell { public int x, z; public float y; public bool slope, roomy; }

        // Shared by E1d.2: exposed top surfaces of the prefab where a sitting vulture fits.
        internal static Dictionary<long, Cell> Scan(World w, PrefabInstance p, out int entity, out int steep,
            out int box, SortedDictionary<int, int> boxY)
        {
            int unloaded;
            return Scan(w, p, out entity, out steep, out box, boxY, out unloaded);
        }

        // unloaded counts columns skipped because their colliders are not loaded yet.
        internal static Dictionary<long, Cell> Scan(World w, PrefabInstance p, out int entity, out int steep,
            out int box, SortedDictionary<int, int> boxY, out int unloaded)
        {
            var b = p.boundingBoxPosition;
            var s = p.boundingBoxSize;
            var cells = new Dictionary<long, Cell>();
            entity = 0; steep = 0; box = 0; unloaded = 0;
            for (int x = 0; x < s.x; x++)
                for (int z = 0; z < s.z; z++)
                {
                    var top = new Vector3(b.x + x + .5f, b.y + s.y + 2, b.z + z + .5f);
                    if (!w.IsChunkAreaCollidersLoaded(top) || !w.IsChunkAreaCollidersLoaded(new Vector3(top.x, b.y, top.z)))
                    { unloaded++; continue; }
                    RaycastHit hit;
                    if (!Physics.Raycast(top - Origin.position, Vector3.down, out hit, s.y + 4,
                        Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) continue;
                    var contact = hit.point + Origin.position;
                    // Ground and anything under one block above it is street, yard or porch floor.
                    if (contact.y < b.y + 2.5f) continue;
                    if (hit.rigidbody != null || hit.collider == null || hit.collider.GetComponentInParent<Entity>() != null)
                    { entity++; continue; }
                    // Up to 45 degrees: a sloped roof is a plausible perch for a bird.
                    if (hit.normal.y < .7f) { steep++; continue; }
                    // Sitting vulture: about 0.6 wide and 0.9 high. roomy = the old 0.8 x 2 clearance.
                    // Lift the box by the slope's rise across its half width so it does not touch the roof.
                    float ny = hit.normal.y;
                    float lift = .3f * Mathf.Sqrt(Mathf.Max(0, 1 - ny * ny)) / ny + .05f;
                    if (Physics.CheckBox(hit.point + Vector3.up * (.45f + lift), new Vector3(.3f, .4f, .3f),
                        Quaternion.identity, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                    {
                        box++;
                        int key = Mathf.FloorToInt(contact.y);
                        int old;
                        if (boxY != null) { boxY.TryGetValue(key, out old); boxY[key] = old + 1; }
                        continue;
                    }
                    bool roomy = !Physics.CheckBox(hit.point + Vector3.up * (1.05f + lift * 4 / 3), new Vector3(.4f, 1f, .4f),
                        Quaternion.identity, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                    cells[Key(x, z)] = new Cell { x = x, z = z, y = contact.y, slope = hit.normal.y < .99f, roomy = roomy };
                }
            return cells;
        }

        static void Surfaces(World w, PrefabInstance p)
        {
            var b = p.boundingBoxPosition;
            int entity, steep, box;
            var boxY = new SortedDictionary<int, int>();
            var cells = Scan(w, p, out entity, out steep, out box, boxY);
            // Flood fill 4-neighbours whose surfaces differ by at most 0.6.
            var seen = new HashSet<long>();
            var patches = new List<string>();
            foreach (var start in cells.Values)
            {
                if (!seen.Add(Key(start.x, start.z))) continue;
                int sloped = 0, roomyCells = 0;
                var queue = new Queue<Cell>();
                queue.Enqueue(start);
                int n = 0, minX = start.x, maxX = start.x, minZ = start.z, maxZ = start.z;
                float minY = start.y, maxY = start.y, sx = 0, sz = 0;
                while (queue.Count > 0)
                {
                    var c = queue.Dequeue();
                    n++; sx += c.x; sz += c.z;
                    if (c.slope) sloped++;
                    if (c.roomy) roomyCells++;
                    minX = Math.Min(minX, c.x); maxX = Math.Max(maxX, c.x);
                    minZ = Math.Min(minZ, c.z); maxZ = Math.Max(maxZ, c.z);
                    minY = Mathf.Min(minY, c.y); maxY = Mathf.Max(maxY, c.y);
                    foreach (var d in new[] { new[] { 1, 0 }, new[] { -1, 0 }, new[] { 0, 1 }, new[] { 0, -1 } })
                    {
                        Cell o;
                        long k = Key(c.x + d[0], c.z + d[1]);
                        if (!seen.Contains(k) && cells.TryGetValue(k, out o) && Mathf.Abs(o.y - c.y) <= 1.1f)
                        { seen.Add(k); queue.Enqueue(o); }
                    }
                }
                patches.Add(minY.ToString("00.00") + "|" + "patch y=" + minY.ToString("0.00") +
                    (maxY - minY > .05f ? "-" + maxY.ToString("0.00") : "") + " cells=" + n + " sloped=" + sloped + " roomy=" + roomyCells +
                    " x=" + (b.x + minX) + ".." + (b.x + maxX) + " z=" + (b.z + minZ) + ".." + (b.z + maxZ) +
                    " centre=(" + (b.x + sx / n + .5f).ToString("0.0") + "," + (b.z + sz / n + .5f).ToString("0.0") + ")");
            }
            patches.Sort(StringComparer.Ordinal);
            Log.Out(Tag + "surfaces cells=" + cells.Count + " entity=" + entity + " steep=" + steep + " box=" + box +
                " patches=" + patches.Count);
            string hist = "";
            foreach (var pair in boxY) hist += " " + pair.Key + ":" + pair.Value;
            Log.Out(Tag + "boxByY" + hist);
            foreach (var line in patches) Log.Out(Tag + line.Substring(line.IndexOf('|') + 1));
        }

        internal static long Key(int x, int z)
        {
            return ((long)x << 32) ^ (uint)z;
        }
    }
}
