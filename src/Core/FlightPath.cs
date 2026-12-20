using System;
using System.Collections.Generic;

namespace HitchcocksBirds.Core
{
    // E4.3: bounded flight planning through exterior air. A cell is flyable when it and the cell above
    // are air and loaded (bird body + wings). A* on the 26-neighbourhood inside a box around start and
    // goal, capped node budget, then string pulling with a voxel line test so the flight uses few legs.
    internal static class FlightPath
    {
        internal const int MaxNodes = 30000;
        internal const int BoxMargin = 12;

        internal static bool Flyable(IVoxels w, Cell c)
        {
            return w.Loaded(c.X, c.Z) && w.Get(c.X, c.Y, c.Z) == Vox.Air && w.Get(c.X, c.Y + 1, c.Z) == Vox.Air;
        }

        // Every sampled point on the segment is flyable (supersampled DDA-free walk, 3 samples per block).
        internal static bool Clear(IVoxels w, Cell a, Cell b)
        {
            float dx = b.X - a.X, dy = b.Y - a.Y, dz = b.Z - a.Z;
            int n = Math.Max(1, (int)Math.Ceiling(Math.Sqrt(dx * dx + dy * dy + dz * dz) * 3));
            for (int i = 0; i <= n; i++)
            {
                float t = (float)i / n;
                var c = new Cell((int)Math.Floor(a.X + .5f + dx * t), (int)Math.Floor(a.Y + .5f + dy * t), (int)Math.Floor(a.Z + .5f + dz * t));
                if (!Flyable(w, c)) return false;
            }
            return true;
        }

        // Path of cells from start to goal (both included) or null when unreachable within the budget.
        internal static List<Cell> Find(IVoxels w, Cell start, Cell goal, int maxNodes = MaxNodes)
        {
            if (!Flyable(w, start) || !Flyable(w, goal)) return null;
            int x0 = Math.Min(start.X, goal.X) - BoxMargin, x1 = Math.Max(start.X, goal.X) + BoxMargin;
            int z0 = Math.Min(start.Z, goal.Z) - BoxMargin, z1 = Math.Max(start.Z, goal.Z) + BoxMargin;
            int y0 = Math.Max(0, Math.Min(start.Y, goal.Y) - 4), y1 = Math.Min(250, Math.Max(start.Y, goal.Y) + BoxMargin);
            var open = new SortedSet<KeyValuePair<float, int>>(new ByScore());
            var g = new Dictionary<Cell, float>();
            var from = new Dictionary<Cell, Cell>();
            var ids = new Dictionary<int, Cell>();
            int seq = 0;
            g[start] = 0;
            ids[seq] = start;
            open.Add(new KeyValuePair<float, int>(H(start, goal), seq++));
            int expanded = 0;
            var closed = new HashSet<Cell>();
            while (open.Count > 0 && expanded < maxNodes)
            {
                var top = open.Min;
                open.Remove(top);
                var c = ids[top.Value];
                ids.Remove(top.Value);
                if (!closed.Add(c)) continue;
                if (c.Equals(goal)) return Pull(w, Trace(from, c));
                expanded++;
                for (int dx = -1; dx <= 1; dx++)
                    for (int dy = -1; dy <= 1; dy++)
                        for (int dz = -1; dz <= 1; dz++)
                        {
                            if (dx == 0 && dy == 0 && dz == 0) continue;
                            var n = new Cell(c.X + dx, c.Y + dy, c.Z + dz);
                            if (n.X < x0 || n.X > x1 || n.Z < z0 || n.Z > z1 || n.Y < y0 || n.Y > y1 || closed.Contains(n)) continue;
                            if (!Flyable(w, n)) continue;
                            // No corner cutting through solid edges.
                            if ((dx != 0 && dz != 0 || dy != 0) && !Clear(w, c, n)) continue;
                            float cost = g[c] + (float)Math.Sqrt(dx * dx + dy * dy + dz * dz);
                            float old;
                            if (g.TryGetValue(n, out old) && old <= cost) continue;
                            g[n] = cost;
                            from[n] = c;
                            ids[seq] = n;
                            open.Add(new KeyValuePair<float, int>(cost + H(n, goal), seq++));
                        }
            }
            return null;
        }

        static float H(Cell a, Cell b)
        {
            float dx = a.X - b.X, dy = a.Y - b.Y, dz = a.Z - b.Z;
            return (float)Math.Sqrt(dx * dx + dy * dy + dz * dz);
        }

        static List<Cell> Trace(Dictionary<Cell, Cell> from, Cell end)
        {
            var path = new List<Cell> { end };
            Cell c;
            while (from.TryGetValue(path[path.Count - 1], out c)) path.Add(c);
            path.Reverse();
            return path;
        }

        // String pulling: keep only the cells needed for clear straight legs.
        internal static List<Cell> Pull(IVoxels w, List<Cell> path)
        {
            if (path.Count <= 2) return path;
            var result = new List<Cell> { path[0] };
            int i = 0;
            while (i < path.Count - 1)
            {
                int j = path.Count - 1;
                while (j > i + 1 && !Clear(w, path[i], path[j])) j--;
                result.Add(path[j]);
                i = j;
            }
            return result;
        }

        // Deterministic hidden start in the air: rings around the goal at increasing distance and height;
        // first flyable point that is hidden from every viewer and has a path to the goal.
        // At most MaxStartSearches path searches (main-thread budget).
        internal const int MaxStartSearches = 4;

        internal static bool Start(IVoxels w, Cell goal, Func<Cell, bool> hidden, out Cell start, out List<Cell> path)
        {
            start = default(Cell);
            path = null;
            int searches = 0;
            foreach (int r in new[] { 16, 24, 32 })
                foreach (int up in new[] { 6, 10, 14 })
                    for (int k = 0; k < 12; k++)
                    {
                        double a = k * Math.PI / 6;
                        var c = new Cell(goal.X + (int)Math.Round(r * Math.Cos(a)), goal.Y + up, goal.Z + (int)Math.Round(r * Math.Sin(a)));
                        if (!Flyable(w, c) || (hidden != null && !hidden(c))) continue;
                        if (++searches > MaxStartSearches) return false;
                        var p = Find(w, c, goal, MaxNodes / 3);
                        if (p == null) continue;
                        start = c;
                        path = p;
                        return true;
                    }
            return false;
        }

        sealed class ByScore : IComparer<KeyValuePair<float, int>>
        {
            public int Compare(KeyValuePair<float, int> a, KeyValuePair<float, int> b)
            {
                int c = a.Key.CompareTo(b.Key);
                return c != 0 ? c : a.Value.CompareTo(b.Value);
            }
        }
    }
}
