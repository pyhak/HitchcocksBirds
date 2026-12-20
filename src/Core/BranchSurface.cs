using System;

namespace HitchcocksBirds.Core
{
    // Vertical intersection with the actual mesh triangle. The XZ barycentric coordinates
    // exclude points beyond the edges, including zero-area vertical projections.
    internal static class BranchSurface
    {
        internal static bool Height(P3 a, P3 b, P3 c, P3 point, out float y)
        {
            y = 0;
            float abx = b.X - a.X, abz = b.Z - a.Z;
            float acx = c.X - a.X, acz = c.Z - a.Z;
            float apx = point.X - a.X, apz = point.Z - a.Z;
            float det = abx * acz - abz * acx;
            if (Math.Abs(det) < .00001f) return false;
            float u = (apx * acz - apz * acx) / det;
            float v = (abx * apz - abz * apx) / det;
            if (u < -.001f || v < -.001f || u + v > 1.001f) return false;
            y = a.Y + u * (b.Y - a.Y) + v * (c.Y - a.Y);
            return true;
        }

        internal static bool Underside(bool sameComponent, float normalY, float depth)
        {
            return sameComponent && normalY < -.35f && depth >= .12f && depth <= 1.2f;
        }

        // Mesh measurements are in model-local units; the placed tree is scaled (often 1.5-3x).
        // thick: distance from the top face down to the nearest connected underside (local units).
        // over: distance up to the nearest overhanging face of the same solid part (local units),
        // float.MaxValue if none. Thin needle/leaf cards of other components never block a perch.
        internal static bool Perchable(float thick, float over, float scale)
        {
            if (scale <= 0 || float.IsInfinity(scale) || float.IsNaN(scale)) return false;
            float t = thick * scale, o = over * scale;
            return t >= .12f && t <= 1.2f && !(o > .06f && o < .75f);
        }
    }
}
