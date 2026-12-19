using System;
using System.Collections.Generic;
using UnityEngine;

namespace HitchcocksBirds
{
    // E1d.2: every vanilla sleeper spawn of the test house (except the E1c area-2 slot) becomes a
    // vulture on a surveyed perch. Birds are spread over three layers: front porch roof, main roof
    // and the low roofs at the back. A (volume, spawn index) slot keeps its perch while the world
    // stays loaded, so a vanilla respawn returns the bird to the same place.
    internal static class Flock
    {
        const string Tag = "[HB.E1d.2] ";
        internal static readonly bool Enabled = Environment.GetEnvironmentVariable("HB_E1D") == "1";
        static readonly string[] Layers = { "porch", "roof", "back" };
        // E1c early bird perch in area 2; keep the flock clear of it.
        static readonly Vector3 Reserved = new Vector3(249.5f, 50.15f, -883.5f);

        struct Perch { public Vector3 point; public int layer; }

        static World current;
        static int prefabId = -1;
        static List<Perch> pool;
        static readonly Dictionary<long, Perch> assigned = new Dictionary<long, Perch>();

        internal static int Choose(int original, SleeperVolume v, World world, int index, int birdClass,
            ref Vector3 position)
        {
            var p = v.prefabInstance;
            if (!ReferenceEquals(world, current) || p.id != prefabId)
            {
                current = world;
                prefabId = p.id;
                pool = null;
                assigned.Clear();
            }
            int volume = p.sleeperVolumes.IndexOf(v);
            if (volume < 0 || index < 0 || index >= v.spawnPointList.Count) return Keep(original, "scope");
            EntityClass selected;
            if (!EntityClass.list.TryGetValue(original, out selected) || !selected.bIsEnemyEntity)
                return Keep(original, "original");
            if (pool == null)
            {
                if (!PerchSurvey.Loaded(world, p)) return Keep(original, "colliders");
                pool = Build(world, p);
                var counts = new int[Layers.Length];
                foreach (var c in pool) counts[c.layer]++;
                Log.Out(Tag + "pool porch=" + counts[0] + " roof=" + counts[1] + " back=" + counts[2]);
            }
            long key = ((long)volume << 16) | (uint)index;
            Perch perch;
            string how = "same";
            if (!assigned.TryGetValue(key, out perch))
            {
                if (!Pick(out perch)) return Keep(original, "full");
                assigned[key] = perch;
                how = "new";
            }
            position = perch.point;
            Log.Out(Tag + "replace volume=" + volume + " index=" + index + " original=" + selected.entityClassName +
                " layer=" + Layers[perch.layer] + " slot=" + how + " point=" + perch.point);
            return birdClass;
        }

        static int Keep(int id, string reason)
        {
            Log.Out(Tag + "vanilla reason=" + reason);
            return id;
        }

        static int LayerOf(Vector3 c)
        {
            if (c.y >= 47.5f) return 1;
            if (c.z <= -884f) return 0;
            if (c.z >= -870f) return 2;
            return -1;
        }

        static List<Perch> Build(World w, PrefabInstance p)
        {
            int entity, steep, box;
            var cells = PerchSurvey.Scan(w, p, out entity, out steep, out box, null);
            var b = p.boundingBoxPosition;
            var list = new List<Perch>();
            foreach (var c in cells.Values)
            {
                // Skip lone cells (fence posts, chimney tops): need one neighbour at a similar height.
                bool joined = false;
                foreach (var d in new[] { new[] { 1, 0 }, new[] { -1, 0 }, new[] { 0, 1 }, new[] { 0, -1 } })
                {
                    PerchSurvey.Cell o;
                    if (cells.TryGetValue(PerchSurvey.Key(c.x + d[0], c.z + d[1]), out o) && Mathf.Abs(o.y - c.y) <= 1.1f)
                    { joined = true; break; }
                }
                var point = new Vector3(b.x + c.x + .5f, c.y + .15f, b.z + c.z + .5f);
                int layer = LayerOf(point);
                if (!joined || layer < 0 || Flat(point - Reserved) < 2.5f) continue;
                list.Add(new Perch { point = point, layer = layer });
            }
            return list;
        }

        static float Flat(Vector3 d)
        {
            return Mathf.Sqrt(d.x * d.x + d.z * d.z);
        }

        // Least-used layer first (porch, roof, back on ties), then the perch farthest from all others.
        static bool Pick(out Perch result)
        {
            result = default(Perch);
            var counts = new int[Layers.Length];
            foreach (var a in assigned.Values) counts[a.layer]++;
            var order = new List<int> { 0, 1, 2 };
            order.Sort((x, y) => counts[x] != counts[y] ? counts[x].CompareTo(counts[y]) : x.CompareTo(y));
            foreach (int layer in order)
            {
                float best = -1;
                foreach (var c in pool)
                {
                    if (c.layer != layer) continue;
                    float near = Flat(c.point - Reserved);
                    foreach (var a in assigned.Values) near = Mathf.Min(near, Flat(c.point - a.point));
                    if (near < 2f || near <= best) continue;
                    best = near;
                    result = c;
                }
                if (best > 0) return true;
            }
            return false;
        }
    }
}
