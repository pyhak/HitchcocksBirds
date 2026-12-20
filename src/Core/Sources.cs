namespace HitchcocksBirds.Core
{
    // E5.1: vanilla creation routes (b16 call sites of EntityFactory.CreateEntity / EntityGroups.GetRandomFromGroup).
    internal enum SpawnRoute
    {
        PoiSleeper,        // SleeperVolume.UpdateSpawn -> Spawn -> AddEnemyToWorld
        Biome,             // SpawnManagerBiomes.SpawnUpdate (spawning.xml biome groups, day/night)
        Territorial,       // EntitySpawner.SpawnManually (spawning.xml entityspawner, POI-attached)
        WanderingHorde,    // AIWanderingHordeSpawner.UpdateSpawn (gamestages WanderingHorde)
        ScoutHorde,        // AIHordeSpawner.Tick (ScoutGSList; heat -> screamer)
        BloodMoon,         // AIDirectorBloodMoonParty.SpawnZombie (BloodMoonHorde)
        QuestEvent,        // QuestActionSpawnEnemy/SpawnGSEnemy.SpawnQuestEntity
        GameEvent,         // ActionBaseSpawn.SpawnEntity (game event actions)
        SpawnBlock,        // BlockSpawnEntity.UpdateTick
        PrefabEntities,    // Prefab.CopyEntitiesIntoWorld
        Debug,             // console spawnentity / spawn menu
        Other,             // players, vehicles, drones, turrets, items, air drops, falling blocks
    }

    internal enum SpawnAction { Convert, Suppress, Unchanged }

    internal struct ClassInfo
    {
        internal bool Enemy;      // EntityClass.bIsEnemyEntity
        internal bool Undead;     // EntityZombie / zombie animal (EntityZombieDog, animalZombie*) / vulture
        internal bool Vulture;    // EntityVulture: already a bird
        internal bool Npc;        // trader, bandit/NPC, friendly
    }

    internal static class SourceMatrix
    {
        // Design (ROADMAP): only undead enemies become vultures; animals, traders, friendly entities and
        // existing vultures stay. E6.5 (20.12.2026): lone biome zombies become nature birds (perched or circling)
        // instead of being suppressed; Suppress stays in the enum for routes that may need it.
        internal static SpawnAction Decide(SpawnRoute route, ClassInfo c)
        {
            if (route == SpawnRoute.Debug || route == SpawnRoute.Other) return SpawnAction.Unchanged;
            if (c.Npc || !c.Enemy || !c.Undead || c.Vulture) return SpawnAction.Unchanged;
            switch (route)
            {
                case SpawnRoute.Biome: return SpawnAction.Convert;    // E6.5: lone biome zombie -> nature bird, 1:1
                case SpawnRoute.PrefabEntities: return SpawnAction.Unchanged; // prefab-baked entities: none seen with zombies, leave
                default: return SpawnAction.Convert;                  // keeps count, stage selection and ownership
            }
        }
    }
}
