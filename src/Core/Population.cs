namespace HitchcocksBirds.Core
{
    internal enum BirdRole { Ambient, Hostile, Quest }

    internal static class PopulationPolicy
    {
        internal static BirdRole Role(bool quest, bool managed, bool calm)
        {
            if (quest) return BirdRole.Quest;
            return managed && calm ? BirdRole.Ambient : BirdRole.Hostile;
        }

        // The native sleeper creation gate uses 2.1 and bounds passive POI population itself.
        // Other director routes use the active enemy count with their unchanged vanilla scale.
        internal static bool CanSpawn(int total, int ambient, int maximum, float scale)
        {
            int count = scale >= 2.1f ? total : total - ambient;
            return count < maximum * scale;
        }
    }
}
