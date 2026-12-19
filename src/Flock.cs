using System;
using System.Collections.Generic;
using UnityEngine;

namespace HitchcocksBirds
{
    // E1d.2: every vanilla sleeper spawn of the test house (except the E1c area-2 slot) becomes a
    // vulture on a surveyed perch. Birds are spread over three layers: front porch roof, main roof
    // and the low roofs at the back. A (volume, spawn index) slot keeps its perch, also across a
    // save/load (E1d.9 file in the save folder), so a vanilla respawn returns the bird to the same place.
    internal static class Flock
    {
        const string Tag = "[HB.E1d.2] ";
        internal static readonly bool Enabled = Environment.GetEnvironmentVariable("HB_E1D") == "1";
        static readonly string[] Layers = { "porch", "roof", "back" };
        // E1c early bird perch in area 2; keep the flock clear of it.
        static readonly Vector3 Reserved = new Vector3(249.5f, 50.15f, -883.5f);

        struct Perch { public Vector3 point; public int layer; public bool eave; }

        static World current;
        static int prefabId = -1;
        static List<Perch> pool;
        static readonly Dictionary<long, Perch> assigned = new Dictionary<long, Perch>();

        static readonly HashSet<SleeperVolume> early = new HashSet<SleeperVolume>();
        // E1d.4: street eye level in front of the house; targets must be visible from here.
        static readonly Vector3 StreetEye = new Vector3(247.5f, 40.6f, -901f);
        const int MaxArrivals = 2;
        static readonly Dictionary<long, Vector3> pending = new Dictionary<long, Vector3>();
        static readonly Dictionary<long, Vector3> targets = new Dictionary<long, Vector3>();
        static int arrivals;

        internal static void BeginEarly(SleeperVolume v) { early.Add(v); }
        internal static void EndEarly(SleeperVolume v) { early.Remove(v); }

        static void Bind(World world, PrefabInstance p)
        {
            if (ReferenceEquals(world, current) && p.id == prefabId) return;
            current = world;
            prefabId = p.id;
            pool = null;
            complete = false;
            assigned.Clear();
            early.Clear();
            watched.Clear();
            pending.Clear();
            targets.Clear();
            arrivals = 0;
            bound = p;
            LoadSaved(p);
        }

        // E1d.9: perches survive save/load. Vanilla keeps only respawnMap (class + spawn index), so
        // each (volume, index) -> perch is written to a small text file in the save game folder
        // whenever it changes, and read back when the world is bound again.
        const string FileName = "HitchcocksBirds-flock.txt";
        static readonly Dictionary<long, Perch> saved = new Dictionary<long, Perch>();
        static string savePath;

        static string SavePath()
        {
            try
            {
                var dir = GameIO.GetSaveGameDir();
                return string.IsNullOrEmpty(dir) || !System.IO.Directory.Exists(dir) ? null : System.IO.Path.Combine(dir, FileName);
            }
            catch (Exception) { return null; }
        }

        static void LoadSaved(PrefabInstance p)
        {
            saved.Clear();
            savePath = current != null && !current.IsRemote() ? SavePath() : null;
            if (savePath == null || !System.IO.File.Exists(savePath)) { Log.Out(Tag + "saved none"); return; }
            var ci = System.Globalization.CultureInfo.InvariantCulture;
            string prefab = p.prefab.PrefabName + "@" + p.boundingBoxPosition;
            try
            {
                var lines = System.IO.File.ReadAllLines(savePath);
                if (lines.Length == 0 || lines[0] != "prefab " + prefab) { Log.Out(Tag + "saved other"); return; }
                for (int i = 1; i < lines.Length; i++)
                {
                    var f = lines[i].Split(' ');
                    if (f.Length != 6) continue;
                    saved[long.Parse(f[0], ci)] = new Perch {
                        point = new Vector3(float.Parse(f[1], ci), float.Parse(f[2], ci), float.Parse(f[3], ci)),
                        layer = int.Parse(f[4], ci), eave = f[5] == "1" };
                }
            }
            catch (Exception e) { saved.Clear(); Log.Out(Tag + "saved unreadable " + e.GetType().Name); return; }
            Log.Out(Tag + "saved loaded=" + saved.Count);
        }

        static PrefabInstance bound;

        static void Store()
        {
            var p = bound;
            if (savePath == null || p == null) return;
            var ci = System.Globalization.CultureInfo.InvariantCulture;
            var lines = new List<string> { "prefab " + p.prefab.PrefabName + "@" + p.boundingBoxPosition };
            foreach (var pair in assigned)
                lines.Add(pair.Key.ToString(ci) + " " + pair.Value.point.x.ToString("R", ci) + " " +
                    pair.Value.point.y.ToString("R", ci) + " " + pair.Value.point.z.ToString("R", ci) + " " +
                    pair.Value.layer.ToString(ci) + " " + (pair.Value.eave ? "1" : "0"));
            try { System.IO.File.WriteAllLines(savePath, lines.ToArray()); }
            catch (Exception e) { Log.Out(Tag + "store failed " + e.GetType().Name); }
        }

        // E1d.9: restoring a volume must not run before every perch column is loaded, or Choose
        // falls back to the original zombie (seen on the first try right after a load).
        internal static bool Ready(World world, PrefabInstance p)
        {
            Bind(world, p);
            return EnsurePool(world, p) && complete;
        }

        internal static bool HasSaved(SleeperVolume v)
        {
            var p = v.prefabInstance;
            if (p == null || p.id != prefabId) return false;
            long volume = p.sleeperVolumes.IndexOf(v);
            foreach (var key in saved.Keys) if (key >> 16 == volume) return true;
            return false;
        }

        // A saved perch is reused when the pool still has a standable cell there and no other slot
        // took it. While the pool is still partial, an unloaded column cannot be checked: trust it.
        static bool Held(Vector3 point)
        {
            foreach (var a in assigned.Values) if (Flat(a.point - point) < 2f) return true;
            return false;
        }

        static bool Restore(long key, out Perch perch, out string how)
        {
            how = null;
            if (!saved.TryGetValue(key, out perch))
            {
                // A quest reset may pick other spawn indices of the same volume: reuse a saved perch
                // of that volume that no current slot holds.
                bool found = false;
                foreach (var pair in saved)
                    if (pair.Key >> 16 == key >> 16 && !assigned.ContainsKey(pair.Key) && !Held(pair.Value.point))
                    { perch = pair.Value; found = true; break; }
                if (!found) return false;
                how = "saved-volume";
            }
            foreach (var pair in assigned)
                if (pair.Key != key && Flat(pair.Value.point - perch.point) < 2f) { how = "saved-taken"; return false; }
            string ok = how ?? "saved";
            foreach (var c in pool)
                if ((c.point - perch.point).sqrMagnitude < .01f) { how = ok; return true; }
            if (perch.eave)
                foreach (var c in pool)
                    if (Flat(c.point - perch.point) < .1f && Mathf.Abs(c.point.y - perch.point.y) < .6f)
                    { perch.point = c.point; how = ok; return true; }
            if (!complete) { how = "saved-unverified"; return true; }
            how = "saved-gone";
            return false;
        }

        static bool complete;
        static double rebuild;

        // Build from the columns whose colliders are loaded; refresh every 5 s until all are.
        static bool EnsurePool(World world, PrefabInstance p)
        {
            double now = Time.realtimeSinceStartupAsDouble;
            if (pool != null && (complete || now < rebuild)) return pool.Count > 0;
            rebuild = now + 5;
            int unloaded;
            pool = Build(world, p, out unloaded);
            complete = unloaded == 0;
            var counts = new int[Layers.Length];
            foreach (var c in pool) counts[c.layer]++;
            int eaves = 0;
            foreach (var c in pool) if (c.layer == 1 && c.eave) eaves++;
            Log.Out(Tag + "pool porch=" + counts[0] + " roof=" + counts[1] + " back=" + counts[2] +
                " roofEaves=" + eaves + " unloadedColumns=" + unloaded);
            return pool.Count > 0;
        }

        // E1d.3: how many free perches (at most need) the player cannot see from head.
        internal static int HiddenFree(World world, PrefabInstance p, Vector3 head, int need)
        {
            Bind(world, p);
            if (!EnsurePool(world, p)) return 0;
            int found = 0;
            foreach (var c in pool)
            {
                if (Taken(c.point) || !EarlyBird.Hidden(world, head, c.point)) continue;
                if (++found >= need) break;
            }
            return found;
        }

        static bool Taken(Vector3 point)
        {
            if (Flat(point - Reserved) < 2f) return true;
            foreach (var a in assigned.Values) if (Flat(point - a.point) < 2f) return true;
            foreach (var t in targets.Values) if (Flat(point - t) < 2f) return true;
            return false;
        }

        // E1d.4: a free main-roof perch that the street can see, farthest from all others.
        static bool StreetTarget(World w, out Vector3 target)
        {
            target = default(Vector3);
            float best = -1;
            foreach (var c in pool)
            {
                if (c.layer != 1 || !c.eave || Taken(c.point) || !EarlyBird.Visible(w, StreetEye, c.point)) continue;
                float near = Flat(c.point - Reserved);
                foreach (var a in assigned.Values) near = Mathf.Min(near, Flat(c.point - a.point));
                foreach (var t in targets.Values) near = Mathf.Min(near, Flat(c.point - t));
                if (near <= best) continue;
                best = near;
                target = c.point;
            }
            return best > 0;
        }

        // E1d.6: read-only state log of every flock bird (sleep, wake, death, position).
        class Watched { public EntityAlive e; public long key; public string state; }
        static readonly Dictionary<int, Watched> watched = new Dictionary<int, Watched>();
        static double nextWatch;

        internal static bool Owns(PrefabInstance p) { return Enabled && p.id == prefabId && current != null; }
        internal static bool IsBird(int id) { return watched.ContainsKey(id); }

        internal static void Watch()
        {
            if (!Enabled || watched.Count == 0) return;
            double now = Time.realtimeSinceStartupAsDouble;
            if (now < nextWatch) return;
            nextWatch = now + .5;
            var gone = new List<int>();
            foreach (var pair in watched)
            {
                var item = pair.Value;
                var e = item.e;
                bool present = e != null && ReferenceEquals(e.world, current) && ReferenceEquals(current.GetEntity(e.entityId), e);
                string state = e == null ? "null" : e.IsDead() ? "dead" : !present ? "missing" :
                    e.IsSleeping ? "sleeping" : "awake";
                int target = e == null || e.GetAttackTarget() == null ? -1 : e.GetAttackTarget().entityId;
                int health = e == null ? 0 : e.Health;
                string sig = state + "/" + target + "/" + health;
                if (sig == item.state) continue;
                item.state = sig;
                Log.Out("[HB.E1d.6] id=" + pair.Key + " volume=" + (item.key >> 16) + " index=" + (item.key & 0xffff) +
                    " state=" + state + " target=" + target + " health=" + health +
                    (e == null ? "" : " at=" + e.position.ToString("0.0").Replace(" ", "")));
                if (state == "dead" || state == "missing") gone.Add(pair.Key);
            }
            foreach (int id in gone) watched.Remove(id);
            if (now < nextAim) return;
            nextAim = now + 1;
            var player = current == null ? null : current.GetPrimaryPlayer();
            if (player == null) return;
            var line = new System.Text.StringBuilder("[HB.E1d.6] aim eye=");
            line.Append(V(player.getHeadPosition())).Append(" yaw=").Append(player.rotation.y.ToString("0.0"))
                .Append(" pitch=").Append(player.rotation.x.ToString("0.0")).Append(" birds=");
            foreach (var pair in watched)
                if (pair.Value.e != null && !pair.Value.e.IsDead())
                    line.Append(pair.Key).Append('@').Append(V(pair.Value.e.getChestPosition())).Append(';');
            Log.Out(line.ToString());
        }

        static double nextAim;
        static string V(Vector3 v) { return v.ToString("0.0").Replace(" ", ""); }

        internal static void Added(SleeperVolume v, EntityAlive entity, int index)
        {
            Vector3 target;
            var p = v.prefabInstance;
            if (!Enabled || p == null || p.id != prefabId || entity == null) return;
            long key = ((long)p.sleeperVolumes.IndexOf(v) << 16) | (uint)index;
            watched[entity.entityId] = new Watched { e = entity, key = key };
            if (!pending.TryGetValue(key, out target)) return;
            pending.Remove(key);
            Perch from;
            var bird = entity as EntityVulture;
            if (bird == null || !assigned.TryGetValue(key, out from)) { targets.Remove(key); return; }
            var centre = p.boundingBoxPosition.ToVector3() + p.boundingBoxSize.ToVector3() * .5f;
            Arrival.Plan(entity.world, bird, from.point, target, centre, key);
        }

        internal static bool Occupied(Vector3 target, int self)
        {
            foreach (var a in assigned.Values) if (Flat(target - a.point) < 1.5f) return true;
            return false;
        }

        internal static void Landed(long slot, Vector3 at)
        {
            targets.Remove(slot);
            assigned[slot] = new Perch { point = at, layer = 1, eave = true };
            Store();
        }

        internal static int Choose(int original, SleeperVolume v, World world, int index, int birdClass,
            ref Vector3 position)
        {
            var p = v.prefabInstance;
            Bind(world, p);
            int volume = p.sleeperVolumes.IndexOf(v);
            if (volume < 0 || index < 0 || index >= v.spawnPointList.Count) return Keep(original, "scope");
            EntityClass selected;
            if (!EntityClass.list.TryGetValue(original, out selected) || !selected.bIsEnemyEntity)
                return Keep(original, "original");
            if (!EnsurePool(world, p)) return Keep(original, "colliders");
            long key = ((long)volume << 16) | (uint)index;
            Perch perch;
            string how = "same";
            string restored = null;
            if (!assigned.TryGetValue(key, out perch) && Restore(key, out perch, out restored))
            {
                assigned[key] = perch;
                how = restored;
                Store();
            }
            else if (!assigned.TryGetValue(key, out perch))
            {
                // Early volumes: only perches the player cannot see now; fall back to any free one.
                Func<Vector3, bool> ok = null;
                var player = world.GetPrimaryPlayer();
                if (early.Contains(v) && player != null)
                {
                    var head = player.getHeadPosition();
                    ok = point => EarlyBird.Hidden(world, head, point);
                }
                how = ok == null ? "new" : "early";
                if (!Pick(ok, out perch))
                {
                    if (ok == null || !Pick(null, out perch)) return Keep(original, "full");
                    how = "early-visible";
                }
                assigned[key] = perch;
                Vector3 target;
                if (ok != null && how == "early" && arrivals < MaxArrivals && perch.layer == 1 &&
                    !EarlyBird.Visible(world, StreetEye, perch.point) && StreetTarget(world, out target))
                {
                    arrivals++;
                    pending[key] = target;
                    targets[key] = target;
                    how = "early-arrival";
                }
                if (restored != null) how += "/" + restored;
                Store();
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

        static List<Perch> Build(World w, PrefabInstance p, out int unloaded)
        {
            int entity, steep, box;
            var cells = PerchSurvey.Scan(w, p, out entity, out steep, out box, null, out unloaded);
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
                // E1d.5 eave: the roof drops away (or ends) on the street side (-z) and continues
                // on the other side, so chimneys and peaks are not eaves.
                PerchSurvey.Cell south, north;
                bool drop = !cells.TryGetValue(PerchSurvey.Key(c.x, c.z - 1), out south) || south.y < c.y - 1.5f;
                bool behind = cells.TryGetValue(PerchSurvey.Key(c.x, c.z + 1), out north) && north.y > c.y - 1.1f;
                list.Add(new Perch { point = point, layer = layer, eave = drop && behind });
            }
            return list;
        }

        static float Flat(Vector3 d)
        {
            return Mathf.Sqrt(d.x * d.x + d.z * d.z);
        }

        // Least-used layer first (porch, roof, back on ties), then the perch farthest from all others.
        // On the main roof the street half (z <= -877) is tried before the back half.
        static bool Pick(Func<Vector3, bool> ok, out Perch result)
        {
            result = default(Perch);
            var counts = new int[Layers.Length];
            foreach (var a in assigned.Values) counts[a.layer]++;
            var order = new List<int> { 0, 1, 2 };
            order.Sort((x, y) => counts[x] != counts[y] ? counts[x].CompareTo(counts[y]) : x.CompareTo(y));
            foreach (int layer in order)
                for (int pass = layer == 1 ? 0 : 1; pass < 2; pass++)
                {
                    float best = -1;
                    foreach (var c in pool)
                    {
                        if (c.layer != layer || pass == 0 && c.point.z > -877f) continue;
                        if (ok != null && !ok(c.point)) continue;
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
