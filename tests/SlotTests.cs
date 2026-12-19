using HitchcocksBirds;

static class SlotTests
{
    static void FreshOrRestoreAccepted()
    {
        T.True(SingleSlot.Accept(0, 0, 0, -1), "fresh");
        T.True(SingleSlot.Accept(1, 1, 0, 181), "restore");
    }

    static void AmbiguousRejected()
    {
        foreach (var a in new[] {
            new[] { 0, 0, 1, -1 }, new[] { 1, 1, 1, 181 },
            new[] { 1, 0, 0, -1 }, new[] { 1, 1, 0, -1 },
            new[] { 2, 1, 0, 181 }, new[] { 1, 2, 0, 181 } })
            T.False(SingleSlot.Accept(a[0], a[1], a[2], a[3]), string.Join(",", a));
    }
}
