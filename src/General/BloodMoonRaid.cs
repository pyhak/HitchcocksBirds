using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;
using HitchcocksBirds.Core;

namespace HitchcocksBirds.General
{
    // E6.7: vanilla's party assignment survives the temporary clearing of AttackTarget.
    // Keep that assignment for the existing bounded base-entry planner and report each party's real cap.
    internal static class BloodMoonRaid
    {
        const string Tag = "[HB.E6.7] ";
        sealed class PartyStats
        {
            internal int Attempts, Spawned;
            internal bool GiantCreated;
            internal double NextLog;
        }

        static readonly Dictionary<int, EntityPlayer> targets = new Dictionary<int, EntityPlayer>();
        static readonly Dictionary<AIDirectorBloodMoonParty, PartyStats> parties = new Dictionary<AIDirectorBloodMoonParty, PartyStats>();

        internal static void Install(Harmony harmony)
        {
            harmony.Patch(AccessTools.Method(typeof(AIDirectorBloodMoonParty), "SeekTarget"),
                postfix: new HarmonyMethod(typeof(BloodMoonRaid), nameof(Assigned)));
            harmony.Patch(AccessTools.Method(typeof(AIDirectorBloodMoonParty), "SpawnZombie"),
                postfix: new HarmonyMethod(typeof(BloodMoonRaid), nameof(Spawned)));
            harmony.Patch(AccessTools.Method(typeof(AIDirectorBloodMoonParty), "Tick"),
                postfix: new HarmonyMethod(typeof(BloodMoonRaid), nameof(Tick)));
            harmony.Patch(AccessTools.Method(typeof(AIDirectorBloodMoonComponent), "EndBloodMoon"),
                postfix: new HarmonyMethod(typeof(BloodMoonRaid), nameof(End)));
            Log.Out(Tag + "ready party targets and cap audit");
        }

        internal static void ClearWorld() { targets.Clear(); parties.Clear(); }
        internal static void Forget(int id) { targets.Remove(id); }

        static void End() { ClearWorld(); }

        static void Assigned(AIDirectorBloodMoonParty.ManagedZombie __0, bool __result)
        {
            var bird = __0 != null ? __0.zombie as EntityVulture : null;
            if (bird == null) return;
            if (!__result || __0.player == null || __0.player.IsDead()) { targets.Remove(bird.entityId); return; }
            targets[bird.entityId] = __0.player;
            Sources.BloodMoonBirds.Add(bird.entityId);
        }

        internal static EntityPlayer Target(EntityAlive bird)
        {
            EntityPlayer player;
            if (!targets.TryGetValue(bird.entityId, out player) || player == null || player.IsDead() || player.IsSpectator ||
                player.world != bird.world || !Entry.BloodMoon(bird.world) ||
                !ReferenceEquals(bird.world.GetEntity(player.entityId), player)) return null;   // disconnected player
            return player;
        }

        static PartyStats Stats(AIDirectorBloodMoonParty party)
        {
            PartyStats s;
            if (!parties.TryGetValue(party, out s)) parties[party] = s = new PartyStats();
            return s;
        }

        internal static string Select(AIDirectorBloodMoonParty party, string normal)
        {
            if (party == null || normal == null) return normal;
            var world = GameManager.Instance.World;
            if (world == null || world.IsRemote()) return normal;
            return Tiers.RaidBird(normal, (int)party.partySpawner.partyLevel, Stats(party).GiantCreated,
                Tuning.Default, Spawner.IsBird);
        }

        internal static void Created(AIDirectorBloodMoonParty party, Entity bird)
        {
            if (party == null) return;
            EntityClass ec;
            if (!EntityClass.list.TryGetValue(bird.entityClass, out ec) || !Tiers.IsGiant(ec.entityClassName)) return;
            var stats = Stats(party);
            if (stats.GiantCreated) return; // nested factory overloads
            stats.GiantCreated = true;
            Log.Out(Tag + "giant=" + ec.entityClassName + " gs=" + party.partySpawner.partyLevel + " id=" + bird.entityId);
        }

        static void Spawned(AIDirectorBloodMoonParty __instance, bool __result)
        {
            var s = Stats(__instance);
            s.Attempts++;
            if (__result) s.Spawned++;
        }

        static void Tick(AIDirectorBloodMoonParty __instance, World __0)
        {
            try
            {
                if (!Entry.BloodMoon(__0)) return;
                var s = Stats(__instance);
                double now = Time.realtimeSinceStartupAsDouble;
                if (now < s.NextLog) return;
                s.NextLog = now + 15;
                var spawner = __instance.partySpawner;
                int limit = Math.Min(spawner.maxAlive, __instance.enemyActiveMax);
                Log.Out(Tag + "party gs=" + spawner.partyLevel + " stageMax=" + spawner.maxAlive + " partyMax=" +
                    __instance.enemyActiveMax + " effectiveMax=" + limit + " alive=" + __instance.zombies.Count +
                    " players=" + spawner.partyMembers.Count + " waveCount=" + spawner.spawnCount + " numToSpawn=" + spawner.numToSpawn +
                    " attempts=" + s.Attempts + " spawned=" + s.Spawned + " vanillaEnemies=" + GameStats.GetInt(EnumGameStats.EnemyCount));
            }
            catch (Exception e) { Log.Warning(Tag + "party audit failed " + e.Message); }
        }
    }
}
