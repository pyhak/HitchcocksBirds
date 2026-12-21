namespace HitchcocksBirds.Core
{
    // E4.1: wake decisions for outdoor sleeping birds. Vanilla stealth/sight/noise (PlayerStealth,
    // EntityVulture.updateTasks) stay the authority; this only filters the vanilla *group touch* which
    // would wake every sleeper of a volume group regardless of where the bird actually sits.
    internal enum WakeSource { GroupTouch, Other }

    internal static class Perception
    {
        // distance: nearest living player to the bird. Damage, sight and noise arrive as Other (vanilla).
        internal static bool AllowWake(WakeSource source, float distance, Tuning t)
        {
            if (source != WakeSource.GroupTouch) return true;
            return distance <= t.TouchWakeGuard;
        }

        // Far, untargeted sleeping birds are made passive so vanilla does not run the active sleeper
        // wake checks for players that cannot plausibly notice them.
        internal static bool Calm(bool sleeping, bool hasTarget, float distance, Tuning t)
        {
            return sleeping && !hasTarget && distance > t.NoticeRange;
        }

        // E4.1b: a sleeping bird with a player within NoticeRange is made active, whoever made it passive.
        // Vanilla spawns POI sleepers passive until their volume is touched (player inside the room), and
        // a passive EntityVulture skips its sight/noise check, so outside birds never noticed a player
        // walking up to them. Active, vanilla decides (CanSee + light/stealth, noise).
        internal static bool Notice(bool sleeping, float distance, Tuning t)
        {
            return sleeping && distance <= t.NoticeRange;
        }
    }
}
