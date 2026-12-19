using HarmonyLib;
using UnityEngine;

namespace HitchcocksBirds
{
    // E1d.7: vanilla despawns a spawned volume ~45 s (cDespawnDelay ticks) after no player touches it.
    // A player watching the house from the street then sees the birds vanish. While one living local
    // player is within 80 blocks of the test house and the volume still holds a living flock bird,
    // hold the timer at its start value. Everything else (touch, clear, reset, quest) stays vanilla.
    internal static class FlockKeep
    {
        const string Tag = "[HB.E1d.7] ";
        const float Range = 80f;
        static readonly System.Collections.Generic.Dictionary<SleeperVolume, bool> holding =
            new System.Collections.Generic.Dictionary<SleeperVolume, bool>();

        internal static void Install()
        {
            if (!Flock.Enabled) return;
            var harmony = new Harmony("pyhak.hitchcocksbirds.flockkeep");
            harmony.Patch(
                AccessTools.Method(typeof(SleeperVolume), "Tick", new[] { typeof(World) }),
                prefix: new HarmonyMethod(typeof(FlockKeep), nameof(Tick)));
            harmony.Patch(AccessTools.Method(typeof(EntityVulture), "updateTasks"),
                prefix: new HarmonyMethod(typeof(FlockKeep), nameof(Calm)));
            harmony.Patch(AccessTools.Method(typeof(EntityAlive), "ConditionalTriggerSleeperWakeUp"),
                prefix: new HarmonyMethod(typeof(FlockKeep), nameof(Waking)));
            harmony.Patch(AccessTools.Method(typeof(EntityAlive), "SetAttackTarget", new[] { typeof(EntityAlive), typeof(int) }),
                prefix: new HarmonyMethod(typeof(FlockKeep), nameof(Targeting)));
            harmony.Patch(AccessTools.Method(typeof(SleeperVolume), "Touch"),
                prefix: new HarmonyMethod(typeof(FlockKeep), nameof(TouchStart)),
                finalizer: new HarmonyMethod(typeof(FlockKeep), nameof(TouchEnd)));
            Log.Out(Tag + "ready");
        }

        static void Tick(SleeperVolume __instance, World __0)
        {
            var v = __instance;
            var w = __0;
            if (!v.isSpawned || v.respawnMap.Count == 0) { Stop(v, "map"); return; }
            string why = Reason(v, w);
            if (why == null)
            {
                v.ticksUntilDespawn = SleeperVolume.cDespawnDelay;
                if (!holding.ContainsKey(v))
                {
                    holding[v] = true;
                    Log.Out(Tag + "hold volume=" + Index(v) + " birds=" + v.respawnMap.Count);
                }
            }
            else Stop(v, why);
        }

        // A vanilla volume touch turns the sleepers of the touched group active (SetSleeperActive), and
        // an active vulture runs its own sight/noise wake check in updateTasks. Flock birds sit outside
        // the house, away from the rooms the touch was meant for. While no player is within WakeRange
        // of the bird, keep a sleeping flock bird without a target passive; when one comes closer,
        // give back the active state. Damage and close players stay vanilla.
        const float WakeRange = 10f;
        static readonly System.Collections.Generic.HashSet<int> calmed = new System.Collections.Generic.HashSet<int>();

        static void Calm(EntityVulture __instance)
        {
            var b = __instance;
            if (!b.IsSleeping || b.GetAttackTarget() != null || b.IsDead() || !Flock.IsBird(b.entityId) ||
                b.world == null || b.world.IsRemote()) return;
            bool near = false;
            foreach (var player in b.world.Players.list)
                if (!player.IsDead() && (player.position - b.position).sqrMagnitude < WakeRange * WakeRange)
                { near = true; break; }
            if (near)
            {
                // Hand back the active state vanilla gave it, so the close player can be seen or heard.
                if (b.IsSleeperPassive && calmed.Remove(b.entityId))
                {
                    b.IsSleeperPassive = false;
                    Log.Out(Tag + "active id=" + b.entityId + " at=" + P(b.position));
                }
                return;
            }
            if (b.IsSleeperPassive) return;
            b.IsSleeperPassive = true;
            calmed.Add(b.entityId);
            Log.Out(Tag + "calm id=" + b.entityId + " at=" + P(b.position));
        }

        // A vanilla touch wakes the sleepers of every volume in the touched group when the player
        // can be detected (SleeperVolume.Touch -> ConditionalTriggerSleeperWakeUp + SetAttackTarget).
        // Meant for zombies in the same rooms; a flock bird sits outside, up to ~25 blocks away
        // (E1d.7: bird 180 on the back building woke as the player entered the hall of the same
        // group). During a touch, a sleeping flock bird with no player within WakeRange is left
        // asleep and without a target. Damage, noise and sight checks stay vanilla.
        static bool touching;

        static void TouchStart() { touching = true; }

        static System.Exception TouchEnd(System.Exception __exception)
        {
            touching = false;
            return __exception;
        }

        static bool Far(EntityAlive b)
        {
            if (!touching || !b.IsSleeping || !Flock.IsBird(b.entityId) || b.world == null) return false;
            foreach (var player in b.world.Players.list)
                if (!player.IsDead() && (player.position - b.position).sqrMagnitude < WakeRange * WakeRange) return false;
            return true;
        }

        static bool Waking(EntityAlive __instance)
        {
            if (!__instance.IsSleeping || !Flock.IsBird(__instance.entityId)) return true;
            bool far = Far(__instance);
            Log.Out(Tag + "wake id=" + __instance.entityId + " passive=" + __instance.IsSleeperPassive +
                " touch=" + touching + (far ? " skipped=far" : ""));
            return !far;
        }

        static bool Targeting(EntityAlive __instance)
        {
            return !touching || !Far(__instance);
        }

        static string P(Vector3 v) { return v.ToString("0.0").Replace(" ", ""); }

        static string Reason(SleeperVolume v, World w)
        {
            var p = v.prefabInstance;
            if (p == null || !Flock.Owns(p)) return "prefab";
            if (w.IsRemote() || !ReferenceEquals(w, GameManager.Instance.World) || w.Players.Count != 1) return "world";
            var player = w.GetPrimaryPlayer();
            if (player == null || player.IsDead() || player.IsSpectator) return "player";
            var b = p.boundingBoxPosition;
            var s = p.boundingBoxSize;
            var pos = player.position;
            float dx = pos.x - Mathf.Clamp(pos.x, b.x, b.x + s.x);
            float dz = pos.z - Mathf.Clamp(pos.z, b.z, b.z + s.z);
            if (dx * dx + dz * dz > Range * Range) return "distance";
            foreach (var entry in v.respawnMap)
            {
                var e = w.GetEntity(entry.Key) as EntityAlive;
                if (e != null && !e.IsDead() && Flock.IsBird(e.entityId)) return null;
            }
            return "bird";
        }

        static void Stop(SleeperVolume v, string why)
        {
            if (!holding.Remove(v)) return;
            Log.Out(Tag + "release volume=" + Index(v) + " reason=" + why + " timer=" + v.ticksUntilDespawn);
        }

        static int Index(SleeperVolume v)
        {
            return v.prefabInstance == null ? -1 : v.prefabInstance.sleeperVolumes.IndexOf(v);
        }
    }
}
