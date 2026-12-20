using System;
using System.Collections.Generic;

namespace HitchcocksBirds.Core
{
    // E8.1: server-side decisions over all living players: keep = any in range, visible = any sees,
    // flock target = one random living player (never "the primary player", which is null on a dedicated server).
    internal struct Viewer
    {
        internal P3 Eye;
        internal bool Alive;
    }

    internal static class Viewers
    {
        internal static float Nearest(IList<Viewer> players, P3 at)
        {
            float best = float.MaxValue;
            foreach (var p in players) if (p.Alive) best = Math.Min(best, p.Eye.Dist(at));
            return best;
        }

        internal static bool AnySees(IList<Viewer> players, P3 at, float range, Func<P3, P3, bool> clear)
        {
            foreach (var p in players)
                if (p.Alive && p.Eye.Dist(at) <= range && clear(p.Eye, at)) return true;
            return false;
        }

        // -1 when nobody is alive.
        internal static int Pick(IList<Viewer> players, IRng rng)
        {
            int alive = 0;
            foreach (var p in players) if (p.Alive) alive++;
            if (alive == 0) return -1;
            int k = Math.Min(alive - 1, (int)Math.Floor(rng.Next() * alive));
            for (int i = 0; i < players.Count; i++)
                if (players[i].Alive && k-- == 0) return i;
            return -1;
        }
    }
}
