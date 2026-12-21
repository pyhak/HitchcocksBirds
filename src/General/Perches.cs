using System;
using System.Collections.Generic;
using HarmonyLib;
using HitchcocksBirds.Core;
using UnityEngine;

namespace HitchcocksBirds.General
{
    // E2.3: live world voxels for the pure scanner. Never loads chunks.
    internal sealed class WorldVoxels : IVoxels
    {
        readonly World world;
        readonly HashSet<Cell> poles;
        internal WorldVoxels(World world, HashSet<Cell> poles = null) { this.world = world; this.poles = poles; }

        // Name test once per block type (the perch scan visits up to ScanCellsPerStep cells a tick).
        static readonly Dictionary<int, bool> poleTypes = new Dictionary<int, bool>();
        static bool IsPole(Block block)
        {
            bool pole;
            if (!poleTypes.TryGetValue(block.blockID, out pole))
                poleTypes[block.blockID] = pole = NaturePolicy.UtilityPole(block.GetBlockName());
            return pole;
        }

        public bool Loaded(int x, int z) { return world.GetChunkFromWorldPos(x, z) != null; }

        public Vox Get(int x, int y, int z)
        {
            if (y < 0) return Vox.Terrain;
            if (y > 255) return Vox.Air;
            var b = world.GetBlock(x, y, z);
            if (b.isair) return Vox.Air;
            var block = b.Block;
            if (block == null) return Vox.Solid;
            if (poles != null && IsPole(block))
                poles.Add(new Cell(x, y + 1, z));
            return BlockKinds.Kind(false, block.IsCollideMovement, block.shape != null && block.shape.IsTerrain(),
                block.GetBlockName(), block.blockMaterial != null ? block.blockMaterial.id : null);
        }
    }

    // Per-POI perch candidate cache. One scan advances per Tick within the tuning budget; a block change
    // inside a cached box marks it dirty so it is rescanned the next time it is asked for.
    internal static class Perches
    {
        const string Tag = "[HB.E2.3] ";
        const double RetryIncomplete = 2.0;

        sealed class Entry
        {
            internal PerchScan Scan;
            internal HashSet<Cell> Poles;
            internal bool Dirty;
            internal double RetryAt;
        }

        static readonly Dictionary<PoiKey, Entry> cache = new Dictionary<PoiKey, Entry>();
        static readonly Queue<PoiKey> work = new Queue<PoiKey>();
        static readonly Dictionary<PoiKey, double> incompleteLogged = new Dictionary<PoiKey, double>();

        internal static void Install(Harmony harmony)
        {
            harmony.Patch(AccessTools.Method(typeof(GameManager), "ChangeBlocks"),
                postfix: new HarmonyMethod(typeof(Perches), nameof(Changed)));
        }

        internal static HashSet<Cell> Poles(PoiKey key)
        {
            Entry e;
            return cache.TryGetValue(key, out e) && !e.Dirty ? e.Poles : null;
        }

        // Candidates when a complete, clean scan exists; otherwise queues a scan and returns null.
        internal static List<Candidate> Get(World world, PrefabInstance p, double now)
        {
            var key = Poi.Key(p);
            Entry e;
            if (cache.TryGetValue(key, out e) && e.Scan.Phase == PerchScan.State.Done && !e.Dirty) return e.Scan.Found;
            if (e != null && !e.Dirty && e.Scan.Phase != PerchScan.State.Incomplete) return null; // in progress
            if (e != null && now < e.RetryAt) return null;
            var b = p.boundingBoxPosition;
            var s = p.boundingBoxSize;
            var poles = new HashSet<Cell>();
            cache[key] = new Entry
            {
                Poles = poles,
                Scan = new PerchScan(new WorldVoxels(world, poles), new Cell(b.x, b.y, b.z), new Cell(s.x, s.y, s.z), b.y),
                RetryAt = now + RetryIncomplete,
            };
            if (!work.Contains(key)) work.Enqueue(key);
            return null;
        }

        // Advance the oldest queued scan by one budget slice.
        internal static void Tick()
        {
            if (work.Count == 0) return;
            var key = work.Peek();
            Entry e;
            if (!cache.TryGetValue(key, out e)) { work.Dequeue(); return; }
            if (!e.Scan.Step()) return;
            work.Dequeue();
            if (e.Scan.Phase == PerchScan.State.Incomplete)
            {
                double now = Time.realtimeSinceStartupAsDouble, said;
                if (incompleteLogged.TryGetValue(key, out said) && now - said < 60) return;
                incompleteLogged[key] = now;
            }
            Log.Out(Tag + "scan poi=" + key + " " + e.Scan.Summary());
        }

        internal static void Forget(Func<PoiKey, bool> which)
        {
            var drop = new List<PoiKey>();
            foreach (var k in cache.Keys) if (which(k)) drop.Add(k);
            foreach (var k in drop) cache.Remove(k);
        }

        static void Changed(List<BlockChangeInfo> _blocksToChange)
        {
            if (cache.Count == 0 || _blocksToChange == null) return;
            foreach (var c in _blocksToChange)
            {
                Vector3i pos;
                if (c == null || !c.blockValueRef.TryGetBlockPos(out pos)) continue;
                foreach (var e in cache.Values)
                    if (!e.Dirty && e.Scan.Covers(pos.x, pos.y, pos.z)) e.Dirty = true;
            }
        }
    }
}
