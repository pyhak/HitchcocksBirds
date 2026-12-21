using System;
using System.Collections.Generic;
using HarmonyLib;
using HitchcocksBirds.Core;
using UnityEngine;

namespace HitchcocksBirds.General
{
    // E6.5 (with `sources`): a lone biome zombie is created as a bird (Sources.Picked, 1:1 in vanilla's biome
    // budget). When it is added to the world it is placed here:
    //  - Tree / Post: perched (sleeper pose) on a real support near the vanilla spawn point, out of every player's
    //    view, with flyable air above; no support -> the other perch kind -> circling;
    //  - Circle: orbits high over the spawn point until a player comes close, then vanilla AI takes over (it may
    //    dive and attack); rarely calls the existing bounded POI alarm when it dives;
    //  - Hop: perched, and now and then flies (Arrive flight) to another hidden perch nearby.
    // Perched tree birds sometimes make a sound when a player is near. Entities loaded from the save keep their
    // place; airborne ones circle again.
    internal static class Nature
    {
        const string Tag = "[HB.E6.5] ";
        const float SearchMin = 4f, SearchMax = 28f;
        const int Samples = 400;
        const float CircleRadius = 12f, CircleHeight = 16f, CircleSpeed = 4f;
        const float WakeRange = 18f, HopRange = 20f, SoundRange = 30f;
        const double AlarmChance = .15, SoundChance = .3, SettleDelay = 45;

        sealed class Bird
        {
            internal NatureKind Kind;
            internal bool Circling, RestoreSupport;
            internal Vector3 Centre;
            internal Vector3i? TreeRoot;
            internal Transform TreeModel;
            internal Vector3 Rest;
            internal double NextSupportCheck, ReturnAfter;
            internal float Angle, Height, Radius;
            internal double NextHop, NextSound, Last;
            // Circling bird that wanted a perch but found none: search again later (Circle = never).
            internal NatureKind Settle = NatureKind.Circle;
            internal double NextSettle;
        }

        static readonly Dictionary<int, Bird> birds = new Dictionary<int, Bird>();
        static readonly System.Random rng = new System.Random();
        static readonly Dictionary<string, int> counts = new Dictionary<string, int>();
        static double nextSummary;

        internal static void Install(Harmony harmony)
        {
            harmony.Patch(AccessTools.Method(typeof(World), "SpawnEntityInWorld"),
                postfix: new HarmonyMethod(typeof(Nature), nameof(Added)));
            Log.Out(Tag + "ready weights tree=" + NaturePolicy.TreeShare + " post=" + NaturePolicy.PostShare +
                    " circle=" + NaturePolicy.CircleShare + " hop=" + (1 - NaturePolicy.TreeShare - NaturePolicy.PostShare - NaturePolicy.CircleShare).ToString("0.##") +
                    " moving=" + Arrive.Installed);
        }

        internal static void ClearWorld() { birds.Clear(); BranchMesh.Clear(); }

        internal static void Forget(int id) { birds.Remove(id); }

        internal static bool Owns(int id) { return birds.ContainsKey(id); }

        // alpha.4 P4: one bird per perch across spawn sources. Nature birds avoid a cell any bird stands in;
        // a POI slot that allocates a cell a nature bird rests on takes it (the nature bird starts circling
        // and settles elsewhere later). Both only run when a perch is chosen, not per frame.
        static int Occupant(Cell cell)
        {
            foreach (var p in birds)
                if (!p.Value.Circling && TreePerches.CellOf(p.Value.Rest).Equals(cell)) return p.Key;
            return -1;
        }

        static readonly List<Entity> near = new List<Entity>();

        static bool OtherBirdAt(World w, Cell cell)
        {
            near.Clear();
            w.GetEntitiesInBounds(typeof(EntityVulture), new Bounds(new Vector3(cell.X + .5f, cell.Y + .5f, cell.Z + .5f), Vector3.one * 1.6f), near);
            bool any = false;
            foreach (var e in near) if (!e.IsDead() && !birds.ContainsKey(e.entityId)) { any = true; break; }
            near.Clear();
            return any;
        }

        internal static void Yield(World w, Cell cell, string why)
        {
            int id = Occupant(cell);
            if (id < 0) return;
            var b = w.GetEntity(id) as EntityVulture;
            if (b == null || b.IsDead()) { birds.Remove(id); return; }
            // StartCircle moves the bird to its orbit at once: only where no player sees the perch.
            if (Spawner.Visible(w, cell)) { Log.Out(Tag + "yield skipped id=" + id + " at=" + cell + " reason=visible"); return; }
            var n = birds[id];
            Log.Out(Tag + "yield id=" + id + " at=" + cell + " reason=" + why);
            StartCircle(b, new Vector3(b.position.x, w.GetHeight(cell.X, cell.Z), b.position.z), "yield", n.Kind == NatureKind.Circle ? NatureKind.Post : n.Kind);
        }

        internal static bool IsAmbient(EntityVulture b)
        {
            Bird state;
            return birds.TryGetValue(b.entityId, out state) && (state.Circling || b.IsSleeping || Arrive.Flying(b.entityId));
        }

        static void Count(string key)
        {
            int n;
            counts.TryGetValue(key, out n);
            counts[key] = n + 1;
            double now = Time.realtimeSinceStartupAsDouble;
            if (now < nextSummary) return;
            nextSummary = now + 60;
            var parts = new List<string>();
            foreach (var p in counts) parts.Add(p.Key + "=" + p.Value);
            parts.Sort(StringComparer.Ordinal);
            Log.Out(Tag + "summary " + string.Join(" ", parts.ToArray()) + " live=" + birds.Count +
                    " rejects unloaded/bare/other/low/blocked/visible=" + string.Join("/", Array.ConvertAll(Rejects, r => r.ToString())));
        }

        static void Added(Entity _entity)
        {
            try
            {
                var b = _entity as EntityVulture;
                if (b == null || b.world == null || b.world.IsRemote() || b.GetSpawnerSource() != EnumSpawnerSource.Biome) return;
                if (Census.FromSave(b.entityId)) { Restore(b); return; }
                Place(b);
            }
            catch (Exception e) { Log.Warning(Tag + "place failed " + e.Message); }
        }

        static void Restore(EntityVulture b)
        {
            var w = b.world;
            int ground = w.GetHeight(Mathf.FloorToInt(b.position.x), Mathf.FloorToInt(b.position.z));
            if (b.IsSleeping)
            {
                // Saved biome sleepers were placed by the nature module. Wait for decoration models
                // to load before validating their saved support, and keep the same entity.
                double now = Time.timeAsDouble;
                birds[b.entityId] = new Bird { Kind = NatureKind.Post, Rest = b.position, RestoreSupport = true,
                    NextSupportCheck = now + 5, NextHop = now + 90, NextSound = now + 30, Last = now };
                return;
            }
            if (b.position.y - ground < 6f) return;
            StartCircle(b, new Vector3(b.position.x, ground, b.position.z), "restored");
        }

        static void Place(EntityVulture b)
        {
            var w = b.world;
            var kind = NaturePolicy.Choose(rng.NextDouble());
            var voxels = new WorldVoxels(w);
            foreach (var s in NaturePolicy.Order(kind))
            {
                Vector3 at;
                Vector3i? root;
                if (!FindSpot(w, voxels, b.position, s, null, out at, out root)) continue;
                Perch(b, at);
                double now = Time.timeAsDouble;
                birds[b.entityId] = new Bird
                {
                    Kind = kind, Rest = at, TreeRoot = root, TreeModel = root.HasValue ? TreePerches.Model(w, root.Value) : null, NextHop = now + 60 + rng.NextDouble() * 120, NextSound = now + 20 + rng.NextDouble() * 60, Last = now,
                };
                Count(kind + ":" + s);
                Log.Out(Tag + "perch id=" + b.entityId + " kind=" + kind + " support=" + s + " at=" + at.ToString("0.00") + " from=" + b.position.ToString("0"));
                return;
            }
            var ground = b.position;
            StartCircle(b, ground, kind == NatureKind.Circle ? "chosen" : "no-" + kind.ToString().ToLowerInvariant() + "-support", kind);
            Count(kind + ":Circle");
        }

        static void StartCircle(EntityVulture b, Vector3 ground, string why, NatureKind settle = NatureKind.Circle)
        {
            var c = new Bird
            {
                Settle = settle, NextSettle = Time.timeAsDouble + SettleDelay + rng.NextDouble() * SettleDelay,
                Kind = NatureKind.Circle, Circling = true, Centre = ground, Angle = (float)(rng.NextDouble() * Math.PI * 2),
                Height = CircleHeight + (float)rng.NextDouble() * 6f, Radius = CircleRadius + (float)rng.NextDouble() * 6f,
                Last = Time.timeAsDouble,
            };
            birds[b.entityId] = c;
            b.IsSleeperPassive = false;
            b.motion = Vector3.zero;
            b.SetPosition(OrbitPoint(b.world, c));
            Log.Out(Tag + "circle id=" + b.entityId + " why=" + why + " centre=" + ground.ToString("0") + " r=" + c.Radius.ToString("0") + " h=" + c.Height.ToString("0"));
        }

        static Vector3 OrbitPoint(World w, Bird c)
        {
            var p = c.Centre + new Vector3(Mathf.Sin(c.Angle) * c.Radius, 0, Mathf.Cos(c.Angle) * c.Radius);
            p.y = w.GetHeight(Mathf.FloorToInt(p.x), Mathf.FloorToInt(p.z)) + c.Height;
            return p;
        }

        internal static readonly int[] Rejects = new int[6];

        static bool FindSpot(World w, WorldVoxels voxels, Vector3 centre, Support want, Cell? avoid, out Vector3 at, out Vector3i? root)
        {
            root = null;
            at = Vector3.zero;
            if (want == Support.Tree)
            {
                Vector3i tree;
                if (!TreePerches.Find(w, voxels, centre, SearchMin, SearchMax, avoid, out at, out tree)) return false;
                root = tree;
                return true;
            }
            // Visit every nearby column once for thin poles. Keep the wide random fallback.
            bool utility = want == Support.Utility;
            const int side = 21;
            int start = utility ? rng.Next(side * side) : 0;
            for (int i = 0; i < (utility ? side * side : Samples); i++)
            {
                int x, z;
                if (utility)
                {
                    int col = (start + i) % (side * side);
                    int dx = col % side - side / 2, dz = col / side - side / 2;
                    if (dx * dx + dz * dz < SearchMin * SearchMin) continue;
                    x = Mathf.FloorToInt(centre.x) + dx;
                    z = Mathf.FloorToInt(centre.z) + dz;
                }
                else
                {
                    double a = rng.NextDouble() * Math.PI * 2, d = SearchMin + rng.NextDouble() * (SearchMax - SearchMin);
                    x = Mathf.FloorToInt(centre.x + (float)(Math.Sin(a) * d));
                    z = Mathf.FloorToInt(centre.z + (float)(Math.Cos(a) * d));
                }
                if (!voxels.Loaded(x, z)) { Rejects[0]++; continue; }
                int top = w.GetHeight(x, z);
                if (top <= 0 || top >= 250) { Rejects[0]++; continue; }
                var block = w.GetBlock(x, top, z);
                if (block.isair) { Rejects[1]++; continue; }
                string name = block.Block.GetBlockName();
                if (utility ? !NaturePolicy.UtilityPole(name) : NaturePolicy.Classify(name) != Support.Post) { Rejects[2]++; continue; }
                if (!NaturePolicy.TallEnough(want, top - w.GetTerrainHeight(x, z))) { Rejects[3]++; continue; }
                var cell = new Cell(x, top + 1, z);
                if (avoid.HasValue && avoid.Value.Equals(cell)) continue;
                if (!FlightPath.Flyable(voxels, cell)) { Rejects[4]++; continue; }
                if (Spawner.Visible(w, cell)) { Rejects[5]++; continue; }
                if (Occupant(cell) >= 0 || OtherBirdAt(w, cell)) continue;
                at = Spawner.Surface(cell);
                if (NaturePolicy.UtilityPole(name) && !PostUnder(w, at)) continue;
                return true;
            }
            return false;
        }

        static void Perch(EntityAlive b, Vector3 at)
        {
            b.motion = Vector3.zero;
            b.SetPosition(at);
            b.SleeperSpawnPosition = at;
            b.SleeperSpawnLookDir = b.transform.forward;
            b.IsSleeperPassive = true;
            b.TriggerSleeperPose(b.lastSleeperPose, true);
        }

        static EntityPlayer Nearest(World w, Vector3 p, out float dist)
        {
            EntityPlayer best = null;
            dist = float.MaxValue;
            foreach (var pl in w.Players.list)
            {
                if (pl == null || pl.IsDead()) continue;
                float d = Vector3.Distance(pl.position, p);
                if (d < dist) { dist = d; best = pl; }
            }
            return best;
        }

        // Called from Arrive's vulture task prefix. false = handled here (skip vanilla AI this tick).
        internal static bool Tick(EntityVulture b)
        {
            Bird n;
            if (!birds.TryGetValue(b.entityId, out n)) return true;
            if (b.IsDead()) { birds.Remove(b.entityId); return true; }
            var w = b.world;
            double now = Time.timeAsDouble;
            float dist;
            var player = Nearest(w, b.position, out dist);
            if (n.Circling)
            {
                if (player != null && dist < WakeRange || b.GetRevengeTarget() != null)
                {
                    birds.Remove(b.entityId);
                    Log.Out(Tag + "dive id=" + b.entityId + " player=" + dist.ToString("0") + "m");
                    if (rng.NextDouble() < AlarmChance) Alarm.Call(b);
                    return true;
                }
                if (n.Settle != NatureKind.Circle && now >= n.NextSettle && Arrive.Installed && (player == null || dist > SoundRange))
                {
                    n.NextSettle = now + SettleDelay + rng.NextDouble() * SettleDelay * 2;
                    if (Settle(b, n)) return false;
                }
                float dt = Mathf.Min((float)(now - n.Last), .1f);
                n.Last = now;
                n.Angle += dt * CircleSpeed / n.Radius;
                var next = OrbitPoint(w, n);
                var heading = next - b.position;
                if (heading.sqrMagnitude > .01f) b.SetRotation(new Vector3(0, Mathf.Atan2(heading.x, heading.z) * Mathf.Rad2Deg, 0));
                b.motion = Vector3.zero;
                b.SetPosition(Vector3.MoveTowards(b.position, next, Mathf.Max(dt * CircleSpeed * 2f, .05f)));
                return false;
            }
            // The passive flag suppresses vanilla perception, so allow its sleeper perception
            // near a player. A hit or native wake releases the same entity to hostile AI.
            if (!b.IsSleeping) return ReturnWhenCalm(b, n, now);
            n.ReturnAfter = 0;
            if (n.RestoreSupport && now >= n.NextSupportCheck)
            {
                n.RestoreSupport = false;
                Vector3 at;
                Vector3i root;
                // The old record may be a post or a tree. A saved crown-height estimate from an
                // older build must have a nearby measured branch or it cannot remain suspended.
                if (TreePerches.Find(w, new WorldVoxels(w), n.Rest, 0, SearchMax, null, out at, out root, n.Rest, b))
                {
                    n.TreeRoot = root;
                    n.TreeModel = TreePerches.Model(w, root);
                    n.Rest = at;
                    n.Kind = NatureKind.Tree;
                    Perch(b, at);
                }
                else if (!PostUnder(w, n.Rest))
                {
                    b.ConditionalTriggerSleeperWakeUp();
                    StartCircle(b, n.Rest, "saved-support-missing");
                    return false;
                }
            }
            if (n.TreeRoot.HasValue && now >= n.NextSupportCheck)
            {
                n.NextSupportCheck = now + 2;
                bool loaded;
                bool standing = TreePerches.Standing(w, n.TreeRoot.Value, out loaded);
                if (NaturePolicy.TreeSupportLost(loaded, standing))
                {
                    b.IsSleeperPassive = false;
                    b.ConditionalTriggerSleeperWakeUp();
                    StartCircle(b, n.Rest, "tree-lost", NatureKind.Tree);
                    return false;
                }
            }
            b.IsSleeperPassive = player == null || dist > WakeRange;
            if (b.GetRevengeTarget() != null || b.GetAttackTarget() != null)
            {
                b.ConditionalTriggerSleeperWakeUp();
                n.ReturnAfter = now + Arrive.RestDelay;
                return true;
            }
            if (n.TreeRoot.HasValue && (b.position - n.Rest).sqrMagnitude > .04f)
            {
                b.motion = Vector3.zero;
                b.SetPosition(n.Rest);
            }
            if (now >= n.NextSound && player != null && dist < SoundRange)
            {
                n.NextSound = now + 40 + rng.NextDouble() * 80;
                if (rng.NextDouble() < SoundChance) Sound(b);
            }
            if (n.Kind == NatureKind.Hop && now >= n.NextHop && Arrive.Installed && !Arrive.Flying(b.entityId) && (player == null || dist > SoundRange))
            {
                n.NextHop = now + 60 + rng.NextDouble() * 120;
                Hop(b);
            }
            return true;
        }

        // Keep the original perch while vanilla handles pursuit. Never clear a live target.
        static bool ReturnWhenCalm(EntityVulture b, Bird n, double now)
        {
            if (!Config.Current.UseArrival || !Arrive.Installed) { birds.Remove(b.entityId); return true; }
            if (n.ReturnAfter == 0 || b.GetAttackTarget() != null || b.GetRevengeTarget() != null)
                n.ReturnAfter = now + Arrive.RestDelay;
            if (now < n.ReturnAfter) return true;
            n.ReturnAfter = now + Arrive.RestDelay;
            var w = b.world;
            var voxels = new WorldVoxels(w);
            var to = TreePerches.CellOf(n.Rest);
            if (!FlightPath.Flyable(voxels, to) || !Supported(w, n)) return true;
            if (!Arrive.PathBudget()) { n.ReturnAfter = now + 1; return true; }
            var path = FlightPath.Find(voxels, TreePerches.CellOf(b.position), to, 2000);
            if (path == null) return true;
            Arrive.Begin(b, null, path, "nature-return", bird =>
            {
                if (!FlightPath.Flyable(voxels, to) || !Supported(w, n)) return;
                b.ClearTarget();
                Perch(bird, n.Rest);
                n.NextHop = Time.timeAsDouble + 60;
                Log.Out(Tag + "nature-return landed id=" + bird.entityId + " sleeping=" + bird.IsSleeping);
            });
            return false;
        }

        static bool Supported(World w, Bird n)
        {
            if (!n.TreeRoot.HasValue) return PostUnder(w, n.Rest);
            bool loaded;
            return TreePerches.Standing(w, n.TreeRoot.Value, out loaded) && loaded;
        }

        static bool PostUnder(World w, Vector3 at)
        {
            foreach (var hit in Physics.RaycastAll(at - Origin.position + Vector3.up * .2f, Vector3.down, .55f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider.GetComponentInParent<Entity>() != null) continue;
                var below = hit.point + Origin.position - Vector3.up * .05f;
                var block = w.GetBlock(Mathf.FloorToInt(below.x), Mathf.FloorToInt(below.y), Mathf.FloorToInt(below.z));
                if (!block.isair && NaturePolicy.Classify(block.Block.GetBlockName()) == Support.Post) return true;
            }
            return false;
        }

        static void Hop(EntityVulture b)
        {
            var w = b.world;
            var voxels = new WorldVoxels(w);
            var here = new Cell(Mathf.FloorToInt(b.position.x), Mathf.FloorToInt(b.position.y + .2f), Mathf.FloorToInt(b.position.z));
            foreach (var s in NaturePolicy.Order(NatureKind.Hop))
            {
                Vector3 at;
                Vector3i? root;
                if (!FindSpot(w, voxels, b.position, s, here, out at, out root) || Vector3.Distance(b.position, at) > HopRange) continue;
                var to = TreePerches.CellOf(at);
                var path = FlightPath.Find(voxels, here, to);
                if (path == null) continue;
                Log.Out(Tag + "hop id=" + b.entityId + " to=" + to + " support=" + s + " legs=" + path.Count);
                var model = root.HasValue ? TreePerches.Model(w, root.Value) : null;
                Arrive.Begin(b, null, path, "hop", bird =>
                {
                    if (root.HasValue)
                    {
                        bool loaded;
                        bool standing = TreePerches.Standing(w, root.Value, out loaded);
                        if (NaturePolicy.TreeSupportLost(loaded, standing)) return;
                    }
                    Perch(bird, at);
                    Bird n;
                    if (birds.TryGetValue(bird.entityId, out n)) { n.Rest = at; n.TreeRoot = root; n.TreeModel = model; }
                    Log.Out(Tag + "hop landed id=" + bird.entityId + " at=" + at.ToString("0.00"));
                });
                return;
            }
        }

        // A circling bird retries its wanted perch kind around its circle centre and flies there.
        static bool Settle(EntityVulture b, Bird n)
        {
            var w = b.world;
            var voxels = new WorldVoxels(w);
            var here = new Cell(Mathf.FloorToInt(b.position.x), Mathf.FloorToInt(b.position.y + .2f), Mathf.FloorToInt(b.position.z));
            foreach (var s in NaturePolicy.Order(n.Settle))
            {
                Vector3 at;
                Vector3i? root;
                if (!FindSpot(w, voxels, n.Centre, s, null, out at, out root)) continue;
                var path = FlightPath.Find(voxels, here, TreePerches.CellOf(at));
                if (path == null) continue;
                var kind = n.Settle;
                Log.Out(Tag + "settle id=" + b.entityId + " to=" + at.ToString("0.00") + " support=" + s + " legs=" + path.Count);
                Arrive.Begin(b, null, path, "settle", bird =>
                {
                    if (root.HasValue)
                    {
                        bool loaded;
                        bool standing = TreePerches.Standing(w, root.Value, out loaded);
                        if (NaturePolicy.TreeSupportLost(loaded, standing)) return;
                    }
                    Perch(bird, at);
                    double t = Time.timeAsDouble;
                    birds[bird.entityId] = new Bird { Kind = kind, Rest = at, TreeRoot = root, NextHop = t + 60 + rng.NextDouble() * 120,
                        NextSound = t + 20 + rng.NextDouble() * 60, Last = t };
                    Count(kind + ":settled-" + s);
                    Log.Out(Tag + "settled id=" + bird.entityId + " at=" + at.ToString("0.00") + " support=" + s);
                });
                return true;
            }
            return false;
        }

        static void Sound(EntityAlive b)
        {
            try
            {
                var cls = EntityClass.list[b.entityClass];
                var name = cls.Properties.Values.ContainsKey("SoundRandom") ? cls.Properties.Values["SoundRandom"] : null;
                if (string.IsNullOrEmpty(name)) return;
                var play = AccessTools.Method(typeof(Entity), "PlayOneShot");
                if (play == null || play.GetParameters().Length != 6) return;
                play.Invoke(b, new object[] { name, false, false, false, null, 1f });
                Log.Out(Tag + "sound id=" + b.entityId + " " + name);
            }
            catch (Exception e) { Log.Warning(Tag + "sound failed " + e.Message); }
        }
    }
}
