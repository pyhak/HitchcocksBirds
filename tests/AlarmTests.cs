using System.Collections.Generic;
using HitchcocksBirds.Core;

static class AlarmTests
{
    static readonly PoiKey A = new PoiKey("w", 1, "a", 0, 0, 0, 0), B = new PoiKey("w", 2, "b", 50, 0, 0, 0);
    static readonly Tuning Tn = new Tuning();

    static List<AlarmBird> Flock()
    {
        var list = new List<AlarmBird>();
        for (int i = 0; i < 6; i++) list.Add(new AlarmBird { Id = i, Poi = A, Position = new P3(i * 2f, 5f, 0f), Sleeping = true });
        list.Add(new AlarmBird { Id = 50, Poi = B, Position = new P3(3f, 5f, 0f), Sleeping = true });   // other POI, close
        list.Add(new AlarmBird { Id = 60, Poi = A, Position = new P3(40f, 5f, 0f), Sleeping = true });  // same POI, far
        return list;
    }

    static void CapsNearestNeighboursSamePoiOnly()
    {
        var p = new AlarmPlanner();
        var woken = p.Plan(AlarmSource.BirdWoke, A, new P3(0, 5, 0), 0, 0, Flock(), null, Tn);
        T.Eq("1,2,3", string.Join(",", woken), "three nearest of the same POI");
    }

    static void NoChainAndCooldown()
    {
        var p = new AlarmPlanner();
        p.Plan(AlarmSource.BirdWoke, A, new P3(0, 5, 0), 0, 0, Flock(), null, Tn);
        T.True(p.WokenByAlarm(2), "marked");
        T.Eq(0, p.Plan(AlarmSource.BirdWoke, A, new P3(4, 5, 0), 2, 20, Flock(), null, Tn).Count, "alarm-woken bird raises nothing");
        T.Eq(0, p.Plan(AlarmSource.Glass, A, new P3(0, 5, 0), -1, 5, Flock(), null, Tn).Count, "cooldown");
        T.True(p.Plan(AlarmSource.Glass, A, new P3(0, 5, 0), -1, 11, Flock(), null, Tn).Count > 0, "after cooldown");
    }

    static void LineOfSightAndRadius()
    {
        var p = new AlarmPlanner();
        var woken = p.Plan(AlarmSource.Glass, A, new P3(0, 5, 0), -1, 0, Flock(), (a, b) => b.X != 2f, Tn);
        T.False(woken.Contains(1), "behind wall");
        T.False(woken.Contains(60), "far bird");
        var g = new AlarmPlanner().Plan(AlarmSource.Gunfire, A, new P3(30, 5, 0), -1, 0, Flock(), null, Tn);
        T.Eq("60,5", string.Join(",", g), "gunfire radius 20: far bird at 10 m, bird 5 at exactly 20 m");
    }

    static void AwakeBirdsIgnored()
    {
        var list = Flock();
        for (int i = 0; i < list.Count; i++) { var b = list[i]; b.Sleeping = false; list[i] = b; }
        T.Eq(0, new AlarmPlanner().Plan(AlarmSource.Glass, A, new P3(0, 5, 0), -1, 0, list, null, Tn).Count, "none asleep");
    }
}
