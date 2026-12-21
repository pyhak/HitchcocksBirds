using HitchcocksBirds.Core;

static class KadaShotTests
{
    sealed class Roll : System.Random
    {
        internal int Value, Calls;
        public override int Next(int limit) { T.Eq(100, limit, "percent"); Calls++; return Value; }
    }

    static void AllPercentileBuckets()
    {
        string[] birds = { Tiers.BaseBird, Tiers.BirdOf(Tier.Feral), Tiers.BirdOf(Tier.Radiated),
            Tiers.BaseBird, Tiers.Titan, Tiers.Behemoth, Tiers.BirdOf(Tier.Charged), Tiers.BirdOf(Tier.Infernal), "wolf" };
        int[] awake = {95,80,60,75,10,0,0,0,0}, asleep = {100,95,75,90,10,0,0,0,0};
        for (int i = 0; i < birds.Length; i++)
            for (int sleeping = 0; sleeping < 2; sleeping++)
            {
                int count = 0;
                for (int n = 0; n < 100; n++)
                    if (new KadaShot(1.2f).Impact(birds[i], i == 3, sleeping == 1, true, new Roll {Value=n})) count++;
                T.Eq(sleeping == 1 ? asleep[i] : awake[i], count, birds[i]);
            }
    }

    static void NoRerollOrDuplicateSound()
    {
        var r = new Roll { Value = 95 };
        var s = new KadaShot(2);
        T.False(s.Impact(Tiers.BaseBird, false, false, true, r), "normal damage");
        T.False(s.Impact(Tiers.BaseBird, false, true, true, r), "duplicate");
        T.Eq(1, r.Calls, "one roll");
        T.True(s.TakeShooterCue(true), "normal damage killed");
        T.False(s.TakeShooterCue(true), "one cue");
    }

    static void OnlyFullDrawHeadHitsRoll()
    {
        var r = new Roll();
        var body = new KadaShot(2);
        T.False(body.Impact(Tiers.BaseBird, false, true, false, r), "body");
        T.False(body.TakeShooterCue(true), "no body cue");
        var quick = new KadaShot(1.19f);
        T.False(quick.Impact(Tiers.BaseBird, false, true, true, r), "partial");
        T.False(quick.TakeShooterCue(false), "survived");
        T.Eq(0, r.Calls, "no rolls");
    }
}
