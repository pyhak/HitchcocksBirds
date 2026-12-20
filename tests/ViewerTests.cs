using System.Collections.Generic;
using HitchcocksBirds.Core;

static class ViewerTests
{
    static readonly P3 Bird = new P3(0, 10, 0);
    static Viewer V(float x, bool alive = true) { return new Viewer { Eye = new P3(x, 10, 0), Alive = alive }; }

    static void NoPlayers()
    {
        var none = new List<Viewer>();
        T.True(Viewers.Nearest(none, Bird) == float.MaxValue, "no keep");
        T.False(Viewers.AnySees(none, Bird, 100, (a, b) => true), "nobody sees");
        T.Eq(-1, Viewers.Pick(none, new SeededRng(1)), "no target");
    }

    static void OnePlayerAndDeath()
    {
        var one = new List<Viewer> { V(50) };
        T.True(Viewers.Nearest(one, Bird) == 50, "distance");
        one[0] = V(50, false);
        T.True(Viewers.Nearest(one, Bird) == float.MaxValue, "dead player ignored");
        T.Eq(-1, Viewers.Pick(one, new SeededRng(1)), "dead not a target");
    }

    static void TwoPlayersUnionAndAnyInRange()
    {
        var two = new List<Viewer> { V(200), V(-30) };
        T.True(Viewers.Nearest(two, Bird) == 30, "any in range keeps");
        T.True(Viewers.AnySees(two, Bird, 120, (a, b) => a.X < 0), "second player sees");
        T.False(Viewers.AnySees(two, Bird, 120, (a, b) => a.X > 0), "first too far");
        var picked = new HashSet<int>();
        var rng = new SeededRng(3);
        for (int i = 0; i < 20; i++) picked.Add(Viewers.Pick(two, rng));
        T.Eq(2, picked.Count, "both can be flock targets");
    }
}
