namespace HitchcocksBirds.Core
{
    // E5.2: vanilla already chose the enemy by gamestage (weighted groups). Its variant suffix is the tier;
    // the bird archetype of that tier keeps the difficulty distribution. Classes:
    //   Base -> animalZombieVulture (vanilla), Radiated -> animalZombieVultureRadiated (vanilla, ranged vomit),
    //   Feral/Charged/Infernal -> hbVulture* generated at build time from the installed entityclasses.xml
    //   (tools/gen_classes.py: health/XP scaled by the median vanilla zombie tier ratios).
    internal enum Tier { Base, Feral, Radiated, Charged, Infernal }

    internal static class Tiers
    {
        internal const string BaseBird = "animalZombieVulture";
        static readonly string[] Suffix = { "", "Feral", "Radiated", "Charged", "Infernal" };
        static readonly string[] Bird = { BaseBird, "hbVultureFeral", "animalZombieVultureRadiated", "hbVultureCharged", "hbVultureInfernal" };

        internal const string Titan = "hbVultureTitan", Behemoth = "hbVultureBehemoth";

        internal static bool IsGiant(string name) { return name == Titan || name == Behemoth; }

        internal static string RaidBird(string normal, int stage, bool used, Tuning t, System.Func<string, bool> exists)
        {
            if (used || normal == null) return normal;
            if (t.BehemothStage > 0 && stage >= t.BehemothStage && exists(Behemoth)) return Behemoth;
            if (t.TitanStage > 0 && stage >= t.TitanStage && exists(Titan)) return Titan;
            return normal;
        }

        internal static Tier Of(string original)
        {
            if (string.IsNullOrEmpty(original)) return Tier.Base;
            for (int t = Suffix.Length - 1; t > 0; t--)
                if (original.EndsWith(Suffix[t], System.StringComparison.Ordinal)) return (Tier)t;
            return Tier.Base;
        }

        internal static string BirdOf(Tier t) { return Bird[(int)t]; }

        // Reload keeps the persisted bird (no reroll); a fresh slot maps the original's tier; any class that
        // does not exist (mod XML not loaded) degrades one tier at a time down to the base vulture.
        internal static string Choose(string persisted, string original, System.Func<string, bool> exists)
        {
            if (!string.IsNullOrEmpty(persisted) && exists(persisted)) return persisted;
            for (int t = (int)Of(original); t >= 0; t--)
                if (exists(Bird[t])) return Bird[t];
            return null;
        }
    }
}
