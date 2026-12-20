using System;
using System.Collections.Generic;

namespace HitchcocksBirds.Core
{
    // Identity of one POI instance in one world/save. PrefabInstance.id is only unique inside a world,
    // so the save scope is part of the key; name/origin/rotation guard against a different prefab
    // getting the same id (other world, regenerated map).
    internal struct PoiKey : IEquatable<PoiKey>
    {
        internal readonly string World;
        internal readonly int Instance;
        internal readonly string Prefab;
        internal readonly int X, Y, Z;
        internal readonly int Rotation;

        internal PoiKey(string world, int instance, string prefab, int x, int y, int z, int rotation)
        {
            World = world ?? ""; Instance = instance; Prefab = prefab ?? "";
            X = x; Y = y; Z = z; Rotation = rotation & 3;
        }

        public bool Equals(PoiKey o)
        {
            return Instance == o.Instance && X == o.X && Y == o.Y && Z == o.Z && Rotation == o.Rotation &&
                   World == o.World && Prefab == o.Prefab;
        }

        public override bool Equals(object o) { return o is PoiKey && Equals((PoiKey)o); }

        public override int GetHashCode()
        {
            unchecked { return ((Instance * 397 ^ X) * 397 ^ Z) * 397 ^ (World ?? "").GetHashCode(); }
        }

        public override string ToString() { return Prefab + "#" + Instance + "@" + X + "," + Y + "," + Z + "r" + Rotation; }
    }

    // One vanilla enemy slot: volume index in PrefabInstance.sleeperVolumes, spawn point index, and the
    // population generation of that volume (incremented on every observed SleeperVolume.Reset).
    internal struct SlotKey : IEquatable<SlotKey>
    {
        internal readonly PoiKey Poi;
        internal readonly int Volume, Index, Generation;

        internal SlotKey(PoiKey poi, int volume, int index, int generation)
        {
            Poi = poi; Volume = volume; Index = index; Generation = generation;
        }

        public bool Equals(SlotKey o)
        {
            return Volume == o.Volume && Index == o.Index && Generation == o.Generation && Poi.Equals(o.Poi);
        }

        public override bool Equals(object o) { return o is SlotKey && Equals((SlotKey)o); }

        public override int GetHashCode()
        {
            unchecked { return ((Poi.GetHashCode() * 397 ^ Volume) * 397 ^ Index) * 397 ^ Generation; }
        }

        public override string ToString() { return Poi + "/v" + Volume + "i" + Index + "g" + Generation; }
    }

    // Per-POI state. Slot payloads (perch reservations etc.) belong to the caller.
    internal sealed class PoiContext<T> where T : class
    {
        internal readonly PoiKey Key;
        internal double LastActive;
        readonly Dictionary<int, int> generations = new Dictionary<int, int>();
        internal readonly Dictionary<SlotKey, T> Slots = new Dictionary<SlotKey, T>();

        internal PoiContext(PoiKey key, double now) { Key = key; LastActive = now; }

        internal int Generation(int volume)
        {
            int g;
            return generations.TryGetValue(volume, out g) ? g : 0;
        }

        // Generation restored from a save; never moves backwards.
        internal void SetGeneration(int volume, int generation)
        {
            if (generation > Generation(volume)) generations[volume] = generation;
        }

        internal IEnumerable<int> Volumes { get { return generations.Keys; } }

        internal SlotKey Slot(int volume, int index) { return new SlotKey(Key, volume, index, Generation(volume)); }

        // Vanilla SleeperVolume.Reset: a new population. Drops that volume's slots of older generations.
        internal int Reset(int volume)
        {
            int g = Generation(volume) + 1;
            generations[volume] = g;
            var stale = new List<SlotKey>();
            foreach (var s in Slots.Keys) if (s.Volume == volume && s.Generation < g) stale.Add(s);
            foreach (var s in stale) Slots.Remove(s);
            return g;
        }
    }

    // All known POI contexts plus the runtime entity -> slot association.
    internal sealed class PoiRegistry<T> where T : class
    {
        readonly Dictionary<PoiKey, PoiContext<T>> contexts = new Dictionary<PoiKey, PoiContext<T>>();
        readonly Dictionary<int, SlotKey> entities = new Dictionary<int, SlotKey>();
        readonly Dictionary<SlotKey, int> bySlot = new Dictionary<SlotKey, int>();

        internal int Count { get { return contexts.Count; } }
        internal int EntityCount { get { return entities.Count; } }
        internal IEnumerable<PoiContext<T>> All { get { return contexts.Values; } }
        internal IEnumerable<KeyValuePair<int, SlotKey>> Entities { get { return entities; } }

        internal PoiContext<T> Get(PoiKey key, double now)
        {
            PoiContext<T> c;
            if (!contexts.TryGetValue(key, out c)) contexts[key] = c = new PoiContext<T>(key, now);
            c.LastActive = Math.Max(c.LastActive, now);
            return c;
        }

        internal PoiContext<T> Find(PoiKey key)
        {
            PoiContext<T> c;
            return contexts.TryGetValue(key, out c) ? c : null;
        }

        // Runtime entity ids are reused by the game: a new association replaces any older one for the
        // same id and any older entity of the same slot.
        internal void Associate(int entityId, SlotKey slot)
        {
            Forget(entityId);
            int old;
            if (bySlot.TryGetValue(slot, out old)) entities.Remove(old);
            entities[entityId] = slot;
            bySlot[slot] = entityId;
        }

        internal bool SlotOf(int entityId, out SlotKey slot) { return entities.TryGetValue(entityId, out slot); }

        internal bool EntityOf(SlotKey slot, out int entityId) { return bySlot.TryGetValue(slot, out entityId); }

        internal void Forget(int entityId)
        {
            SlotKey s;
            if (!entities.TryGetValue(entityId, out s)) return;
            entities.Remove(entityId);
            bySlot.Remove(s);
        }

        // Observed vanilla reset of one volume: forget its entities, bump its generation.
        internal int Reset(PoiKey key, int volume, double now)
        {
            var drop = new List<int>();
            foreach (var pair in entities)
                if (pair.Value.Poi.Equals(key) && pair.Value.Volume == volume) drop.Add(pair.Key);
            foreach (var id in drop) Forget(id);
            return Get(key, now).Reset(volume);
        }

        // World unload or save switch: everything of that world goes; other worlds untouched.
        internal void ClearWorld(string world)
        {
            world = world ?? "";
            Remove(k => k.World == world);
        }

        // Drop contexts idle longer than ttl that have no associated entity. Returns removed count.
        internal int Evict(double now, double ttl)
        {
            var busy = new HashSet<PoiKey>();
            foreach (var s in entities.Values) busy.Add(s.Poi);
            var idle = new HashSet<PoiKey>();
            foreach (var c in contexts.Values)
                if (!busy.Contains(c.Key) && now - c.LastActive > ttl) idle.Add(c.Key);
            Remove(idle.Contains);
            return idle.Count;
        }

        void Remove(Func<PoiKey, bool> which)
        {
            var keys = new List<PoiKey>();
            foreach (var k in contexts.Keys) if (which(k)) keys.Add(k);
            foreach (var k in keys) contexts.Remove(k);
            var ids = new List<int>();
            foreach (var pair in entities) if (which(pair.Value.Poi)) ids.Add(pair.Key);
            foreach (var id in ids) Forget(id);
        }
    }
}
