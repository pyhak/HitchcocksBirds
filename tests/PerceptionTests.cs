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

    static void GuardIsTunable()
    {
        var t = new Tuning { TouchWakeGuard = 25f };
        T.True(Perception.AllowWake(WakeSource.GroupTouch, 23f, t), "wider guard");
    }
}
