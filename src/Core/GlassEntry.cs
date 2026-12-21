using System;
using System.Collections.Generic;

namespace HitchcocksBirds.Core
{
    // E4.4: entry plan through a glass opening. Only glass is ever broken (no wall demolition). An opening
    // is the glass cell g (plus the glass right above it when present) between an outside cell o and an
    // inside cell i on the same horizontal axis, such that after removing the glass the bird can fly
    // o -> g -> i and on to the sheltered player.
    internal struct EntryPlan
    {
        internal Cell Outside, Inside;
        internal List<Cell> Glass;
        internal List<Cell> Approach;   // bird -> Outside
        internal bool Structural;       // placed block, including a roof
    }

    internal static class GlassEntry
    {
        internal const int SearchRadius = 12;     // glass within this distance of the player
        internal const int MaxPathTries = 3;

        sealed class Overlay : IVoxels
        {
            readonly IVoxels w; readonly HashSet<Cell> air;
            internal Overlay(IVoxels w, IEnumerable<Cell> air) { this.w = w; this.air = new HashSet<Cell>(air); }
            public bool Loaded(int x, int z) { return w.Loaded(x, z); }
            public Vox Get(int x, int y, int z) { return air.Contains(new Cell(x, y, z)) ? Vox.Air : w.Get(x, y, z); }
        }

        static readonly int[,] Axes = { { 1, 0 }, { -1, 0 }, { 0, 1 }, { 0, -1 } };

        internal static bool Plan(IVoxels w, Cell bird, Cell player, out EntryPlan plan)
        {
            plan = default(EntryPlan);
            var options = new List<KeyValuePair<float, EntryPlan>>();
            int r = SearchRadius;
            for (int x = player.X - r; x <= player.X + r; x++)
                for (int z = player.Z - r; z <= player.Z + r; z++)
                {
                    if (!w.Loaded(x, z)) continue;
                    for (int y = Math.Max(1, player.Y - 3); y <= player.Y + 4; y++)
                    {
                        if (w.Get(x, y, z) != Vox.Glass || w.Get(x, y - 1, z) == Vox.Glass) continue; // bottom pane only
                        var glass = new List<Cell> { new Cell(x, y, z) };
                        if (w.Get(x, y + 1, z) == Vox.Glass) glass.Add(new Cell(x, y + 1, z));
                        var open = new Overlay(w, glass);
                        for (int a = 0; a < 4; a++)
                        {
                            var o = new Cell(x + Axes[a, 0], y, z + Axes[a, 1]);
                            var i = new Cell(x - Axes[a, 0], y, z - Axes[a, 1]);
                            if (!FlightPath.Flyable(w, o) || !FlightPath.Flyable(open, i) || !FlightPath.Flyable(open, glass[0])) continue;
                            // Outside must be nearer the bird than inside (approach from the bird's side).
                            if (Dist(o, bird) >= Dist(i, bird) && Dist(o, player) <= Dist(i, player)) continue;
                            options.Add(new KeyValuePair<float, EntryPlan>(Dist(o, bird) + Dist(i, player),
                                new EntryPlan { Outside = o, Inside = i, Glass = glass }));
                        }
                    }
                }
            options.Sort((p, q) => p.Key != q.Key ? p.Key.CompareTo(q.Key) : Order(p.Value.Outside, q.Value.Outside));
            int tries = 0;
            foreach (var option in options)
            {
                if (++tries > MaxPathTries) break;
                var open = new Overlay(w, option.Value.Glass);
                var approach = FlightPath.Find(w, bird, option.Value.Outside, FlightPath.MaxNodes / 3);
                if (approach == null) continue;
                // Inside must lead to the player (feet cell, or any flyable cell next to it).
                if (FlightPath.Find(open, option.Value.Inside, Near(open, player), 4000) == null) continue;
                plan = option.Value;
                plan.Approach = approach;
                return true;
            }
            return false;
        }

        // After the glass is gone: is the opening still flyable (no new block placed, glass really broken)?
        internal static bool Open(IVoxels w, EntryPlan plan)
        {
            return FlightPath.Flyable(w, plan.Outside) && FlightPath.Flyable(w, plan.Glass[0]) && FlightPath.Flyable(w, plan.Inside);
        }

        internal static bool GlassLeft(IVoxels w, EntryPlan plan)
        {
            foreach (var g in plan.Glass)
            {
                var v = w.Get(g.X, g.Y, g.Z);
                if (v == Vox.Glass || (plan.Structural && v == Vox.Solid)) return true;
            }
            return false;
        }

        // E7.3 Blood Moon: the weakest placed shell block (Solid or Glass, never Terrain/Vehicle) within
        // SearchRadius of the player that separates reachable outside air from air leading to the player.
        // Horizontal and vertical sides (walls, roofs, hatches). Score = block hp + 4 * distance to player.
        // Bounded: one scan per request, MaxPathTries route checks. No route -> false (birds keep circling;
        // rock is never dug through).
        static readonly int[,] Sides = { { 1, 0, 0 }, { -1, 0, 0 }, { 0, 0, 1 }, { 0, 0, -1 }, { 0, 1, 0 }, { 0, -1, 0 } };

        internal static bool Structure(IVoxels w, Func<Cell, int> hp, Cell bird, Cell player, out EntryPlan plan, bool roofOnly = false)
        {
            plan = default(EntryPlan);
            var options = new List<KeyValuePair<float, EntryPlan>>();
            int r = roofOnly ? 3 : SearchRadius;
            for (int x = player.X - r; x <= player.X + r; x++)
                for (int z = player.Z - r; z <= player.Z + r; z++)
                {
                    if (!w.Loaded(x, z)) continue;
                    for (int y = roofOnly ? player.Y + 2 : Math.Max(1, player.Y - 3); y <= player.Y + 6; y++)
                    {
                        if (roofOnly && y >= bird.Y) continue;
                        var v = w.Get(x, y, z);
                        if (v != Vox.Solid && v != Vox.Glass) continue;
                        var b = new Cell(x, y, z);
                        // A wall opening must be 2 high for the bird: include the placed block above.
                        var up = new Cell(x, y + 1, z);
                        var upKind = w.Get(up.X, up.Y, up.Z);
                        var wall = new List<Cell> { b };
                        if (upKind == Vox.Solid || upKind == Vox.Glass) wall.Add(up);
                        for (int a = 0; a < 6; a++)
                        {
                            if (roofOnly && Sides[a, 1] != 1) continue;
                            bool vertical = Sides[a, 1] != 0;
                            var blocks = vertical ? new List<Cell> { b } : wall;
                            var open = new Overlay(w, blocks);
                            var o = new Cell(x + Sides[a, 0], y + Sides[a, 1], z + Sides[a, 2]);
                            var i = new Cell(x - Sides[a, 0], y - Sides[a, 1], z - Sides[a, 2]);
                            if (!FlightPath.Flyable(open, o) || !FlightPath.Flyable(open, i) || !FlightPath.Flyable(open, b)) continue;
                            if (Dist(i, player) >= Dist(o, player)) continue;
                            float cost = 4 * Dist(b, player);
                            foreach (var c in blocks) cost += hp(c);
                            options.Add(new KeyValuePair<float, EntryPlan>(cost,
                                new EntryPlan { Outside = o, Inside = i, Glass = blocks, Structural = true }));
                        }
                    }
                }
            options.Sort((p, q) => p.Key != q.Key ? p.Key.CompareTo(q.Key) : Order(p.Value.Glass[0], q.Value.Glass[0]));
            int tries = 0;
            foreach (var option in options)
            {
                if (++tries > MaxPathTries) break;
                var approach = FlightPath.Find(w, bird, option.Value.Outside, FlightPath.MaxNodes / 3);
                if (approach == null) continue;
                var open = new Overlay(w, option.Value.Glass);
                if (FlightPath.Find(open, option.Value.Inside, Near(open, player), 4000) == null) continue;
                plan = option.Value;
                plan.Approach = approach;
                return true;
            }
            return false;
        }

        static Cell Near(IVoxels w, Cell p)
        {
            if (FlightPath.Flyable(w, p)) return p;
            for (int a = 0; a < 4; a++)
            {
                var c = new Cell(p.X + Axes[a, 0], p.Y, p.Z + Axes[a, 1]);
                if (FlightPath.Flyable(w, c)) return c;
            }
            return new Cell(p.X, p.Y + 1, p.Z);
        }

        static float Dist(Cell a, Cell b)
        {
            float dx = a.X - b.X, dy = a.Y - b.Y, dz = a.Z - b.Z;
            return (float)Math.Sqrt(dx * dx + dy * dy + dz * dz);
        }

        static int Order(Cell a, Cell b)
        {
            return a.X != b.X ? a.X.CompareTo(b.X) : a.Y != b.Y ? a.Y.CompareTo(b.Y) : a.Z.CompareTo(b.Z);
        }
    }
}
