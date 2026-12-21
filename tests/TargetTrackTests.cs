using HitchcocksBirds.Core;

static class TargetTrackTests
{
    static void LosesOnlyAfterContinuousHiding()
    {
        var t = new TargetTrack(12);
        T.Eq(TrackAction.None, t.Update(1, 7, true, false, 0), "start");
        T.Eq(TrackAction.None, t.Update(1, 7, true, false, 11.9), "not yet");
        T.Eq(TrackAction.Lose, t.Update(1, 7, true, false, 12), "lost");
        T.Eq(0, t.Count, "state freed");
    }

    static void SightingRestarts()
    {
        var t = new TargetTrack(12);
        t.Update(1, 7, true, false, 0);
        T.Eq(TrackAction.None, t.Update(1, 7, true, true, 10), "seen");
        T.Eq(TrackAction.None, t.Update(1, 7, true, false, 11), "hidden again");
        T.Eq(TrackAction.None, t.Update(1, 7, true, false, 22), "11 s only");
        T.Eq(TrackAction.Lose, t.Update(1, 7, true, false, 23), "12 s");
    }

    static void NewTargetDoesNotInheritTime()
    {
        var t = new TargetTrack(12);
        t.Update(1, 7, true, false, 0);
        T.Eq(TrackAction.None, t.Update(1, 8, true, false, 11), "switched to player 8");
        T.Eq(TrackAction.None, t.Update(1, 8, true, false, 20), "8 hidden 9 s");
        T.Eq(TrackAction.Lose, t.Update(1, 8, true, false, 23), "8 hidden 12 s");
    }

    static void GoneTargetIsDroppedAtOnce()
    {
        var t = new TargetTrack(12);
        t.Update(1, 7, true, false, 0);
        T.Eq(TrackAction.Drop, t.Update(1, 7, false, false, 1), "died or disconnected");
        T.Eq(0, t.Count, "freed");
        T.Eq(TrackAction.None, t.Update(1, -1, true, false, 2), "no target");
    }

    static void BirdsAreIndependent()
    {
        var t = new TargetTrack(12);
        t.Update(1, 7, true, false, 0);
        t.Update(2, 7, true, false, 6);
        T.Eq(TrackAction.Lose, t.Update(1, 7, true, false, 12), "bird 1");
        T.Eq(TrackAction.None, t.Update(2, 7, true, false, 12), "bird 2 later");
        t.Forget(2);
        T.Eq(0, t.Count, "forget");
    }
}
