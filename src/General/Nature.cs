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
        const float SearchMin = 4f, SearchMax = 28f, ScanUp = 24f;
        const int Samples = 400;
        const float CircleRadius = 12f, CircleHeight = 16f, CircleSpeed = 4f;
        const float WakeRange = 18f, HopRange = 20f, SoundRange = 30f;
        const double AlarmChance = .15, SoundChance = .3;

        sealed class Bird
        {
            internal NatureKind Kind;
            internal bool Circling;
            internal Vector3 Centre;
            internal float Angle, Height, Radius;
            internal double NextHop, NextSound, Last;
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

        internal static void ClearWorld() { birds.Clear(); }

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
            if (b.position.y - ground < 6f) return;   // on a perch or on the ground: vanilla keeps it
            StartCircle(b, new Vector3(b.position.x, ground, b.position.z), "restored");
        }

        static void Place(EntityVulture b)
        {
            var w = b.world;
            var kind = NaturePolicy.Choose(rng.NextDouble());
            var voxels = new WorldVoxels(w);
            foreach (var s in NaturePolicy.Order(kind))
            {
                Cell stand;
                if (!FindPerch(w, voxels, b.position, s, null, out stand)) continue;
                Perch(b, stand, s);
                double now = Time.timeAsDouble;
                birds[b.entityId] = new Bird
                {
                    Kind = kind, NextHop = now + 60 + rng.NextDouble() * 120, NextSound = now + 20 + rng.NextDouble() * 60, Last = now,
                };
                Count(kind + ":" + s);
                Log.Out(Tag + "perch id=" + b.entityId + " kind=" + kind + " support=" + s + " at=" + stand + " from=" + b.position.ToString("0"));
                return;
            }
            var ground = b.position;
            StartCircle(b, ground, kind == NatureKind.Circle ? "chosen" : "no-" + kind.ToString().ToLowerInvariant() + "-support");
            Count(kind + ":Circle");
        }

        static void StartCircle(EntityVulture b, Vector3 ground, string why)
        {
            var c = new Bird
            {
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

        // A support column near `centre`: World.GetHeight is the top non-air cell of the column (tree crown cells,
        // pole tops, wreck roofs included). Classify that top cell, walk down to the terrain for the height above
        // ground, and stand on it if two cells of air are above and no player can see it.
        internal static readonly int[] Rejects = new int[6];
        static readonly HashSet<string> seen = new HashSet<string>();   // unloaded, bare, other, low, blocked, visible

        static bool FindPerch(World w, WorldVoxels voxels, Vector3 centre, Support want, Cell? not, out Cell stand)
        {
            stand = default(Cell);
            for (int i = 0; i < Samples; i++)
            {
                double a = rng.NextDouble() * Math.PI * 2, d = SearchMin + rng.NextDouble() * (SearchMax - SearchMin);
                int x = Mathf.FloorToInt(centre.x + (float)(Math.Sin(a) * d)), z = Mathf.FloorToInt(centre.z + (float)(Math.Cos(a) * d));
                if (!voxels.Loaded(x, z)) { Rejects[0]++; continue; }
                int top = w.GetHeight(x, z);
                if (top <= 0 || top >= 250) { Rejects[0]++; continue; }
                // The support is the first named block in a band around the height-map top (trees are terrain
                // decorations and may sit above or below it; children point at their parent). A tree's height is
                // its MultiBlockDim from the parent cell; other supports reach the column top.
                Support s = Support.None;
                int baseY = -1, standY = -1;
                bool anything = false;
                int ground = top;
                while (ground > 0 && ground > top - 40 && voxels.Get(x, ground, z) != Vox.Terrain) ground--;
                for (int y = ground + 1; y <= top + 1; y++)
                {
                    var bv = w.GetBlock(x, y, z);
                    if (bv.isair || bv.Block == null) continue;
                    anything = true;
                    var bn = bv.Block.GetBlockName();
                    if (seen.Count < 20 && seen.Add(bn)) Log.Out(Tag + "seen " + bn + " y=" + (y - ground) + " child=" + bv.ischild + " multi=" + bv.Block.isMultiBlock);
                    var k = NaturePolicy.Classify(bn);
                    if (k == Support.None) continue;
                    s = k;
                    baseY = bv.ischild ? y + bv.parenty : y;
                    var parent = bv.ischild ? w.GetBlock(x + bv.parentx, baseY, z + bv.parentz) : bv;
                    int dim = Height(parent.Block);
                    standY = Mathf.Max(baseY + dim, top + 1);
                    break;
                }
                if (s == Support.None) { Rejects[anything ? 2 : 1]++; continue; }
                if (s != want) { Rejects[2]++; continue; }
                int g = baseY - 1;
                if (!NaturePolicy.TallEnough(s, standY - 1 - g))
                {
                    if (Rejects[3]++ < 5) Log.Out(Tag + "low " + w.GetBlock(x, baseY, z).Block.GetBlockName() + " at=" + x + "," + baseY + "," + z + " stand=" + standY + " top=" + top);
                    continue;
                }
                var c = new Cell(x, standY, z);
                if (not.HasValue && c.Equals(not.Value)) continue;
                if (!FlightPath.Flyable(voxels, c)) { Rejects[4]++; continue; }
                if (Spawner.Visible(w, c)) { Rejects[5]++; continue; }
                stand = c;
                return true;
            }
            return false;
        }

        // Model trees are often not runtime multi-blocks (seen: treePlainsTree multi=False); their crown height is the
        // MultiBlockDim property ("1,7,1"). Cached per block type.
        static readonly Dictionary<int, int> heights = new Dictionary<int, int>();

        static int Height(Block block)
        {
            if (block == null) return 1;
            int h;
            if (heights.TryGetValue(block.blockID, out h)) return h;
            h = 1;
            if (block.isMultiBlock && block.multiBlockPos != null) h = block.multiBlockPos.dim.y;
            else if (block.Properties != null && block.Properties.Values.ContainsKey("MultiBlockDim"))
            {
                var parts = block.Properties.Values["MultiBlockDim"].Split(',');
                int y;
                if (parts.Length == 3 && int.TryParse(parts[1].Trim(), out y) && y > 0) h = y;
            }
            heights[block.blockID] = h;
            return h;
        }

        static void Perch(EntityAlive b, Cell stand, Support support)
        {
            // A crown has no block collider at the top of the trunk's MultiBlockDim: sit at that height.
            var at = support == Support.Tree ? new Vector3(stand.X + .5f, stand.Y, stand.Z + .5f) : Spawner.Surface(new Cell(stand.X, stand.Y - 1, stand.Z));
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
            // Perched: vanilla sleeper rules wake it; once awake it is an ordinary bird.
            if (!b.IsSleeping) { birds.Remove(b.entityId); return true; }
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

        static void Hop(EntityVulture b)
        {
            var w = b.world;
            var voxels = new WorldVoxels(w);
            var here = new Cell(Mathf.FloorToInt(b.position.x), Mathf.FloorToInt(b.position.y + .2f), Mathf.FloorToInt(b.position.z));
            foreach (var s in NaturePolicy.Order(NatureKind.Hop))
            {
                Cell to;
                if (!FindPerch(w, voxels, b.position, s, here, out to) || Vector3.Distance(b.position, new Vector3(to.X, to.Y, to.Z)) > HopRange) continue;
                var path = FlightPath.Find(voxels, here, to);
                if (path == null) continue;
                Log.Out(Tag + "hop id=" + b.entityId + " to=" + to + " support=" + s + " legs=" + path.Count);
                Arrive.Begin(b, null, path, "hop");
                return;
            }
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
