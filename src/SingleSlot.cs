namespace HitchcocksBirds
{
    internal static class SingleSlot
    {
        internal static bool Accept(int spawned, int mapped, int pending, int old)
        {
            if (pending != 0) return false;
            return (spawned == 0 && mapped == 0 && old == -1) ||
                   (spawned == 1 && mapped == 1 && old >= 0);
        }
    }
}
