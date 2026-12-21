using HitchcocksBirds.Core;

static class KadaRulesTests
{
    static readonly KadaType T1 = KadaType.Of("hbKada"), T2 = KadaType.Of("hbKadaHunter"), T3 = KadaType.Of("hbKadaTactical");

    static bool Near(float a, float b) { return System.Math.Abs(a - b) < .001f; }

    static void WireRoundTrip()
    {
        foreach (var type in KadaType.All)
            for (int ammo = 0; ammo < 3; ammo++)
                foreach (int shot in new[] { 0, 1, 40000, 65535 })
                    foreach (float held in new[] { 0f, .5f, .79f, .8f, .99f, 1f, 1.19f, 1.2f, 7f })
                    {
                        int d = KadaWire.Encode(KadaMessage.Fire, held, shot, ammo);
                        T.True(d != 0, "never empty");
                        T.Eq(KadaMessage.Fire, KadaWire.Kind(d), "kind");
                        T.Eq(shot, KadaWire.Shot(d), "shot");
                        T.Eq(ammo, KadaWire.Ammo(d), "ammo");
                        T.True(System.Math.Abs(held - KadaWire.Held(d)) < .0101f, "held");
                        T.Eq(type.IsFull(held), type.IsFull(KadaWire.Held(d)), "full draw survives rounding " + type.Item + held);
                    }
        T.Eq(KadaMessage.None, KadaWire.Kind(0), "vanilla user data");
        T.Eq(40.95f, KadaWire.Held(KadaWire.Encode(KadaMessage.Draw, 1e9f, 70000)), "clamped");
    }

    static void ThreeSlingshots()
    {
        T.Eq(3, KadaType.All.Length, "three");
        T.Eq(null, KadaType.Of("gunBowT0PrimitiveBow"), "vanilla bow");
        var rows = new[] { new object[] {T1, 1.2f, 15f, 25f, 14f, 40f}, new object[] {T2, 1f, 25f, 40f, 19.25f, 55f}, new object[] {T3, .8f, 40f, 60f, 26.25f, 75f} };
        foreach (var r in rows)
        {
            var t = (KadaType)r[0];
            float full = (float)r[1];
            T.True(t.IsFull(full) && !t.IsFull(full - .01f) && !t.IsFull(float.PositiveInfinity), "draw boundary " + t.Item);
            T.Eq((float)r[2], t.Damage(0, t.Strain(0)), "no draw " + t.Item);
            T.Eq((float)r[3], t.Damage(0, t.Strain(full)), "full draw " + t.Item);
            T.Eq((float)r[3], t.Damage(0, t.Strain(9)), "over-drawn " + t.Item);
            T.True(Near((float)r[4], KadaType.BaseSpeed * t.SpeedScale(0)), "slow " + t.Item);
            T.True(Near((float)r[5], KadaType.BaseSpeed * t.SpeedScale(1)), "fast " + t.Item);
        }
        T.Eq(1f, T1.DamageScale(0, 1), "the first slingshot is unchanged");
        T.Eq(1f, T1.SpeedScale(1), "the first slingshot is unchanged");
        T.Eq(.35f, T1.Jitter, "the first slingshot is unchanged");
        T.True(Near(20f, T1.Damage(0, T1.Strain(.6f))), "half draw");
    }

    static void SixCombinations()
    {
        float[][] full = { new[] {25f}, new[] {40f, 50f}, new[] {60f, 75f, 90f} };
        int allowed = 0;
        for (int i = 0; i < 3; i++)
            for (int ammo = -1; ammo < 5; ammo++)
            {
                bool ok = ammo >= 0 && ammo < full[i].Length;
                if (ok) allowed++;
                T.Eq(ok ? ammo : 0, KadaType.All[i].AmmoIndex(ammo), "ammo index");
                T.Eq(ok ? full[i][ammo] : full[i][0], KadaType.All[i].Damage(ammo, 1), "damage " + i + ammo);
            }
        T.Eq(6, allowed, "combinations");
        T.True(KadaAmmo.Stone.Gravity > KadaAmmo.Iron.Gravity && KadaAmmo.Iron.Gravity > KadaAmmo.Steel.Gravity, "flatter");
    }

    static bool Full(KadaFired s) { return s.Shot.Impact(Tiers.BaseBird, false, true, true, new System.Random(1)); }

    static void HostMeasuresTheDraw()
    {
        foreach (var t in KadaType.All)
        {
            var l = new KadaLedger(); bool dup;
            l.Draw(7, 100);
            l.Fire(7, 1, t, 0, 0, t.FullDraw, 100 + t.FullDraw - t.Jitter + .02);
            T.True(Full(l.Take(7, 1, 101, out dup)), "jitter allowed");
            l.Draw(7, 200);
            l.Fire(7, 2, t, 0, 0, 5f, 200 + t.FullDraw - t.Jitter - .05);
            T.False(Full(l.Take(7, 2, 201, out dup)), "claimed longer than the host saw");
            l.Fire(7, 3, t, 0, 0, 5f, 300);
            T.False(Full(l.Take(7, 3, 301, out dup)), "no draw seen");
            l.Draw(7, 400); l.Cancel(7); l.Fire(7, 4, t, 0, 0, 2f, 402);
            T.False(Full(l.Take(7, 4, 402, out dup)), "cancelled draw");
            l.Draw(7, 500); l.Fire(7, 5, t, 0, 0, t.FullDraw - .01f, 502);
            T.False(Full(l.Take(7, 5, 502, out dup)), "just short");
        }
        // The same draw is full for one slingshot and not for the next.
        var m = new KadaLedger(); bool d;
        m.Draw(7, 0); m.Fire(7, 1, T3, 0, 0, .9f, .9);
        m.Draw(7, 2); m.Fire(7, 2, T2, 0, 0, .9f, 2.9);
        m.Draw(7, 4); m.Fire(7, 3, T1, 0, 0, 1.1f, 5.1);
        T.True(Full(m.Take(7, 1, 6, out d)), "tactical .9 s");
        T.False(Full(m.Take(7, 2, 6, out d)), "hunter .9 s");
        T.False(Full(m.Take(7, 3, 6, out d)), "primitive 1.1 s");
    }

    static void HostRefusesForbiddenAmmo()
    {
        var l = new KadaLedger();
        T.Eq(0, l.Fire(7, 1, T1, 2, 2, 0, 1).Ammo, "steel in the primitive");
        T.Eq(0, l.Fire(7, 2, T1, 1, 1, 0, 1).Ammo, "iron in the primitive");
        T.Eq(0, l.Fire(7, 3, T2, 2, 2, 0, 1).Ammo, "steel in the hunter");
        T.Eq(1, l.Fire(7, 4, T2, 1, 1, 0, 1).Ammo, "iron in the hunter");
        T.Eq(2, l.Fire(7, 5, T3, 2, 2, 0, 1).Ammo, "steel in the tactical");
        T.Eq(0, l.Fire(7, 6, T3, 2, 0, 0, 1).Ammo, "stone loaded, steel claimed");
        l.Draw(7, 2);
        T.Eq(90f, l.Fire(7, 7, T3, 2, 2, .8f, 2.8).Damage, "damage as the host saw it");
        T.Eq(90f, l.Fire(7, 7, T1, 0, 0, 0, 3).Damage, "a repeated fire package changes nothing");
        T.Eq(null, l.Find(7, 8), "unknown shot");
    }

    static void AmmoKeepsTheOdds()
    {
        for (int ammo = 0; ammo < 3; ammo++)
        {
            int won = 0;
            for (int n = 0; n < 100; n++)
            {
                var l = new KadaLedger();
                l.Draw(7, 0);
                if (l.Fire(7, 1, T3, ammo, ammo, .8f, .8).Shot.Impact(Tiers.BaseBird, false, false, true, new Fixed(n))) won++;
            }
            T.Eq(95, won, "ammo " + ammo);
        }
    }

    sealed class Fixed : System.Random { readonly int v; internal Fixed(int n) { v = n; } public override int Next(int limit) { return v; } }

    static void GuestDamageHasACeiling()
    {
        // Honest hits pass: full Archery at night, sneak attack rank 5, head at the highest attribute, Adventurer 1.5.
        T.True(KadaRules.Ceiling(90, 1.6f, false, false, 2, 1.5f) >= (int)(90 * 1.6f * 1.5f), "body");
        T.True(KadaRules.Ceiling(90, 1.6f, true, true, 2, 1.5f) >= (int)(90 * 4.6f * 2 * 2 * 1.5f), "sneaking head");
        T.True(KadaRules.Ceiling(15, 1, false, false, 2, 1) >= (int)(15 * 1.6f), "perks unknown to the host");
        // Made-up numbers do not.
        T.True(KadaRules.Ceiling(25, 1, false, false, 2, 1) < 60, "body cap");
        T.True(KadaRules.Ceiling(15, 1, false, false, 2, 1) < KadaRules.Ceiling(90, 1, false, false, 2, 1), "by weapon, ball and draw");
        T.True(KadaRules.Ceiling(1e9f, 1e9f, true, true, 2, 1) <= 60001, "no overflow");
    }

    static void HitNamesItsOwnShotOnce()
    {
        var l = new KadaLedger(); bool dup;
        l.Draw(7, 0); l.Fire(7, 1, T1, 0, 0, 1.2f, 1.2);          // full draw, misses
        l.Draw(7, 3); l.Fire(7, 2, T1, 0, 0, .3f, 3.3);           // quick shot, hits
        T.True(l.Find(7, 2) != null, "found without using it up");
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
        l.Draw(7, 0); l.Fire(7, 1, T1, 0, 0, 1.2f, 1.2); l.Draw(8, 0); l.Fire(8, 1, T1, 0, 0, 1.2f, 1.2);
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
