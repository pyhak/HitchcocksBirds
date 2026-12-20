using System;
using HitchcocksBirds.Core;

static class ClassRefTests
{
    const int Vulture = -1520029843;   // real V3.5.0 b16 id: negative hash

    static void NegativeIdIsValid()
    {
        var c = new ClassRef("animalZombieVulture");
        T.True(c.Resolve(() => true, n => Vulture, id => id == Vulture), "resolves");
        T.Eq(ClassRef.State.Valid, c.Status, "valid");
        T.Eq(Vulture, c.Id, "negative id kept");
        T.True(c.Is(Vulture), "matches negative id");
        T.False(c.Is(123), "other class");
    }

    static void NotReadyStaysUnresolvedAndRetries()
    {
        var c = new ClassRef("x");
        T.False(c.Resolve(() => false, n => Vulture, id => true), "not ready");
        T.Eq(ClassRef.State.Unresolved, c.Status, "unresolved");
        T.False(c.Is(0), "unresolved matches nothing, not even 0");
        T.True(c.Resolve(() => true, n => Vulture, id => true), "later ready");
    }

    static void MissingIsFinalAndNeverMatches()
    {
        var c = new ClassRef("x");
        int calls = 0;
        T.False(c.Resolve(() => true, n => { calls++; return -1; }, id => false), "missing");
        T.False(c.Resolve(() => true, n => { calls++; return Vulture; }, id => true), "stays missing");
        T.Eq(1, calls, "no repeated lookups");
        T.False(c.Is(-1), "-1 is not a match");
    }
}
