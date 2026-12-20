using System;
using System.Collections.Generic;

namespace HitchcocksBirds.Core
{
    // E6.2: shared route + local separation/cohesion/alignment. O(n²) with n <= FlockMax (20) per tick.
    internal static class FlockMotion
    {
        internal const float Separation = 3f, Neighbour = 10f;

        static P3 Add(P3 a, P3 b) { return new P3(a.X + b.X, a.Y + b.Y, a.Z + b.Z); }
        static P3 Sub(P3 a, P3 b) { return new P3(a.X - b.X, a.Y - b.Y, a.Z - b.Z); }
        static P3 Mul(P3 a, float k) { return new P3(a.X * k, a.Y * k, a.Z * k); }
        static float Len(P3 a) { return (float)Math.Sqrt(a.X * a.X + a.Y * a.Y + a.Z * a.Z); }
        static P3 Norm(P3 a) { float l = Len(a); return l < 1e-4f ? new P3(0, 0, 0) : Mul(a, 1f / l); }

        // Velocity for bird i: towards the route goal, away from too-close neighbours, towards the local centre.
        internal static P3 Steer(IList<P3> birds, int i, P3 goal, float speed)
        {
            var me = birds[i];
            var away = new P3(0, 0, 0);
            var centre = new P3(0, 0, 0);
            int near = 0;
            for (int j = 0; j < birds.Count; j++)
            {
                if (j == i) continue;
                var d = Sub(me, birds[j]);
                float l = Len(d);
                if (l < Separation) away = Add(away, Mul(Norm(d), (Separation - l) / Separation));
                if (l < Neighbour) { centre = Add(centre, birds[j]); near++; }
            }
            var v = Norm(Sub(goal, me));
            v = Add(v, Mul(away, 2f));
            if (near > 0) v = Add(v, Mul(Norm(Sub(Mul(centre, 1f / near), me)), .3f));
            return Mul(Norm(v), speed);
        }

        // Route: spawn -> pass beside the player (offset so the flock is seen crossing) -> exit opposite side.
        internal static List<P3> Route(P3 spawn, P3 player, float pass = 30f, float exit = 150f)
        {
            var dir = Norm(new P3(player.X - spawn.X, 0, player.Z - spawn.Z));
            var side = new P3(-dir.Z, 0, dir.X);
            float y = spawn.Y;
            var beside = new P3(player.X + side.X * pass, y, player.Z + side.Z * pass);
            var away = new P3(player.X + dir.X * exit + side.X * pass, y, player.Z + dir.Z * exit + side.Z * pass);
            return new List<P3> { beside, away };
        }

        // Leave/cleanup: never a fighting bird, never while a player can see it.
        internal static bool CanDespawn(bool fighting, bool visible, double age, double limit, float nearestPlayer, float farRange)
        {
            if (fighting || visible) return false;
            return age >= limit || nearestPlayer > farRange;
        }
    }
}
