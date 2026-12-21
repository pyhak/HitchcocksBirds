using HitchcocksBirds.Core;

static class KadaRulesTests
{
    static void WireRoundTrip()
    {
        foreach (int shot in new[] { 0, 1, 40000, 65535 })
            foreach (float held in new[] { 0f, .5f, 1.19f, 1.2f, 7f })
            {
                int d = KadaWire.Encode(KadaMessage.Fire, held, shot);
                T.True(d > 0, "never negative");
                T.Eq(KadaMessage.Fire, KadaWire.Kind(d), "kind");
                T.Eq(shot, KadaWire.Shot(d), "shot");
                T.True(System.Math.Abs(held - KadaWire.Held(d)) < .0101f, "held");
                T.Eq(held >= KadaShot.FullDrawSeconds, KadaWire.Held(d) >= KadaShot.FullDrawSeconds, "full draw survives rounding");
            }
        T.Eq(KadaMessage.None, KadaWire.Kind(0), "vanilla user data");
        T.Eq(40.95f, KadaWire.Held(KadaWire.Encode(KadaMessage.Draw, 1e9f, 70000)), "clamped");
    }

    static void DrawScalesDamageAndSpeed()
    {
        T.True(System.Math.Abs(15f - 25 * KadaRules.DamageScale(KadaRules.Strain(0))) < .001f, "no draw");
        T.Eq(25f, 25 * KadaRules.DamageScale(KadaRules.Strain(9)), "full draw");
        T.True(KadaRules.SpeedScale(.5f) < KadaRules.SpeedScale(1), "speed");
        T.Eq(1f, KadaRules.SpeedScale(1), "full speed");
    }

    static bool Full(KadaShot s) { return s.Impact(Tiers.BaseBird, false, true, true, new System.Random(1)); }

    static void HostMeasuresTheDraw()
    {
        var l = new KadaLedger(); bool dup;
        l.Draw(7, 100);
        l.Fire(7, 1, 1.2f, 100.95);
        T.True(Full(l.Take(7, 1, 101, out dup)), "jitter allowed");
        l.Draw(7, 200);
        l.Fire(7, 2, 5f, 200.3);
        T.False(Full(l.Take(7, 2, 201, out dup)), "claimed longer than the host saw");
        l.Fire(7, 3, 5f, 300);
        T.False(Full(l.Take(7, 3, 301, out dup)), "no draw seen");
        l.Draw(7, 400); l.Cancel(7); l.Fire(7, 4, 2f, 402);
        T.False(Full(l.Take(7, 4, 402, out dup)), "cancelled draw");
    }

    static void HitNamesItsOwnShotOnce()
    {
        var l = new KadaLedger(); bool dup;
        l.Draw(7, 0); l.Fire(7, 1, 1.2f, 1.2);          // full draw, misses
        l.Draw(7, 3); l.Fire(7, 2, .3f, 3.3);           // quick shot, hits
        T.False(Full(l.Take(7, 2, 4, out dup)), "missed stone lends nothing");
        T.False(dup, "first hit");
        T.True(l.Take(7, 2, 4, out dup) == null && dup, "duplicate hit");
        T.True(l.Take(8, 1, 4, out dup) == null && !dup, "other shooter");
        T.True(l.Take(7, 1, 30, out dup) == null && !dup, "expired");
        T.Eq(0, l.Count, "expired shots are freed");
    }

    static void LeavingPlayerLeavesNothing()
    {
        var l = new KadaLedger(); bool dup;
        l.Draw(7, 0); l.Fire(7, 1, 1.2f, 1.2); l.Draw(8, 0); l.Fire(8, 1, 1.2f, 1.2);
        l.Forget(7);
        T.Eq(1, l.Count, "only own shots");
        T.True(l.Take(8, 1, 2, out dup) != null, "other player's shot kept");
    }

    static void LureBySurface()
    {
        T.Eq(8f, KadaRules.LureRadius("metal"), "metal");
        T.Eq(4f, KadaRules.LureRadius("wood"), "wood");
        T.Eq(2f, KadaRules.LureRadius("earth"), "ground");
        T.Eq(0f, KadaRules.LureRadius("cloth"), "soft");
        T.Eq(0f, KadaRules.LureRadius(null), "unknown");
    }
}
