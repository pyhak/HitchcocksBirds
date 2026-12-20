using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using HitchcocksBirds.Core;
using UnityEngine;

namespace HitchcocksBirds.General
{
    // E3.3: the Clear objective reveals the last volumes (vanilla threshold Prefab.ShowQuestClearCount)
    // by volume Center. Show the live bird of that volume instead and follow it while it moves.
    internal static class Guidance
    {
        const string Tag = "[HB.E3.3] ";
        const double Interval = 1.0;
        static readonly Dictionary<ObjectiveClearSleepers, GuidanceMap> maps = new Dictionary<ObjectiveClearSleepers, GuidanceMap>();
        static MethodInfo add, remove;
        static double next;

        internal static void Install(Harmony harmony)
        {
            add = AccessTools.Method(typeof(ObjectiveClearSleepers), "Current_SleeperVolumePositionAdd", new[] { typeof(Vector3) });
            remove = AccessTools.Method(typeof(ObjectiveClearSleepers), "Current_SleeperVolumePositionRemove", new[] { typeof(Vector3) });
            if (add == null || remove == null) throw new MissingMethodException("ObjectiveClearSleepers position events");
            harmony.Patch(add, prefix: new HarmonyMethod(typeof(Guidance), nameof(Adding)));
            harmony.Patch(remove, prefix: new HarmonyMethod(typeof(Guidance), nameof(Removing)));
        }

        static P3 P(Vector3 v) { return new P3(v.x, v.y, v.z); }
        static Vector3 V(P3 p) { return new Vector3(p.X, p.Y, p.Z); }

        static P3? BirdAt(P3 center)
        {
            var w = GameManager.Instance.World;
            if (w == null) return null;
            var p = GameManager.Instance.GetDynamicPrefabDecorator()?.GetPrefabFromWorldPos((int)center.X, (int)center.Z);
            if (p == null || p.sleeperVolumes == null) return null;
            foreach (var v in p.sleeperVolumes)
            {
                if (v == null || (v.Center - V(center)).sqrMagnitude > 0.01f) continue;
                foreach (var id in v.respawnMap.Keys)
                {
                    SlotKey slot;
                    if (!Poi.Registry.SlotOf(id, out slot)) continue;
                    var e = w.GetEntity(id) as EntityAlive;
                    if (e != null && !e.IsDead()) return P(e.position + Vector3.up * 0.5f);
                }
            }
            return null;
        }

        static void Adding(ObjectiveClearSleepers __instance, ref Vector3 __0)
        {
            try
            {
                GuidanceMap map;
                if (!maps.TryGetValue(__instance, out map)) maps[__instance] = map = new GuidanceMap();
                var center = P(__0);
                var shown = map.OnAdd(center, BirdAt(center));
                if (shown.Dist(center) > 0.05f) Log.Out(Tag + "reveal center=" + center + " bird=" + shown);
                __0 = V(shown);
            }
            catch (Exception e) { Log.Warning(Tag + "add failed " + e); }
        }

        static void Removing(ObjectiveClearSleepers __instance, ref Vector3 __0)
        {
            try
            {
                GuidanceMap map;
                if (!maps.TryGetValue(__instance, out map)) return;
                __0 = V(map.OnRemove(P(__0)));
                if (map.Count == 0) maps.Remove(__instance);
            }
            catch (Exception e) { Log.Warning(Tag + "remove failed " + e); }
        }

        // Follow moving birds: remove the old point and add the new one through vanilla's own handlers.
        internal static void Update(double now)
        {
            if (maps.Count == 0 || now < next) return;
            next = now + Interval;
            foreach (var pair in new List<KeyValuePair<ObjectiveClearSleepers, GuidanceMap>>(maps))
            {
                try
                {
                    foreach (var move in pair.Value.Moves(BirdAt))
                    {
                        var old = pair.Value.Shown(move.Key);
                        remove.Invoke(pair.Key, new object[] { V(old) });
                        pair.Value.Set(move.Key, move.Value);
                        add.Invoke(pair.Key, new object[] { V(move.Value) });
                    }
                }
                catch (Exception e) { Log.Warning(Tag + "follow failed " + e); maps.Remove(pair.Key); }
            }
        }
    }
}
