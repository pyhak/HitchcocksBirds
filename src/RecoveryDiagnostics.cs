using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace HitchcocksBirds
{
    internal static class RecoveryDiagnostics
    {
        const string Tag = "[HB.E1b.1] ";
        static World current;
        static double next;
        static SleeperVolume lastVolume;
        static int ticks;
        static string lastQuest;

        internal static void Install()
        {
            var harmony = new Harmony("pyhak.hitchcocksbirds.recovery");
            harmony.Patch(AccessTools.Method(typeof(SleeperVolume), "Tick", new[] { typeof(World) }),
                postfix: new HarmonyMethod(typeof(RecoveryDiagnostics), nameof(Ticked)));
            Log.Out(Tag + "recovery ready");
        }

        static bool Match(SleeperVolume v)
        {
            var p = v.prefabInstance;
            if (Diagnostics.Area(p) != 2) return false;
            var spec = p.prefab.SleeperVolumeList[2];
            var min = p.boundingBoxPosition + spec.startPos;
            return v.BoxMin.Equals(min) && v.BoxMax.Equals(min + spec.size) && v.groupId == 2;
        }

        static void Ticked(SleeperVolume __instance, World __0)
        {
            HoldTest.Ticked(__instance, __0);
            if (ReferenceEquals(__0, current) && ReferenceEquals(__instance, lastVolume)) ticks++;
        }

        // E1c.4: is the bird's body on a clear line from the local player's eyes? Read-only.
        static string Sight(EntityPlayerLocal player, EntityAlive bird)
        {
            var eye = player.getHeadPosition();
            var target = bird.getChestPosition();
            RaycastHit hit;
            if (!Physics.Linecast(eye - Origin.position, target - Origin.position, out hit,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                return "clear/" + Vector3.Distance(eye, target).ToString("0.0");
            var owner = hit.collider == null ? null : hit.collider.GetComponentInParent<Entity>();
            var point = hit.point + Origin.position;
            // E1c.4: vulture hitboxes sit outside the Entity hierarchy; a hit within 0.8 of the chest
            // is the bird's own body (all street samples stopped 0.2 in front of it).
            if (ReferenceEquals(owner, bird) || Vector3.Distance(point, target) < .8f)
                return "clear/" + Vector3.Distance(eye, target).ToString("0.0");
            return "blocked@" + point.ToString("0.0").Replace(" ", "") +
                (owner == null ? "" : "/entity");
        }

        internal static void Sample(EntityPlayerLocal player)
        {
            if (player.world.IsRemote()) return;
            if (!ReferenceEquals(current, player.world))
            {
                current = player.world;
                next = 0;
                lastVolume = null;
                lastQuest = null;
                ticks = 0;
            }
            double now = Time.realtimeSinceStartupAsDouble;
            if (now < next) return;
            next = now + 1;
            var prefab = GameManager.Instance.GetDynamicPrefabDecorator().GetPrefabFromWorldPos(228, -892);
            if (Diagnostics.Area(prefab) != 2) return;
            SleeperVolume volume = null;
            foreach (var v in prefab.sleeperVolumes)
                if (Match(v)) { volume = v; break; }
            var pos = player.position;
            if (volume != null)
            {
                string map = "";
                foreach (var entry in volume.respawnMap)
                {
                    var alive = current.GetEntity(entry.Key) as EntityAlive;
                    map += entry.Key + "/" + entry.Value.spawnPointIndex + "/" + entry.Value.className + "/" +
                        (alive == null ? "missing" : EntityClass.GetEntityClassName(alive.entityClass) +
                         ":" + alive.IsSleeping + ":" + alive.IsSleeperPassive + ":" + alive.IsSleeper) + ",";
                }
                Log.Out(Tag + "ms=" + (long)(now * 1000) + " event=sample pos=" + pos +
                    " same=" + ReferenceEquals(lastVolume, volume) + " ticks=" + ticks +
                    " spawning=" + volume.isSpawning + " spawned=" + volume.isSpawned +
                    " num=" + volume.numSpawned + " trigger=" + volume.triggerState +
                    " despawn=" + volume.ticksUntilDespawn + " delay=" + volume.spawnDelay +
                    " respawnTime=" + volume.respawnTime + " worldTime=" + current.worldTime +
                    " touch=" + volume.GetPlayerTouchedToUpdateId() + " touchedTrigger=" + volume.GetPlayerTouchedTriggerId() +
                    " passives=" + volume.hasPassives + " cleared=" + volume.wasCleared +
                    " pending=" + volume.pendingSpawnMap.Count + " ops=" + volume.pendingSpawnOps.Count +
                    " respawn=" + (volume.respawnList == null ? -1 : volume.respawnList.Count) +
                    " map=" + map);
                foreach (var entry in volume.respawnMap)
                {
                    var bird = current.GetEntity(entry.Key) as EntityAlive;
                    if (bird != null)
                        Log.Out(Tag + "ms=" + (long)(now * 1000) + " event=bird id=" + entry.Key +
                            " at=" + bird.position.ToString("0.00").Replace(" ", "") + " sight=" + Sight(player, bird));
                }
            }
            else if (lastVolume != null)
                Log.Out(Tag + "ms=" + (long)(now * 1000) + " event=volume-missing pos=" + pos);
            lastVolume = volume;
            ticks = 0;
            foreach (var quest in player.QuestJournal.quests)
            {
                if (quest.ID != "tier1_clear") continue;
                // After a load QuestPrefab can stay unset; the POI position is still known.
                var questPrefab = quest.QuestPrefab;
                Vector3 poi;
                if (questPrefab == null && quest.GetPositionData(out poi, Quest.PositionDataTypes.POIPosition))
                    questPrefab = GameManager.Instance.GetDynamicPrefabDecorator().GetPrefabFromWorldPos((int)poi.x, (int)poi.z);
                if (Diagnostics.Area(questPrefab) != 2) continue;
                string state = "quest=" + quest.CurrentState;
                foreach (var objective in quest.Objectives)
                {
                    state += " " + objective.GetType().Name + "=" + objective.Complete + "/" + objective.CurrentValue;
                    var clear = objective as ObjectiveClearSleepers;
                    if (clear == null) continue;
                    foreach (var marker in clear.SleeperNavObjectList)
                        state += " yellow=" + marker.Key + "/" + marker.Value.IsActive;
                }
                if (volume != null && NavObjectManager.HasInstance)
                    foreach (var entry in volume.respawnMap)
                    {
                        var nav = NavObjectManager.Instance.GetNavObjectByEntityID(entry.Key);
                        if (nav != null)
                            state += " entityNav=" + entry.Key + "/" + nav.IsActive + "/" + nav.hiddenOnCompass + "/" + nav.GetPosition();
                    }
                int remaining = 0;
                foreach (var v in prefab.sleeperVolumes)
                    if (!v.isQuestExclude && !v.wasCleared) remaining++;
                state += " remainingVolumes=" + remaining;
                Vector3 rally;
                if (quest.GetPositionData(out rally, Quest.PositionDataTypes.Activate))
                    state += " rally=" + rally.ToString("0.0").Replace(" ", "");
                if (lastQuest == state) continue;
                lastQuest = state;
                Log.Out(Tag + "ms=" + (long)(now * 1000) + " event=quest " + state);
            }
        }
    }
}
