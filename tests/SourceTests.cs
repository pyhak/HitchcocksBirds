using HitchcocksBirds.Core;

static class SourceTests
{
    static readonly ClassInfo Zombie = new ClassInfo { Enemy = true, Undead = true };
    static readonly ClassInfo ZombieDog = new ClassInfo { Enemy = true, Undead = true };
    static readonly ClassInfo Vulture = new ClassInfo { Enemy = true, Undead = true, Vulture = true };
    static readonly ClassInfo Wolf = new ClassInfo { Enemy = true };
    static readonly ClassInfo Stag = new ClassInfo();
    static readonly ClassInfo Trader = new ClassInfo { Npc = true };

    static void UndeadConvertedOnEveryGameplayRoute()
    {
        foreach (var r in new[] { SpawnRoute.PoiSleeper, SpawnRoute.Territorial, SpawnRoute.WanderingHorde, SpawnRoute.ScoutHorde,
                                  SpawnRoute.BloodMoon, SpawnRoute.QuestEvent, SpawnRoute.GameEvent, SpawnRoute.SpawnBlock })
        {
            T.Eq(SpawnAction.Convert, SourceMatrix.Decide(r, Zombie), r + " zombie");
            T.Eq(SpawnAction.Convert, SourceMatrix.Decide(r, ZombieDog), r + " zombie animal");
        }
    }

    static void BiomeZombiesBecomeNatureBirdsAnimalsKept()
    {
        T.Eq(SpawnAction.Convert, SourceMatrix.Decide(SpawnRoute.Biome, Zombie), "lone biome zombie -> nature bird (E6.5)");
        T.Eq(SpawnAction.Unchanged, SourceMatrix.Decide(SpawnRoute.Biome, Wolf), "hostile animal stays");
        T.Eq(SpawnAction.Unchanged, SourceMatrix.Decide(SpawnRoute.Biome, Stag), "game animal stays");
        T.Eq(SpawnAction.Unchanged, SourceMatrix.Decide(SpawnRoute.Biome, Vulture), "vanilla vulture not duplicated");
    }

    static void NeverTouchFriendlyDebugOrOther()
    {
        foreach (SpawnRoute r in System.Enum.GetValues(typeof(SpawnRoute)))
        {
            T.Eq(SpawnAction.Unchanged, SourceMatrix.Decide(r, Trader), r + " trader");
            T.Eq(SpawnAction.Unchanged, SourceMatrix.Decide(r, Stag), r + " animal");
        }
        T.Eq(SpawnAction.Unchanged, SourceMatrix.Decide(SpawnRoute.Debug, Zombie), "console spawn");
        T.Eq(SpawnAction.Unchanged, SourceMatrix.Decide(SpawnRoute.Other, Zombie), "other");
    }
}
