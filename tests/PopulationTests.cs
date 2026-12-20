using HitchcocksBirds.Core;

static class PopulationTests
{
    static void RolesKeepQuestAndUnknownEnemiesCounted()
    {
        T.Eq(BirdRole.Ambient, PopulationPolicy.Role(false, true, true), "calm managed bird");
        T.Eq(BirdRole.Hostile, PopulationPolicy.Role(false, true, false), "disturbed same bird");
        T.Eq(BirdRole.Quest, PopulationPolicy.Role(true, true, true), "sleeping quest bird");
        T.Eq(BirdRole.Hostile, PopulationPolicy.Role(false, false, true), "untracked bird");
        T.Eq(BirdRole.Quest, PopulationPolicy.Role(true, false, false), "quest event bird");
    }

    static void AmbientPopulationDoesNotConsumeActiveBudget()
    {
        T.True(PopulationPolicy.CanSpawn(86, 70, 64, 1f), "town with many calm birds");
        T.False(PopulationPolicy.CanSpawn(86, 22, 64, 1f), "64 active enemies");
        T.True(PopulationPolicy.CanSpawn(86, 23, 64, 1f), "63 active enemies");
        T.True(PopulationPolicy.CanSpawn(134, 134, 64, 2.1f), "sleeper threshold unchanged");
        T.False(PopulationPolicy.CanSpawn(135, 135, 64, 2.1f), "raw sleeper bound");
    }

    static void BloodMoonUsesVanillaMultiplier()
    {
        T.True(PopulationPolicy.CanSpawn(160, 39, 64, 1.9f), "121 active");
        T.False(PopulationPolicy.CanSpawn(160, 38, 64, 1.9f), "122 active");
    }
}
