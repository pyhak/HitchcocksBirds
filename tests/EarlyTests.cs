using HitchcocksBirds.Core;

static class EarlyTests
{
    const float Hold = 80f;
    static VolumeView Fresh() { return new VolumeView { SpawnMax = 2 }; }

    static void NoQuestInRangeAllowed()
    {
        T.Eq(EarlyDecision.Allow, EarlyPolicy.Decide(40, Hold, false, Fresh()), "allow");
        T.Eq(EarlyDecision.TooClose, EarlyPolicy.Decide(5, Hold, false, Fresh()), "vanilla touch range");
        T.Eq(EarlyDecision.TooFar, EarlyPolicy.Decide(81, Hold, false, Fresh()), "too far");
    }

    static void BeforeRallyDeniedAfterRallyAllowed()
    {
        T.Eq(EarlyDecision.QuestBeforeRally, EarlyPolicy.Decide(40, Hold, true, Fresh()), "before rally");
        T.Eq(EarlyDecision.Allow, EarlyPolicy.Decide(40, Hold, false, Fresh()), "after rally (quest no longer pending)");
    }

    static void ReloadRevertsToRallyAndDenies()
    {
        // After load vanilla puts the quest back to the rally objective: same as before rally.
        var restored = new VolumeView { Mapped = 2, SpawnMax = 2 };
        T.Eq(EarlyDecision.QuestBeforeRally, EarlyPolicy.Decide(40, Hold, true, restored), "reload");
    }

    static void AbortOrDeathBeforeTouchMakesItOrdinaryPoi()
    {
        // Abandoned/failed quest: no pending rally, untouched volume -> normal early population.
        T.Eq(EarlyDecision.Allow, EarlyPolicy.Decide(30, Hold, false, Fresh()), "abort/death");
    }

    static void RetryNeverDoublePopulates()
    {
        foreach (var v in new[] {
            new VolumeView { Spawned = true, SpawnMax = 2 }, new VolumeView { Spawning = true, SpawnMax = 2 },
            new VolumeView { Pending = true, SpawnMax = 2 }, new VolumeView { Touched = true, SpawnMax = 2 } })
            T.Eq(EarlyDecision.Busy, EarlyPolicy.Decide(40, Hold, false, v), "busy");
    }

    static void ClearedAndEmptyStayVanilla()
    {
        T.Eq(EarlyDecision.Cleared, EarlyPolicy.Decide(40, Hold, false, new VolumeView { Cleared = true, SpawnMax = 2 }), "no resurrection");
        T.Eq(EarlyDecision.Empty, EarlyPolicy.Decide(40, Hold, false, new VolumeView()), "empty volume");
        T.Eq(EarlyDecision.Allow, EarlyPolicy.Decide(40, Hold, false, new VolumeView { Mapped = 1 }), "restore mapped population");
    }

    static void HoldOnlyWithLiveBirdAndNearbyPlayer()
    {
        T.True(EarlyPolicy.Hold(true, 79, Hold), "hold");
        T.False(EarlyPolicy.Hold(true, 81, Hold), "player left");
        T.False(EarlyPolicy.Hold(false, 10, Hold), "no live bird");
    }

    static void EarlyRadiusPerVolume()
    {
        var v = new VolumeView { SpawnMax = 2 };
        T.Eq(EarlyDecision.Allow, EarlyPolicy.Decide(0f, 40f, 50f, false, v), "near volume on a big tile");
        T.Eq(EarlyDecision.TooFar, EarlyPolicy.Decide(0f, 60f, 50f, false, v), "far volume of the same tile waits");
        T.Eq(EarlyDecision.TooClose, EarlyPolicy.Decide(0f, 5f, 80f, false, v), "TooClose per volume");
        var t = new Tuning { EarlyRadius = 10f };
        T.True(t.Validate() != null, "EarlyRadius below 12 rejected");
    }
}
