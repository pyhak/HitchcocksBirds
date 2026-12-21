using HitchcocksBirds.Core;

static class PerceptionTests
{
    static readonly Tuning T10 = new Tuning();

    static void DistantGroupTouchDoesNotWake()
    {
        T.False(Perception.AllowWake(WakeSource.GroupTouch, 23f, T10), "23 blocks away (E1d.7 back building)");
        T.True(Perception.AllowWake(WakeSource.GroupTouch, 9f, T10), "near player");
    }

    static void DamageSightNoiseStayVanilla()
    {
        T.True(Perception.AllowWake(WakeSource.Other, 200f, T10), "vanilla decides");
    }

    static void CalmOnlyFarSleepingUntargeted()
    {
        T.True(Perception.Calm(true, false, 30f, T10), "far");
        T.False(Perception.Calm(true, false, 5f, T10), "near");
        T.False(Perception.Calm(true, true, 30f, T10), "has target");
        T.False(Perception.Calm(false, false, 30f, T10), "awake");
    }

    static void NearSleepingBirdNotices()
    {
        T.True(Perception.Notice(true, 6f, T10), "player under the roof bird");
        T.True(Perception.Notice(true, 17f, T10), "approaching");
        T.False(Perception.Notice(true, 25f, T10), "street");
        T.False(Perception.Notice(false, 6f, T10), "awake");
        T.False(Perception.Calm(true, false, 15f, T10), "no calm inside notice range");
    }

    static void GuardIsTunable()
    {
        var t = new Tuning { TouchWakeGuard = 25f };
        T.True(Perception.AllowWake(WakeSource.GroupTouch, 23f, t), "wider guard");
    }
}
