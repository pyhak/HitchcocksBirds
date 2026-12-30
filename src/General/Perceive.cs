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
        // alpha.4 P6: the sight check (up to two raycasts per near player) runs at most every LookEvery.
        static readonly Dictionary<int, double> nextLook = new Dictionary<int, double>();
        const double LookEvery = .25;

        // World unload: entity IDs restart per world.
        internal static void ClearWorld() { calmed.Clear(); nextLook.Clear(); }

        internal static void Forget(int id) { calmed.Remove(id); nextLook.Remove(id); }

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

        static float Nearest(EntityAlive b, bool sight = false)
        {
            float best = float.MaxValue;
            var origin = sight ? b.getHeadPosition() : b.position;
            foreach (var player in b.world.Players.list)
                if (player != null && !player.IsDead() && !player.IsSpectator)
                    best = Mathf.Min(best, Vector3.Distance(sight ? player.getHeadPosition() : player.position, origin));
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

        // E4.1b: vanilla's sleeping vulture sight check aims at the player's feet, sees only 14 m
        // (SightRange 70 * 0.2) and only the half-space it faces (MaxViewAngle 180 around sleeperLookDir).
        // Measured: roof birds facing away from the street, or above a player below the roof edge, slept
        // through a player 10 m away in daylight. A bird gets a bird's view: all around, NoticeRange far,
        // line of sight to the head or chest. Light/stealth stay vanilla (GetSleeperDisturbedLevel), wake as
        // vanilla does (ConditionalTriggerSleeperWakeUp + attack target 1200).
        static void Look(EntityVulture b)
        {
            b.SetSleeperSight(360f, Tuning.Default.NoticeRange);
            Vector3 eye = b.getHeadPosition();
            EntityPlayer best = null;
            float bestD = float.MaxValue;
            foreach (var p in b.world.Players.list)
            {
                if (p == null || p.IsDead() || p.IsSpectator) continue;
                Vector3 head = p.getHeadPosition();
                float dist = Vector3.Distance(eye, head);
                if (dist > Tuning.Default.NoticeRange || dist >= bestD) continue;
                if (b.GetSleeperDisturbedLevel(dist, p.Stealth.lightLevel) < 2) continue;
                if (!b.CanSee(head) && !b.CanSee(p.getChestPosition())) continue;
                best = p;
                bestD = dist;
            }
            if (best == null) return;
            b.ConditionalTriggerSleeperWakeUp();
            if (b.IsSleeping) return;
            Log.Out(Tag + "wake id=" + b.entityId + " reason=sight player=" + best.entityId + " distance=" + bestD.ToString("0.0"));
            b.SetAttackTarget(best, 1200);
        }

        static void CalmTick(EntityVulture __instance)
        {
            var b = __instance;
            try
            {
                // Vanilla creates the sorter only in SetSleeper. Birds we put to sleep ourselves (nature, hordes)
                // never went through it, and List.Sort(null) throws as soon as two players are in sight range.
                if (b.sorter == null) b.sorter = new EAISetNearestEntityAsTargetSorter(b);
                if (b.IsDead() || !b.IsSleeping || !Ours(b)) return;
                float d = Nearest(b, true);
                if (Perception.Calm(b.IsSleeping, b.GetAttackTarget() != null, d, Tuning.Default))
                {
                    if (!b.IsSleeperPassive) { b.IsSleeperPassive = true; calmed.Add(b.entityId); }
                }
                else if (b.IsSleeperPassive && Perception.Notice(b.IsSleeping, d, Tuning.Default))
                {
                    // Also birds vanilla spawned passive (volume not touched yet): see Perception.Notice.
                    b.IsSleeperPassive = false;
                    if (!calmed.Remove(b.entityId))
                        Log.Out(Tag + "notice id=" + b.entityId + " distance=" + d.ToString("0.0"));
                }
                if (b.IsSleeping && !b.IsSleeperPassive && b.GetAttackTarget() == null && d <= Tuning.Default.NoticeRange)
                {
                    double now = Time.timeAsDouble, due;
                    if (!nextLook.TryGetValue(b.entityId, out due) || now >= due)
                    {
                        nextLook[b.entityId] = now + LookEvery;
                        Look(b);
                    }
                }
            }
            catch (Exception e) { Log.Warning(Tag + "calm failed " + e); }
        }
    }
}
