using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace HitchcocksBirds
{
    // E1d.4: a flock bird that spawned on a hidden roof perch waits there asleep. When the local
    // player can see its street-side target perch, it wakes, climbs, flies over and lands there,
    // then returns to its sleeper pose. Same entity ID and volume entry throughout. While flying
    // the vanilla vulture AI is paused; damage or a revenge target hands it back to vanilla.
    internal static class Arrival
    {
        const string Tag = "[HB.E1d.4] ";
        const float Speed = 6f, Cruise = 4f;

        enum Phase { Waiting, Climb, Cross, Descend }

        class Flight
        {
            public EntityVulture bird;
            public Vector3 from, to;
            public Phase phase;
            public long slot;
            public double last;
            public int health;
        }

        static readonly Dictionary<int, Flight> flights = new Dictionary<int, Flight>();
        static World current;

        internal static void Install(Harmony harmony)
        {
            harmony.Patch(AccessTools.Method(typeof(EntityVulture), "updateTasks"),
                prefix: new HarmonyMethod(typeof(Arrival), nameof(Tasks)));
            Log.Out(Tag + "ready speed=" + Speed);
        }

        internal static void Plan(World w, EntityVulture bird, Vector3 from, Vector3 to, long slot)
        {
            if (!ReferenceEquals(w, current)) { current = w; flights.Clear(); }
            flights[bird.entityId] = new Flight { bird = bird, from = from, to = to, slot = slot,
                phase = Phase.Waiting, health = bird.Health };
            Log.Out(Tag + "plan id=" + bird.entityId + " from=" + from + " to=" + to);
        }

        static bool Tasks(EntityVulture __instance)
        {
            Flight f;
            if (flights.Count == 0 || !flights.TryGetValue(__instance.entityId, out f)) return true;
            try
            {
                return Step(f);
            }
            catch (Exception ex)
            {
                End(f, "error-" + ex.GetType().Name);
                return true;
            }
        }

        static bool Step(Flight f)
        {
            var b = f.bird;
            var w = b.world;
            if (b.IsDead() || !ReferenceEquals(w, current) || !ReferenceEquals(w.GetEntity(b.entityId), b))
            { End(f, "gone"); return true; }
            if (f.phase == Phase.Waiting)
            {
                // Asleep on the hidden perch: vanilla handles noise and sight. If it woke, let it go.
                if (!b.IsSleeping) { End(f, "woke"); return true; }
                var player = w.GetPrimaryPlayer();
                if (player == null || player.IsDead() || !EarlyBird.Visible(w, player.getHeadPosition(), f.to)) return true;
                if (Flock.Occupied(f.to, b.entityId)) { End(f, "target-taken"); return true; }
                b.ConditionalTriggerSleeperWakeUp();
                f.phase = Phase.Climb;
                f.last = Time.timeAsDouble;
                f.health = b.Health;
                Log.Out(Tag + "takeoff id=" + b.entityId + " player=" + player.position.ToString("0.0"));
                return false;
            }
            if (b.Health < f.health || b.GetRevengeTarget() != null) { End(f, "attacked"); return true; }
            double now = Time.timeAsDouble;
            float step = Mathf.Min((float)(now - f.last), .1f) * Speed;
            f.last = now;
            float top = Mathf.Max(f.from.y, f.to.y) + Cruise;
            Vector3 goal = f.phase == Phase.Climb ? new Vector3(f.from.x, top, f.from.z)
                : f.phase == Phase.Cross ? new Vector3(f.to.x, top, f.to.z) : f.to;
            var pos = b.position;
            var delta = goal - pos;
            if (delta.magnitude <= step)
            {
                pos = goal;
                if (f.phase == Phase.Descend) { Land(f); return false; }
                f.phase = f.phase + 1;
            }
            else pos += delta.normalized * step;
            var heading = new Vector3(f.to.x - pos.x, 0, f.to.z - pos.z);
            if (heading.sqrMagnitude > .01f)
                b.SetRotation(new Vector3(0, Mathf.Atan2(heading.x, heading.z) * Mathf.Rad2Deg, 0));
            b.motion = Vector3.zero;
            b.SetPosition(pos);
            return false;
        }

        static void Land(Flight f)
        {
            var b = f.bird;
            b.motion = Vector3.zero;
            b.SetPosition(f.to);
            b.SleeperSpawnPosition = f.to;
            b.ClearTarget();
            b.SetAttackTarget(null, 0);
            b.IsSleeperPassive = true;
            b.TriggerSleeperPose(b.lastSleeperPose, true);
            Flock.Landed(f.slot, f.to);
            flights.Remove(b.entityId);
            Log.Out(Tag + "landed id=" + b.entityId + " at=" + f.to + " sleeping=" + b.IsSleeping);
        }

        static void End(Flight f, string reason)
        {
            flights.Remove(f.bird.entityId);
            Log.Out(Tag + "end id=" + f.bird.entityId + " reason=" + reason + " phase=" + f.phase);
        }
    }
}
