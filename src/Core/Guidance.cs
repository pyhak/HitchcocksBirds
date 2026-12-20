using System;
using System.Collections.Generic;

namespace HitchcocksBirds.Core
{
    internal struct P3
    {
        internal readonly float X, Y, Z;
        internal P3(float x, float y, float z) { X = x; Y = y; Z = z; }
        internal float Dist(P3 o) { float dx = X - o.X, dy = Y - o.Y, dz = Z - o.Z; return (float)Math.Sqrt(dx * dx + dy * dy + dz * dz); }
        public override string ToString() { return "(" + X.ToString("0.0") + "," + Y.ToString("0.0") + "," + Z.ToString("0.0") + ")"; }
    }

    // E3.3: vanilla Clear guidance is keyed by volume Center. This map remembers, per objective, which
    // point is shown for each revealed center so vanilla add/remove calls can be translated and the
    // marker can follow the bird.
    internal sealed class GuidanceMap
    {
        internal const float MoveThreshold = 1.5f;
        const float Same = 0.05f;
        readonly Dictionary<P3, P3> shown = new Dictionary<P3, P3>(new P3Comparer());

        internal int Count { get { return shown.Count; } }

        // Vanilla adds `position`. Returns the point to show: the bird if known, else the center.
        // A position that is already a shown point (our own re-add) passes unchanged.
        internal P3 OnAdd(P3 position, P3? bird)
        {
            foreach (var s in shown.Values) if (s.Dist(position) < Same) return position;
            var point = bird ?? position;
            shown[position] = point;
            return point;
        }

        // Vanilla removes by center; translate to the shown point. Unknown positions pass unchanged.
        internal P3 OnRemove(P3 position)
        {
            P3 point;
            if (!shown.TryGetValue(position, out point)) return position;
            shown.Remove(position);
            return point;
        }

        // Centers whose shown point should move: bird now at a different place (> threshold).
        internal List<KeyValuePair<P3, P3>> Moves(Func<P3, P3?> birdOf)
        {
            var moves = new List<KeyValuePair<P3, P3>>();
            foreach (var pair in shown)
            {
                var bird = birdOf(pair.Key);
                if (bird.HasValue && bird.Value.Dist(pair.Value) > MoveThreshold)
                    moves.Add(new KeyValuePair<P3, P3>(pair.Key, bird.Value));
            }
            return moves;
        }

        internal P3 Shown(P3 center) { return shown[center]; }
        internal void Set(P3 center, P3 point) { shown[center] = point; }

        sealed class P3Comparer : IEqualityComparer<P3>
        {
            public bool Equals(P3 a, P3 b) { return a.X == b.X && a.Y == b.Y && a.Z == b.Z; }
            public int GetHashCode(P3 p) { unchecked { return (p.X.GetHashCode() * 397 ^ p.Y.GetHashCode()) * 397 ^ p.Z.GetHashCode(); } }
        }
    }
}
