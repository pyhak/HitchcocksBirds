using System;
using System.Collections.Generic;
using HarmonyLib;
using HitchcocksBirds.Core;
using UnityEngine;

namespace HitchcocksBirds.General
{
    // E4.3 (opt-in HB_ARRIVAL=1 on the general path): arrival and return through exterior air.
    //  - Arrival: a newly allocated perch that a player can see would pop in. Instead the bird spawns at a
    //    hidden air point with a FlightPath route to the perch (at most Tuning.MaxArrivals per POI context)
    //    and flies in. No hidden start with a route -> vanilla placement on the perch (logged no-route).
    //  - Return: an awake bird of ours without target/revenge for RestDelay flies back to its perch and
    //    sleeps there again (health and class untouched).
    //  - Each leg is re-checked against live blocks; blocked -> one replan, else the flight ends and
    //    vanilla AI takes over. Damage or aggro end the flight. Landing re-validates the perch.
    internal static class Arrive
    {
        const string Tag = "[HB.E4.3] ";
        internal const double RestDelay = 15.0;
        const double Check = 1.0;
        static bool Enabled { get { return Config.Current.NeedFlight; } }
        static bool Arrivals { get { return Config.Current.UseArrival && Installed; } }
        internal static bool Installed;

        sealed class Flight
        {
            internal EntityAlive Bird;
            internal SlotKey Slot;
            internal List<Vector3> Path;
            internal Cell Goal;
            internal int Leg;
            internal float Health;
            internal double Last;
            internal bool Replanned;
            internal string Kind;
            internal Action<EntityAlive> Done;   // null: land and sleep on the perch
            internal bool Free;                  // E7.3: no POI slot (Blood Moon bird)
        }

        static readonly Dictionary<SlotKey, List<Cell>> pending = new Dictionary<SlotKey, List<Cell>>();
        static readonly Dictionary<PoiKey, int> arrivals = new Dictionary<PoiKey, int>();
        static readonly Dictionary<int, Flight> flights = new Dictionary<int, Flight>();
        static readonly Dictionary<int, double> calmSince = new Dictionary<int, double>();
        static readonly Dictionary<int, double> nextCheck = new Dictionary<int, double>();
        static World bound;

        internal static void Install(Harmony harmony)
        {
            if (!Enabled) return;
            harmony.Patch(AccessTools.Method(typeof(EntityVulture), "updateTasks"),
                prefix: new HarmonyMethod(typeof(Arrive), nameof(Tasks)));
            Log.Out(Tag + "ready speed=" + Tuning.Default.ArrivalSpeed + " max=" + Tuning.Default.MaxArrivals);
        }

        static Vector3 Mid(Cell c) { return new Vector3(c.X + .5f, c.Y + .1f, c.Z + .5f); }
        static Cell CellOf(Vector3 v) { return new Cell(Mathf.FloorToInt(v.x), Mathf.FloorToInt(v.y), Mathf.FloorToInt(v.z)); }

        static void Bind(World w)
        {
            if (ReferenceEquals(bound, w)) return;
            bound = w;
            pending.Clear(); arrivals.Clear(); flights.Clear(); calmSince.Clear(); nextCheck.Clear();
        }

        // Called from Spawner.Choose for New/Crowded allocations. May move the spawn position.
        internal static void Prepare(World w, SlotKey slot, Cell perch, ref Vector3 position)
        {
            if (!Arrivals) return;
            try
            {
                Bind(w);
                if (!Spawner.Visible(w, perch)) return;
                int count;
                arrivals.TryGetValue(slot.Poi, out count);
                if (count >= Tuning.Default.MaxArrivals) return;
                var voxels = new WorldVoxels(w);
                Cell start;
                List<Cell> path;
                if (!FlightPath.Start(voxels, perch, c => !Spawner.Visible(w, c), out start, out path))
                {
                    Log.Out(Tag + "no-route slot=" + slot + " perch=" + perch + " -> placed");
                    return;
                }
                arrivals[slot.Poi] = count + 1;
                pending[slot] = path;
                position = Mid(start);
                Log.Out(Tag + "plan slot=" + slot + " start=" + start + " perch=" + perch + " legs=" + (path.Count - 1));
            }
            catch (Exception e) { Log.Warning(Tag + "prepare failed " + e); }
        }

        internal static void Added(EntityAlive bird, SlotKey slot)
        {
            if (!Enabled) return;
            List<Cell> path;
            if (!pending.TryGetValue(slot, out path)) return;
            pending.Remove(slot);
            Begin(bird, slot, path, "arrival");
        }

        internal static bool Flying(int id) { return flights.ContainsKey(id); }

        internal static void Begin(EntityAlive b, SlotKey? slot, List<Cell> cells, string kind, Action<EntityAlive> done = null)
        {
            var path = new List<Vector3>();
            for (int i = 1; i < cells.Count; i++) path.Add(Mid(cells[i]));
            flights[b.entityId] = new Flight
            {
                Bird = b, Slot = slot ?? default(SlotKey), Free = !slot.HasValue, Path = path, Goal = cells[cells.Count - 1], Health = b.Health,
                Last = Time.timeAsDouble, Kind = kind, Done = done,
            };
            b.IsSleeperPassive = false;
            if (b.IsSleeping) b.ConditionalTriggerSleeperWakeUp();
            if (path.Count == 0) path.Add(b.position);
            Log.Out(Tag + kind + " start id=" + b.entityId + " slot=" + slot + " legs=" + path.Count);
        }

        static bool Tasks(EntityVulture __instance)
        {
            var b = __instance;
            try
            {
                if (b.world == null || b.world.IsRemote()) return true;
                Bind(b.world);
                Flight f;
                if (flights.TryGetValue(b.entityId, out f)) return Step(f);
                Track(b);
                if (!Nature.Tick(b)) return false;
                if (!Entry.Tick(b)) return false;
                Rest(b);
                return true;
            }
            catch (Exception e)
            {
                flights.Remove(b.entityId);
                Log.Warning(Tag + "flight failed id=" + b.entityId + " " + e);
                return true;
            }
        }

        static void End(Flight f, string reason)
        {
            flights.Remove(f.Bird.entityId);
            calmSince.Remove(f.Bird.entityId);
            Log.Out(Tag + f.Kind + " end id=" + f.Bird.entityId + " reason=" + reason + " leg=" + f.Leg + "/" + f.Path.Count);
        }

        static bool Step(Flight f)
        {
            var b = f.Bird;
            SlotKey slot;
            if (b.IsDead() || (!f.Free && (!Poi.Registry.SlotOf(b.entityId, out slot) || !slot.Equals(f.Slot)))) { End(f, "gone-or-reset"); return true; }
            if (b.Health < f.Health || ((f.Done == null || f.Kind == "hop" || f.Kind == "nature-return") && (b.GetRevengeTarget() != null || b.GetAttackTarget() != null))) { End(f, "attacked"); return true; }
            var voxels = new WorldVoxels(b.world);
            var pos = b.position;
            var goal = f.Path[f.Leg];
            // Waypoints are cell centres +0.1; the body can round into the support cell below, so test
            // from slightly above and only from a flyable cell (gate B: false "blocked" at leg 2/5).
            var here = CellOf(pos + Vector3.up * .2f);
            if (FlightPath.Flyable(voxels, here) && !FlightPath.Clear(voxels, here, CellOf(goal + Vector3.up * .2f)))
            {
                List<Cell> again = f.Replanned ? null : FlightPath.Find(voxels, here, f.Goal);
                if (again == null) { End(f, "blocked"); return true; }
                f.Replanned = true;
                f.Path.Clear();
                for (int i = 1; i < again.Count; i++) f.Path.Add(Mid(again[i]));
                f.Leg = 0;
                Log.Out(Tag + f.Kind + " replan id=" + b.entityId + " legs=" + f.Path.Count);
                return false;
            }
            double now = Time.timeAsDouble;
            float step = Mathf.Min((float)(now - f.Last), .1f) * Tuning.Default.ArrivalSpeed;
            f.Last = now;
            if (f.Leg == f.Path.Count - 1) step *= .55f;
            var delta = goal - pos;
            if (delta.magnitude <= step)
            {
                pos = goal;
                if (f.Leg == f.Path.Count - 1)
                {
                    b.motion = Vector3.zero;
                    b.SetPosition(pos);
                    if (f.Done == null) Land(f, voxels);
                    else { flights.Remove(b.entityId); f.Done(b); }
                    return false;
                }
                f.Leg++;
            }
            else pos += delta.normalized * step;
            var heading = new Vector3(delta.x, 0, delta.z);
            if (heading.sqrMagnitude > .01f) b.SetRotation(new Vector3(0, Mathf.Atan2(heading.x, heading.z) * Mathf.Rad2Deg, 0));
            b.motion = Vector3.zero;
            b.SetPosition(pos);
            return false;
        }

        static void Land(Flight f, WorldVoxels voxels)
        {
            var b = f.Bird;
            var below = voxels.Get(f.Goal.X, f.Goal.Y - 1, f.Goal.Z);
            if (!FlightPath.Flyable(voxels, f.Goal) || below == Vox.Air) { End(f, "perch-invalid"); return; }
            var at = Spawner.Surface(f.Goal);
            b.motion = Vector3.zero;
            b.SetPosition(at);
            b.SleeperSpawnPosition = at;
            b.SleeperSpawnLookDir = b.transform.forward;
            var vulture = b as EntityVulture;
            if (vulture != null) vulture.ClearTarget();
            b.SetAttackTarget(null, 0);
            b.IsSleeperPassive = true;
            b.TriggerSleeperPose(b.lastSleeperPose, true);
            flights.Remove(b.entityId);
            calmSince.Remove(b.entityId);
            Log.Out(Tag + f.Kind + " landed id=" + b.entityId + " at=" + f.Goal + " sleeping=" + b.IsSleeping + " health=" + b.Health);
        }

        // Hidden player: a sleeper vulture never tires (SetSleeper sets battleFatigueSeconds to MaxValue), so
        // vanilla keeps a player who hid behind a corner as its target for good. A POI or nature bird that has
        // not seen its player (no line of sight to head) for LoseAfter drops the target; Rest / Nature then fly
        // it back to its perch after RestDelay calm. Line of sight only: a crouching player in view stays the
        // target. Never during Blood Moon, for horde/raid/quest birds or while an entry is under way.
        const double LoseAfter = 12.0, TrackCheck = .5;
        static readonly Dictionary<int, double> hiddenSince = new Dictionary<int, double>();
        static readonly Dictionary<int, double> nextTrack = new Dictionary<int, double>();

        static void Track(EntityVulture b)
        {
            double now = Time.timeAsDouble, due;
            if (nextTrack.TryGetValue(b.entityId, out due) && now < due) return;
            nextTrack[b.entityId] = now + TrackCheck;
            var player = (b.GetAttackTarget() ?? b.GetRevengeTarget()) as EntityPlayer;
            SlotKey slot;
            if (player == null || player.IsDead() || b.IsSleeping || b.IsDead() ||
                !(Poi.Registry.SlotOf(b.entityId, out slot) || Nature.Owns(b.entityId)) ||
                Entry.BloodMoon(b.world) || Entry.Busy(b.entityId) || Entry.Sees(b, player))
            {
                hiddenSince.Remove(b.entityId);
                return;
            }
            double since;
            if (!hiddenSince.TryGetValue(b.entityId, out since)) { hiddenSince[b.entityId] = now; return; }
            if (now - since < LoseAfter) return;
            hiddenSince.Remove(b.entityId);
            b.ClearTarget();
            b.SetAttackTarget(null, 0);
            b.SetRevengeTarget(null);
            Log.Out(Tag + "lost id=" + b.entityId + " player=" + player.entityId + " hidden=" + (now - since).ToString("0") + "s");
        }

        internal static void ClearTracking() { hiddenSince.Clear(); nextTrack.Clear(); }

        // Return to the perch after the threat is gone.
        static void Rest(EntityVulture b)
        {
            if (b.IsSleeping || b.IsDead()) { calmSince.Remove(b.entityId); return; }
            double now = Time.timeAsDouble, due;
            if (nextCheck.TryGetValue(b.entityId, out due) && now < due) return;
            nextCheck[b.entityId] = now + Check;
            SlotKey slot;
            if (!Poi.Registry.SlotOf(b.entityId, out slot)) return;
            if (b.GetAttackTarget() != null || b.GetRevengeTarget() != null) { calmSince[b.entityId] = now; return; }
            double since;
            if (!calmSince.TryGetValue(b.entityId, out since)) { calmSince[b.entityId] = now; return; }
            if (now - since < RestDelay || !Arrivals) return;
            var poi = Poi.Registry.Find(slot.Poi);
            SlotState state;
            if (poi == null || !poi.Slots.TryGetValue(slot, out state)) return;
            var voxels = new WorldVoxels(b.world);
            var from = CellOf(b.position + Vector3.up * .2f);
            var path = FlightPath.Flyable(voxels, from) ? FlightPath.Find(voxels, from, state.Perch) : null;
            calmSince[b.entityId] = now;  // retry later if no route
            if (path == null) { Log.Out(Tag + "return no-route id=" + b.entityId + " perch=" + state.Perch); return; }
            Begin(b, slot, path, "return");
        }
    }
}
