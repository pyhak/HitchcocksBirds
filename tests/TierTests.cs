using HitchcocksBirds.Core;

static class TierTests
{
    static bool All(string n) { return true; }

    static void Gamestage1BaseIntermediateAndHigh()
    {
        T.Eq("animalZombieVulture", Tiers.Choose(null, "zombieJoe", All), "GS1 base");
        T.Eq("hbVultureFeral", Tiers.Choose(null, "zombieJoeFeral", All), "feral");
        T.Eq("animalZombieVultureRadiated", Tiers.Choose(null, "zombieNurseRadiated", All), "radiated ranged");
        T.Eq("hbVultureCharged", Tiers.Choose(null, "zombieBoeCharged", All), "charged");
        T.Eq("hbVultureInfernal", Tiers.Choose(null, "zombieYoInfernal", All), "infernal");
    }

    static void SpecialsWithoutSuffixAreBase()
    {
        T.Eq(Tier.Base, Tiers.Of("zombieScreamer"), "screamer");
        T.Eq(Tier.Base, Tiers.Of("zombieDemolition"), "demolition");
        T.Eq(Tier.Base, Tiers.Of(null), "unknown");
    }

    static void ReloadNeverRerolls()
    {
        T.Eq("hbVultureFeral", Tiers.Choose("hbVultureFeral", "zombieJoeInfernal", All), "persisted wins");
    }

    static void MissingClassesDegrade()
    {
        System.Func<string, bool> vanillaOnly = n => n.StartsWith("animal");
        T.Eq("animalZombieVultureRadiated", Tiers.Choose(null, "zombieYoInfernal", vanillaOnly), "infernal -> radiated");
        T.Eq("animalZombieVulture", Tiers.Choose(null, "zombieJoeFeral", vanillaOnly), "feral -> base");
        T.Eq("animalZombieVulture", Tiers.Choose("hbVultureCharged", "zombieJoe", vanillaOnly), "persisted missing -> tier");
        T.True(Tiers.Choose(null, "zombieJoe", n => false) == null, "nothing");
    }

    static void GiantsUsePartyStageAndSingleSlot()
    {
        var t = new Tuning();
        string regular = Tiers.BaseBird;
        T.Eq(regular, Tiers.RaidBird(regular, 79, false, t, All), "early");
        T.Eq(Tiers.Titan, Tiers.RaidBird(regular, 80, false, t, All), "Titan threshold");
        T.Eq(Tiers.Titan, Tiers.RaidBird(regular, 249, false, t, All), "below Behemoth");
        T.Eq(Tiers.Behemoth, Tiers.RaidBird(regular, 250, false, t, All), "Behemoth threshold");
        T.Eq(regular, Tiers.RaidBird(regular, 900, true, t, All), "one per party");
        T.Eq(regular, Tiers.RaidBird(regular, 900, false, t, n => false), "missing XML");
        T.Eq(Tiers.Titan, Tiers.RaidBird(regular, 900, false, t, n => n == Tiers.Titan), "fallback");
        T.False(Tiers.IsGiant(regular), "normal entry");
        T.True(Tiers.IsGiant(Tiers.Behemoth) && Tiers.IsGiant(Tiers.Titan), "skip window");
    }

    static void GiantSettingsCanDisableBoth()
    {
        var settings = Settings.Load(new[] { "TitanStage = 0", "BehemothStage = 0" }, null);
        T.Eq(0, settings.Errors.Count, "valid cfg");
        T.Eq(Tiers.BaseBird, Tiers.RaidBird(Tiers.BaseBird, 999, false, settings.Tuning, All), "disabled");
        T.True(new Tuning { TitanStage = -1 }.Validate() != null, "negative stage");
    }
}
