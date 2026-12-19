using System;
using System.Collections.Generic;

namespace HitchcocksBirds.Core
{
    // Per-slot state of the general path, stored in the slot's own POI context.
    internal sealed class SlotState
    {
        internal Cell Perch;
        internal int BirdClass = -1;
    }

    internal enum Allocation { Kept, New, Crowded, NoSpace }

    // E2.4: choose one exterior perch for one vanilla slot. Reservations live in the POI context, so
    // ownership never crosses POIs. Pass 1 keeps a one-cell gap around other birds on the same level;
    // pass 2 (crowded) only forbids the exact cell. NoSpace means: defer the spawn, never fall back
    // to the original class or drop the slot (retry policy in the spawn integration, E2.5).
    internal static class PerchAllocator
    {
        internal const float ElevationWeight = 2f;   // per block away from the original spawn height
        internal const float DistanceWeight = 0.5f;  // per block horizontal distance to the original spawn
        internal const float CoveredPenalty = 1f;
        internal const float EdgeBonus = 1f;
        internal const float VisiblePenalty = 1000f; // soft: visible perches only when nothing hidden is free

        internal static Allocation Allocate(PoiContext<SlotState> poi, SlotKey slot, Cell original,
            IList<Candidate> candidates, Func<Cell, bool> visible, out Cell perch)
        {
            perch = default(Cell);
            if (!slot.Poi.Equals(poi.Key)) throw new ArgumentException("slot of another POI");
            SlotState state;
            if (poi.Slots.TryGetValue(slot, out state) && Contains(candidates, state.Perch))
            {
                perch = state.Perch;
                return Allocation.Kept;
            }
            var taken = new List<Cell>();
            foreach (var pair in poi.Slots) if (!pair.Key.Equals(slot)) taken.Add(pair.Value.Perch);
            for (int pass = 0; pass < 2; pass++)
            {
                bool found = false;
                float best = float.MaxValue;
                foreach (var c in candidates)
                {
                    if (Blocked(c.Stand, taken, pass == 0)) continue;
                    float score = Score(c, original) + (visible != null && visible(c.Stand) ? VisiblePenalty : 0f);
                    if (!found || score < best || (score == best && Before(c.Stand, perch)))
                    {
                        best = score;
                        perch = c.Stand;
                        found = true;
                    }
                }
                if (!found) continue;
                if (state == null) poi.Slots[slot] = state = new SlotState();
                state.Perch = perch;
                return pass == 0 ? Allocation.New : Allocation.Crowded;
            }
            return Allocation.NoSpace;
        }

        internal static void Release(PoiContext<SlotState> poi, SlotKey slot) { poi.Slots.Remove(slot); }

        internal static float Score(Candidate c, Cell original)
        {
            float dx = c.Stand.X - original.X, dz = c.Stand.Z - original.Z;
            return ElevationWeight * Math.Abs(c.Stand.Y - original.Y) +
                   DistanceWeight * (float)Math.Sqrt(dx * dx + dz * dz) +
                   (c.Exposure == Exposure.Covered ? CoveredPenalty : 0f) - (c.Edge ? EdgeBonus : 0f);
        }

        // Spaced: no other bird in the 3x3 cells around on the same level (|dy| < 2).
        static bool Blocked(Cell c, List<Cell> taken, bool spaced)
        {
            foreach (var t in taken)
            {
                if (t.Equals(c)) return true;
                if (spaced && Math.Abs(t.X - c.X) <= 1 && Math.Abs(t.Z - c.Z) <= 1 && Math.Abs(t.Y - c.Y) < 2) return true;
            }
            return false;
        }

        static bool Contains(IList<Candidate> candidates, Cell cell)
        {
            foreach (var c in candidates) if (c.Stand.Equals(cell)) return true;
            return false;
        }

        static bool Before(Cell a, Cell b)
        {
            if (a.X != b.X) return a.X < b.X;
            if (a.Y != b.Y) return a.Y < b.Y;
            return a.Z < b.Z;
        }
    }
}
