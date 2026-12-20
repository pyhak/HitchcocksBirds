using System;
using System.Collections.Generic;
using HarmonyLib;
using HitchcocksBirds.Core;
using UnityEngine;

namespace HitchcocksBirds.General
{
    // E4.1: general-path port of the E1d.7 FlockKeep wake guard (verified in game for the fixture).
    internal static class Perceive
    {
        const string Tag = "[HB.E4.1] ";
        static bool touching;
        static readonly HashSet<int> calmed = new HashSet<int>();

        // World unload: entity IDs restart per world.
        internal static void ClearWorld() { calmed.Clear(); }

        internal static void Install(Harmony harmony)
        {
            harmony.Patch(AccessTools.Method(typeof(SleeperVolume), "Touch"),
                prefix: new HarmonyMethod(typeof(Perceive), nameof(TouchStart)),
                finalizer: new HarmonyMethod(typeof(Perceive), nameof(TouchEnd)));
            harmony.Patch(AccessTools.Method(typeof(EntityAlive), "ConditionalTriggerSleeperWakeUp"),
                prefix: new HarmonyMethod(typeof(Perceive), nameof(Waking)));
            harmony.Patch(AccessTools.Method(typeof(EntityAlive), "SetAttackTarget", new[] { typeof(EntityAlive), typeof(int) }),
                prefix: new HarmonyMethod(typeof(Perceive), nameof(Targeting)));
            harmony.Patch(AccessTools.Method(typeof(EntityVulture), "updateTasks"),
                prefix: new HarmonyMethod(typeof(Perceive), nameof(CalmTick)));
        }

        static void TouchStart() { touching = true; }
        static Exception TouchEnd(Exception __exception) { touching = false; return __exception; }

        static bool Ours(EntityAlive b)
        {
            SlotKey slot;
            return b != null && b.world != null && !b.world.IsRemote() && Poi.Registry.SlotOf(b.entityId, out slot);
        }

        static float Nearest(EntityAlive b)
        {
            float best = float.MaxValue;
            foreach (var player in b.world.Players.list)
                if (player != null && !player.IsDead())
                    best = Mathf.Min(best, Vector3.Distance(player.position, b.position));
            return best;
        }

        static bool Blocked(EntityAlive b)
        {
            return touching && b.IsSleeping && Ours(b) &&
                   !Perception.AllowWake(WakeSource.GroupTouch, Nearest(b), Tuning.Default);
        }

        static bool Waking(EntityAlive __instance)
        {
            try
            {
                if (!Blocked(__instance)) return true;
                Log.Out(Tag + "wake skipped id=" + __instance.entityId + " reason=group-touch distance=" + Nearest(__instance).ToString("0"));
                return false;
            }
            catch (Exception e) { Log.Warning(Tag + "wake check failed " + e); return true; }
        }

        static bool Targeting(EntityAlive __instance)
        {
            try { return !Blocked(__instance); }
            catch (Exception) { return true; }
        }

        static void CalmTick(EntityVulture __instance)
        {
            var b = __instance;
            try
            {
                if (b.IsDead() || !Ours(b)) return;
                bool calm = Perception.Calm(b.IsSleeping, b.GetAttackTarget() != null, Nearest(b), Tuning.Default);
                if (calm && !b.IsSleeperPassive) { b.IsSleeperPassive = true; calmed.Add(b.entityId); }
                else if (!calm && b.IsSleeperPassive && calmed.Remove(b.entityId)) b.IsSleeperPassive = false;
            }
            catch (Exception e) { Log.Warning(Tag + "calm failed " + e); }
        }
    }
}
