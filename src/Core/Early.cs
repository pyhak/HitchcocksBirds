namespace HitchcocksBirds.Core
{
    // E3.2: when a volume may be populated before any player touches it (birds visible from the street
    // instead of popping in), and when its despawn timer may be held.
    internal struct VolumeView
    {
        internal bool Spawned, Spawning, Cleared, Pending, Touched;
        internal int Mapped;      // respawnMap entries (vanilla population to restore)
        internal int SpawnMax;    // spawnCountMax of the volume
    }

    internal enum EarlyDecision { Allow, TooClose, TooFar, QuestBeforeRally, Busy, Cleared, Empty }

    internal static class EarlyPolicy
    {
        internal const float MinDistance = 12f;  // closer: vanilla touch takes over

        // distance: nearest living player to the POI bounds (XZ). questBeforeRally: the POI is the target
        // of an in-progress quest whose rally is not activated yet – the rally will reset it, so any bird
        // spawned now would vanish in front of the player and be replaced (double population).
        internal static EarlyDecision Decide(float distance, float holdRadius, bool questBeforeRally, VolumeView v)
        {
            return Decide(distance, distance, holdRadius, questBeforeRally, v);
        }

        // Alpha perf: the early radius is measured to the volume itself (volumeDistance >= distance), so a
        // large tile populates its near volumes first instead of all at once (a player inside a big tile is at
        // POI distance 0 from every volume). TooClose is per volume too; distance is kept for callers/logs.
        internal static EarlyDecision Decide(float distance, float volumeDistance, float earlyRadius, bool questBeforeRally, VolumeView v)
        {
            if (questBeforeRally) return EarlyDecision.QuestBeforeRally;
            if (v.Cleared) return EarlyDecision.Cleared;
            if (v.Spawned || v.Spawning || v.Pending || v.Touched) return EarlyDecision.Busy;
            if (v.SpawnMax < 1 && v.Mapped == 0) return EarlyDecision.Empty;
            if (volumeDistance < MinDistance) return EarlyDecision.TooClose;
            if (volumeDistance > earlyRadius) return EarlyDecision.TooFar;
            return EarlyDecision.Allow;
        }

        // Keep the despawn timer while a living player is within the hold radius and the volume still
        // has one of our live birds. Otherwise vanilla despawns after its normal delay.
        internal static bool Hold(bool liveBird, float nearestPlayer, float holdRadius)
        {
            return liveBird && nearestPlayer <= holdRadius;
        }
    }
}
