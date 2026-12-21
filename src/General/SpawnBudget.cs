using System;
using System.Collections.Generic;
using HarmonyLib;
using HitchcocksBirds.Core;
using UnityEngine;

namespace HitchcocksBirds.General
{
    // E6.6: keep GameStats.EnemyCount, entity class flags and vanilla quest/biome accounting intact.
    // Only the active director gate uses the live count with known ambient birds subtracted.
    internal static class SpawnBudget
    {
        const string Tag = "[HB.E6.6] ";
        static readonly Dictionary<Vector3, int> questPrefabs = new Dictionary<Vector3, int>();
        static readonly HashSet<int> activeQuestPois = new HashSet<int>();
        static HashSet<int> ambientIds = new HashSet<int>();
        static HashSet<int> previousAmbient = new HashSet<int>();
        static World bound;
        static int frame = -1;
        static int raw, ambient, hostile, quest, other;
        static double nextSummary, nextGrant;

        internal static void Install(Harmony harmony)
        {
            harmony.Patch(AccessTools.Method(typeof(AIDirector), "CanSpawn", new[] { typeof(float) }),
                postfix: new HarmonyMethod(typeof(SpawnBudget), nameof(CanSpawn)));
            harmony.Patch(AccessTools.Method(typeof(AIDirector), "Tick"),
                postfix: new HarmonyMethod(typeof(SpawnBudget), nameof(Tick)));
            harmony.Patch(AccessTools.Method(typeof(World), "RemoveEntity", new[] { typeof(int), typeof(EnumRemoveEntityReason) }),
                postfix: new HarmonyMethod(typeof(SpawnBudget), nameof(Removed)));
            Log.Out(Tag + "ready active director budget; vanilla enemy stat and sleeper gate retained");
        }

        // Any entity leaving the world (killed, despawned, unloaded): free every per-bird transient state.
        // Saved data (POI slots, loot profiles of unloaded birds) is kept.
        static void Removed(int __0, EnumRemoveEntityReason __1, Entity __result)
        {
            if (!(__result is EntityVulture)) return;
            Nature.Forget(__0);
            Sources.QuestBirds.Remove(__0);
            Sources.BloodMoonBirds.Remove(__0);
            Sources.NativeWaveBirds.Remove(__0);
            BloodMoonRaid.Forget(__0);
            Arrive.Forget(__0);
            Entry.Forget(__0);
            Perceive.Forget(__0);
            LootProfile.Forget(__0, __1);
        }

        internal static void ClearWorld()
        {
            bound = null;
            frame = -1;
            questPrefabs.Clear();
            activeQuestPois.Clear();
            ambientIds.Clear();
            previousAmbient.Clear();
            nextSummary = nextGrant = 0;
        }

        static bool QuestPois(World world)
        {
            activeQuestPois.Clear();
            bool unresolved = false;
            foreach (var pl in world.Players.list)
            {
                if (pl == null || pl.QuestJournal == null) continue;
                foreach (var q in pl.QuestJournal.quests)
                {
                    if (q == null || q.CurrentState != Quest.QuestState.InProgress) continue;
                    Vector3 pos;
                    if (!q.GetPositionData(out pos, Quest.PositionDataTypes.POIPosition)) continue;
                    int id;
                    if (!questPrefabs.TryGetValue(pos, out id))
                    {
                        var p = Guidance.PrefabAt(pos);
                        if (p == null) { unresolved = true; continue; }
                        questPrefabs[pos] = id = p.id;
                    }
                    activeQuestPois.Add(id);
                }
            }
            return unresolved;
        }

        static void Sample(World world)
        {
            if (world != bound) { ClearWorld(); bound = world; }
            if (frame == Time.frameCount) return;
            var unresolved = QuestPois(world);
            raw = ambient = hostile = quest = other = 0;
            ambientIds.Clear();
            foreach (var e in world.Entities.list)
            {
                EntityClass cls;
                if (e == null || e.IsDead() || !EntityClass.list.TryGetValue(e.entityClass, out cls) || !cls.bIsEnemyEntity) continue;
                raw++;
                var b = e as EntityVulture;
                if (b == null) { other++; continue; }
                SlotKey slot;
                bool slotted = Poi.Registry.SlotOf(b.entityId, out slot);
                bool questBird = Sources.QuestBirds.Contains(b.entityId) || (slotted && (unresolved || activeQuestPois.Contains(slot.Poi.Instance)));
                bool nature = Nature.IsAmbient(b);
                bool calm = !b.IsBloodMoon && !b.IsHordeZombie && b.GetAttackTarget() == null && b.GetRevengeTarget() == null &&
                    (nature || slotted && b.IsSleeping);
                var role = PopulationPolicy.Role(questBird, slotted || nature, calm);
                switch (role)
                {
                    case BirdRole.Ambient: ambient++; ambientIds.Add(b.entityId); break;
                    case BirdRole.Quest: quest++; break;
                    default:
                        hostile++;
                        if (previousAmbient.Contains(b.entityId)) Log.Out(Tag + "ambient->hostile id=" + b.entityId + " at=" + b.position.ToString("0.0"));
                        break;
                }
            }
            var swap = previousAmbient;
            previousAmbient = ambientIds;
            ambientIds = swap;
            frame = Time.frameCount;
        }

        static World Authority()
        {
            var world = GameManager.Instance != null ? GameManager.Instance.World : null;
            return world != null && !world.IsRemote() ? world : null;
        }

        static string Counts()
        {
            return "raw=" + raw + " ambient=" + ambient + " hostile=" + hostile + " quest=" + quest + " other=" + other +
                " active=" + (raw - ambient) + " vanillaStat=" + GameStats.GetInt(EnumGameStats.EnemyCount);
        }

        static void CanSpawn(float __0, ref bool __result)
        {
            try
            {
                if (__0 >= 2.1f) return;
                var world = Authority();
                if (world == null) return;
                Sample(world);
                int maximum = GamePrefs.GetInt(EnumGamePrefs.MaxSpawnedZombies);
                bool allowed = PopulationPolicy.CanSpawn(raw, ambient, maximum, __0);
                if (!__result && allowed && Time.realtimeSinceStartupAsDouble >= nextGrant)
                {
                    nextGrant = Time.realtimeSinceStartupAsDouble + 5;
                    Log.Out(Tag + "grant scale=" + __0 + " limit=" + maximum * __0 + " " + Counts());
                }
                __result = allowed;
            }
            catch (Exception e) { Log.Warning(Tag + "budget failed (vanilla gate kept) " + e.Message); }
        }

        static void Tick()
        {
            try
            {
                var world = Authority();
                if (world == null || Time.realtimeSinceStartupAsDouble < nextSummary) return;
                nextSummary = Time.realtimeSinceStartupAsDouble + 15;
                Sample(world);
                Log.Out(Tag + "population " + Counts());
            }
            catch (Exception e) { Log.Warning(Tag + "population log failed " + e.Message); }
        }
    }
}
