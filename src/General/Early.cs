using System;
using System.Collections.Generic;
using HarmonyLib;
using HitchcocksBirds.Core;
using UnityEngine;

namespace HitchcocksBirds.General
{
    // E3.2: general early population and despawn hold (opt-in with the general path).
    // SleeperVolume.Tick prefix, throttled per volume:
    //  - hold: keep ticksUntilDespawn while one of our live birds is in the volume and a living player is
    //    within Tuning.HoldRadius of the POI bounds;
    //  - early: EarlyPolicy.Allow -> vanilla UpdatePlayerTouched(nearest player) + UpdateSpawn, so vanilla
    //    still selects GameStage/class/count; the spawn itself goes through Spawner (perch, deferral).
    //    Quest POIs before their rally are left alone (the rally reset would replace the birds).
    internal static class Early
    {
        const string Tag = "[HB.E3.2] ";
        const double Interval = 0.5, EmptyRetry = 30.0, QuestCache = 1.0;
        static readonly Dictionary<SleeperVolume, double> next = new Dictionary<SleeperVolume, double>();
        static readonly Dictionary<int, KeyValuePair<double, bool>> questPending = new Dictionary<int, KeyValuePair<double, bool>>();
        static World bound;

        internal static void Install(Harmony harmony)
        {
            harmony.Patch(AccessTools.Method(typeof(SleeperVolume), "Tick", new[] { typeof(World) }),
                prefix: new HarmonyMethod(typeof(Early), nameof(Tick)));
        }

        static float Distance(PrefabInstance p, Vector3 pos)
        {
            var b = p.boundingBoxPosition;
            var s = p.boundingBoxSize;
            float dx = pos.x - Mathf.Clamp(pos.x, b.x, b.x + s.x);
            float dz = pos.z - Mathf.Clamp(pos.z, b.z, b.z + s.z);
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        static float VolumeDistance(World w, SleeperVolume v)
        {
            float best = float.MaxValue;
            foreach (var player in w.Players.list)
            {
                if (player == null || player.IsDead() || player.IsSpectator) continue;
                var pos = player.position;
                float dx = pos.x - Mathf.Clamp(pos.x, v.BoxMin.x, v.BoxMax.x);
                float dz = pos.z - Mathf.Clamp(pos.z, v.BoxMin.z, v.BoxMax.z);
                best = Mathf.Min(best, Mathf.Sqrt(dx * dx + dz * dz));
            }
            return best;
        }

        static EntityPlayer Nearest(World w, PrefabInstance p, out float distance)
        {
            distance = float.MaxValue;
            EntityPlayer best = null;
            foreach (var player in w.Players.list)
            {
                if (player == null || player.IsDead() || player.IsSpectator) continue;
                float d = Distance(p, player.position);
                if (d < distance) { distance = d; best = player; }
            }
            return best;
        }

        // An in-progress quest of any player targets this POI and its rally objective is not complete.
        internal static int Refused;   // early requests the director refused (CanSpawn), for [HB.PERF]
        static readonly Dictionary<SleeperVolume, EarlyDecision> lastDecision = new Dictionary<SleeperVolume, EarlyDecision>();

        // World unload: per-volume state must not keep old SleeperVolume objects alive.
        internal static void ClearWorld() { next.Clear(); lastDecision.Clear(); questPending.Clear(); }

        static bool QuestBeforeRally(World w, PrefabInstance p, double now)
        {
            KeyValuePair<double, bool> cached;
            if (questPending.TryGetValue(p.id, out cached) && now - cached.Key < QuestCache) return cached.Value;
            bool pending = false;
            var b = p.boundingBoxPosition;
            var s = p.boundingBoxSize;
            foreach (var player in w.Players.list)
            {
                if (player == null || player.QuestJournal == null) continue;
                foreach (var q in player.QuestJournal.quests)
                {
                    if (q == null || q.CurrentState != Quest.QuestState.InProgress) continue;
                    Vector3 pos;
                    if (!q.GetPositionData(out pos, Quest.PositionDataTypes.POIPosition)) continue;
                    if (pos.x < b.x - 1 || pos.x > b.x + s.x + 1 || pos.z < b.z - 1 || pos.z > b.z + s.z + 1) continue;
                    foreach (var o in q.Objectives)
                        if (o is ObjectiveRallyPoint && !o.Complete) { pending = true; break; }
                    if (pending) break;
                }
                if (pending) break;
            }
            questPending[p.id] = new KeyValuePair<double, bool>(now, pending);
            return pending;
        }

        static bool LiveBird(World w, SleeperVolume v)
        {
            foreach (var id in v.respawnMap.Keys)
            {
                SlotKey slot;
                if (!Poi.Registry.SlotOf(id, out slot)) continue;
                var e = w.GetEntity(id) as EntityAlive;
                if (e != null && !e.IsDead()) return true;
            }
            return false;
        }

        static void Tick(SleeperVolume __instance, World __0)
        {
            var v = __instance;
            var w = __0;
            try
            {
                if (v == null || v.prefabInstance == null || w == null || w.IsRemote() ||
                    !ReferenceEquals(w, GameManager.Instance.World) || !Spawner.Active) return;
                if (!ReferenceEquals(bound, w)) { bound = w; next.Clear(); questPending.Clear(); }
                Guidance.Update(Time.realtimeSinceStartupAsDouble);
                Spawner.FrameTick(Time.realtimeSinceStartupAsDouble);
                Aim.Update(w, Time.realtimeSinceStartupAsDouble);
                var p = v.prefabInstance;
                float distance;
                var player = Nearest(w, p, out distance);
                if (player == null) return;
                float radius = Tuning.Default.HoldRadius;
                if (v.isSpawned && v.respawnMap.Count > 0 && EarlyPolicy.Hold(LiveBird(w, v), distance, radius))
                    v.ticksUntilDespawn = SleeperVolume.cDespawnDelay;

                double now = Time.realtimeSinceStartupAsDouble, due;
                if (next.TryGetValue(v, out due) && now < due) return;
                next[v] = now + Interval;
                if (distance > radius) return;
                var view = new VolumeView
                {
                    Spawned = v.isSpawned, Spawning = v.isSpawning, Cleared = v.wasCleared,
                    Pending = v.pendingSpawnMap.Count != 0 || v.pendingSpawnOps.Count != 0,
                    Touched = v.playerTouchedToUpdate != null || v.playerTouchedTrigger != null,
                    Mapped = v.respawnMap.Count, SpawnMax = v.spawnCountMax,
                };
                float volumeDistance = VolumeDistance(w, v);
                var decision = EarlyPolicy.Decide(distance, volumeDistance, Mathf.Min(Tuning.Default.EarlyRadius, radius), QuestBeforeRally(w, p, now), view);
                EarlyDecision was;
                if (!lastDecision.TryGetValue(v, out was) || was != decision)
                {
                    lastDecision[v] = decision;
                    Log.Out(Tag + "decision poi=" + Poi.Key(p) + " volume=" + p.sleeperVolumes.IndexOf(v) + " " + decision +
                            " distance=" + distance.ToString("0") + " spawned=" + view.Spawned + " cleared=" + view.Cleared +
                            " touched=" + view.Touched + " mapped=" + view.Mapped + "/" + view.SpawnMax);
                }
                if (decision != EarlyDecision.Allow) return;
                // Never trigger a volume before its perch scan is ready: the spawner would defer and,
                // for very large prefabs (RWG town tiles), hit its limit and place birds at original points.
                if (Perches.Get(w, p, now) == null) return;
                if (!GameStats.GetBool(EnumGameStats.EnemySpawnMode) ||
                    SleeperVolume.TickSpawnCount >= SleeperVolume.cSpawnPerTickMax) return;
                if (!AIDirector.CanSpawn(2.1f)) { Refused++; return; }
                PoiKey key;
                int volume;
                if (!Poi.Volume(v, out key, out volume)) return;
                Log.Out(Tag + "request poi=" + key + " volume=" + volume + " distance=" + distance.ToString("0") +
                        " mapped=" + view.Mapped + " max=" + view.SpawnMax);
                v.UpdatePlayerTouched(w, player);
                for (int i = 0; i < 4 && v.isSpawning; i++) v.UpdateSpawn(w);
                if (!v.isSpawning && v.respawnMap.Count == 0 && v.pendingSpawnMap.Count == 0)
                {
                    next[v] = now + EmptyRetry;
                    Log.Out(Tag + "empty poi=" + key + " volume=" + volume);
                }
            }
            catch (Exception e)
            {
                next[v] = Time.realtimeSinceStartupAsDouble + EmptyRetry;
                Log.Warning(Tag + "tick failed " + e);
            }
        }
    }
}
