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
        const float MatchRange = 6f;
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

        // Vanilla's marker point is not SleeperVolume.Center (in game: (250.5,45.5,-862) for a volume whose
        // centre lies elsewhere). Use the volume of this POI that holds a live slotted bird and whose box is
        // nearest to the point (XZ, within MatchRange of the box).
        // The marker point can lie on or just outside the POI bounds (seen: no prefab at the point), so the
        // objective's quest POI position decides the prefab when the point alone does not.
        // The quest's own POI: the smallest prefab with sleeper volumes whose box holds the quest POI position
        // (else the marker point). The vanilla lookups proved unusable here: GetPrefabFromWorldPos matches only the
        // exact box corner, and ...Inside returned an overlapping prefab with one volume 88 m away.
        static PrefabInstance PrefabOf(P3 point, ObjectiveClearSleepers o)
        {
            Vector3 poi = Vector3.zero;
            var q = o != null ? o.OwnerQuest : null;
            bool hasPoi = q != null && q.GetPositionData(out poi, Quest.PositionDataTypes.POIPosition);
            if (!hasPoi) poi = V(point);
            return PrefabAt(poi);
        }

        internal static PrefabInstance PrefabAt(Vector3 poi)
        {
            var deco = GameManager.Instance.GetDynamicPrefabDecorator();
            if (deco == null || deco.allPrefabs == null) return null;
            PrefabInstance best = null;
            long bestArea = long.MaxValue;
            foreach (var p in deco.allPrefabs)
            {
                if (p == null || p.sleeperVolumes == null || p.sleeperVolumes.Count == 0) continue;
                var b = p.boundingBoxPosition;
                var z = p.boundingBoxSize;
                if (poi.x < b.x - 1 || poi.x > b.x + z.x + 1 || poi.z < b.z - 1 || poi.z > b.z + z.z + 1) continue;
                long area = (long)z.x * z.z;
                if (area < bestArea) { bestArea = area; best = p; }
            }
            return best;
        }

        static P3? BirdAt(P3 point, ObjectiveClearSleepers o)
        {
            var w = GameManager.Instance.World;
            if (w == null) return null;
            var p = PrefabOf(point, o);
            if (p == null || p.sleeperVolumes == null) return null;
            EntityAlive best = null, only = null;
            float bestD = MatchRange;
            int volumesWithBird = 0;
            foreach (var v in p.sleeperVolumes)
            {
                if (v == null) continue;
                float dx = point.X - Mathf.Clamp(point.X, v.BoxMin.x, v.BoxMax.x);
                float dz = point.Z - Mathf.Clamp(point.Z, v.BoxMin.z, v.BoxMax.z);
                float d = Mathf.Sqrt(dx * dx + dz * dz);
                EntityAlive live = null;
                foreach (var id in v.respawnMap.Keys)
                {
                    SlotKey slot;
                    if (!Poi.Registry.SlotOf(id, out slot)) continue;
                    var e = w.GetEntity(id) as EntityAlive;
                    if (e != null && !e.IsDead()) { live = e; break; }
                }
                if (live == null) continue;
                volumesWithBird++;
                only = live;
                if (d <= bestD) { best = live; bestD = d; }
            }
            // Vanilla reveals only the last few volumes: if exactly one volume still has a live bird, it is the one.
            if (best == null && volumesWithBird == 1) best = only;
            return best == null ? (P3?)null : P(best.position + Vector3.up * 0.5f);
        }

        static string Volumes(P3 point, ObjectiveClearSleepers o)
        {
            var w = GameManager.Instance.World;
            var p = PrefabOf(point, o);
            if (w == null || p == null || p.sleeperVolumes == null) return "volumes=none";
            var sb = new System.Text.StringBuilder("poi=" + (p.prefab != null ? p.prefab.PrefabName : p.name) + " volumes=");
            for (int i = 0; i < p.sleeperVolumes.Count; i++)
            {
                var v = p.sleeperVolumes[i];
                if (v == null) continue;
                float dx = point.X - Mathf.Clamp(point.X, v.BoxMin.x, v.BoxMax.x);
                float dz = point.Z - Mathf.Clamp(point.Z, v.BoxMin.z, v.BoxMax.z);
                int live = 0, slotted = 0;
                foreach (var id in v.respawnMap.Keys)
                {
                    var e = w.GetEntity(id) as EntityAlive;
                    if (e != null && !e.IsDead()) live++;
                    SlotKey s;
                    if (Poi.Registry.SlotOf(id, out s)) slotted++;
                }
                sb.Append(i).Append(':').Append(Mathf.Sqrt(dx * dx + dz * dz).ToString("0.0")).Append('/').Append(live).Append('/').Append(slotted).Append(' ');
            }
            return sb.ToString();
        }

        static bool following;   // our own remove/add calls in Update must pass through unchanged

        static void Adding(ObjectiveClearSleepers __instance, ref Vector3 __0)
        {
            if (following) return;
            try
            {
                GuidanceMap map;
                if (!maps.TryGetValue(__instance, out map)) maps[__instance] = map = new GuidanceMap();
                var center = P(__0);
                var bird = BirdAt(center, __instance);
                var shown = map.OnAdd(center, bird);
                Log.Out(Tag + "add point=" + center + (bird.HasValue ? " bird=" + shown : " no-live-bird " + Volumes(center, __instance)) + " following=" + map.Count);
                __0 = V(shown);
            }
            catch (Exception e) { Log.Warning(Tag + "add failed " + e); }
        }

        static void Removing(ObjectiveClearSleepers __instance, ref Vector3 __0)
        {
            if (following) return;
            try
            {
                GuidanceMap map;
                if (!maps.TryGetValue(__instance, out map)) return;
                __0 = V(map.OnRemove(P(__0)));
                if (map.Count == 0) maps.Remove(__instance);
            }
            catch (Exception e) { Log.Warning(Tag + "remove failed " + e); }
        }

        // World unload: objectives of the old world must not be kept or driven.
        internal static void ClearWorld() { maps.Clear(); }

        // Follow moving birds: remove the old point and add the new one through vanilla's own handlers.
        internal static void Update(double now)
        {
            if (maps.Count == 0 || now < next) return;
            next = now + Interval;
            foreach (var pair in new List<KeyValuePair<ObjectiveClearSleepers, GuidanceMap>>(maps))
            {
                var quest = pair.Key.OwnerQuest;
                if (quest == null || quest.CurrentState != Quest.QuestState.InProgress || pair.Key.Complete)
                {
                    maps.Remove(pair.Key);   // finished, failed or abandoned quest: stop following
                    continue;
                }
                try
                {
                    foreach (var move in pair.Value.Moves(c => BirdAt(c, pair.Key)))
                    {
                        var old = pair.Value.Shown(move.Key);
                        following = true;
                        try
                        {
                            remove.Invoke(pair.Key, new object[] { V(old) });
                            pair.Value.Set(move.Key, move.Value);
                            add.Invoke(pair.Key, new object[] { V(move.Value) });
                        }
                        finally { following = false; }
                        Log.Out(Tag + "follow to=" + move.Value);
                    }
                }
                catch (Exception e) { Log.Warning(Tag + "follow failed " + e); maps.Remove(pair.Key); }
            }
        }
    }
}
