using System.Collections.Generic;
using HitchcocksBirds.Core;

static class FlockMotionTests
{
    static void SeparatesTooCloseBirds()
    {
        var birds = new List<P3> { new P3(0, 30, 0), new P3(1, 30, 0) };
        var v = FlockMotion.Steer(birds, 0, new P3(0, 30, 100), 7);
        T.True(v.X < 0, "pushed away from neighbour");
        T.True(v.Z > 0, "still heading to goal");
    }

    static void CohesionPullsStraggler()
    {
        var birds = new List<P3> { new P3(0, 30, 0), new P3(8, 30, 0), new P3(9, 30, 1) };
        var v = FlockMotion.Steer(birds, 0, new P3(0, 30, 100), 7);
        T.True(v.X > 0, "towards the group");
    }

    static void RoutePassesBesideAndExitsFarSide()
    {
        var r = FlockMotion.Route(new P3(0, 40, -100), new P3(0, 10, 0));
        T.Eq(2, r.Count, "two legs");
        T.True(System.Math.Abs(r[0].X) > 25 && System.Math.Abs(r[0].Z) < 1, "beside the player");
        T.True(r[1].Z > 140, "exit beyond");
        T.True(r[0].Y == 40, "keeps altitude");
    }

    static void DespawnRules()
    {
        T.False(FlockMotion.CanDespawn(true, false, 999, 300, 500, 150), "fighting");
        T.False(FlockMotion.CanDespawn(false, true, 999, 300, 500, 150), "visible");
        T.True(FlockMotion.CanDespawn(false, false, 301, 300, 50, 150), "time limit");
        T.True(FlockMotion.CanDespawn(false, false, 10, 300, 200, 150), "no player near");
        T.False(FlockMotion.CanDespawn(false, false, 10, 300, 50, 150), "young and watched area");
    }
}
