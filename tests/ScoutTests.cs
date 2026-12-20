using HitchcocksBirds.Core;

static class ScoutTests
{
    static void WarnsThenCalls()
    {
        var s = new ScoutCall();
        T.Eq(ScoutState.Warning, s.Step(10, 0, true, false), "warning");
        T.Eq(ScoutState.Called, s.Step(20, 0, true, false), "call after warn time");
        T.Eq(ScoutState.Expired, s.Step(91, 0, true, true), "leaves after lifetime");
    }

    static void KillBeforeCallPreventsSummon()
    {
        T.Eq(ScoutState.Killed, new ScoutCall().Step(5, 0, false, false), "killed");
    }

    static void CooldownAfterSummon()
    {
        var s = new ScoutCall();
        T.True(s.Allowed(0), "first");
        s.Summoned(0);
        T.False(s.Allowed(599), "cooldown");
        T.True(s.Allowed(600), "again");
    }

    static void SummonUsesCappedScheduler()
    {
        var f = new FlockScheduler(new SeededRng(1), new Tuning());
        int size;
        T.Eq(FlockWait.Due, f.Force(0, out size), "summon");
        T.True(size >= 10 && size <= 20, "size range");
        f.Started();
        T.Eq(FlockWait.Active, f.Force(0, out size), "no overlapping event");
        f.Ended(0);
        T.Eq(FlockWait.Capped, f.Force(35, out size), "cap");
    }
}
