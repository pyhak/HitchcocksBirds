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
}
