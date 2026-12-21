using System;
using System.Collections.Generic;
using System.Linq;
using HitchcocksBirds.Core;

static class AllocatorTests
{
    static PoiKey Key(int id) { return new PoiKey("w", id, "p", id * 100, 0, 0, 0); }

    static List<Candidate> Grid(int n, int y, bool edge = false)
    {
        var list = new List<Candidate>();
        for (int x = 0; x < n; x++)
            for (int z = 0; z < n; z++)
                list.Add(new Candidate { Stand = new Cell(x, y, z), Support = Vox.Solid, Exposure = Exposure.Open, Edge = edge, Clearance = 99 });
        return list;
    }

    static Allocation Alloc(PoiContext<SlotState> c, int volume, int index, Cell original, IList<Candidate> cand,
        out Cell perch, Func<Cell, bool> visible = null)
    {
        return PerchAllocator.Allocate(c, c.Slot(volume, index), original, cand, visible, out perch);
    }

    static void NearbyPoleWinsButHiddenAndReservedStillMatter()
    {
        var c = new PoiRegistry<SlotState>().Get(Key(1), 0);
        var roof = new Cell(0, 5, 0);
        var pole = new Cell(8, 10, 0);
        var cand = Grid(1, 5);
        cand.Add(new Candidate { Stand = pole, Support = Vox.Solid, Exposure = Exposure.Open, Clearance = 9 });
        var poles = new HashSet<Cell> { pole };
        Cell p;
        PerchAllocator.Allocate(c, c.Slot(0, 0), roof, cand, x => x.Equals(pole), out p, poles);
        T.True(p.Equals(roof), "hidden roof beats visible pole");
        PerchAllocator.Release(c, c.Slot(0, 0));
        PerchAllocator.Allocate(c, c.Slot(0, 1), roof, cand, null, out p, poles);
        T.True(p.Equals(pole), "prefer available pole");
        PerchAllocator.Allocate(c, c.Slot(0, 2), roof, cand, null, out p, poles);
        T.True(p.Equals(roof), "do not reuse pole");
    }

    static void ManySlotsGetDistinctCellsUntilSpaceRunsOut()
    {
        var c = new PoiRegistry<SlotState>().Get(Key(1), 0);
        var cand = Grid(6, 5);
        var cells = new HashSet<Cell>();
        int news = 0, crowded = 0, none = 0;
        for (int i = 0; i < 40; i++)
        {
            Cell p;
            var a = Alloc(c, 0, i, new Cell(3, 5, 3), cand, out p);
            if (a == Allocation.NoSpace) { none++; continue; }
            T.True(cells.Add(p), "unique cell " + p);
            if (a == Allocation.New) news++; else crowded++;
        }
        T.Eq(36, cells.Count, "every candidate used once");
        T.Eq(4, none, "excess slots deferred, not dropped or duplicated");
        T.True(news >= 9 && crowded > 0, "spaced first, then crowded: " + news + "/" + crowded);
        T.Eq(36, c.Slots.Count, "no reservation for deferred slots");
    }

    static void SpacedPassKeepsGapOnSameLevel()
    {
        var c = new PoiRegistry<SlotState>().Get(Key(1), 0);
        var cand = Grid(3, 5);
        Cell a, b;
        Alloc(c, 0, 0, new Cell(0, 5, 0), cand, out a);
        T.Eq(Allocation.New, Alloc(c, 0, 1, new Cell(0, 5, 0), cand, out b), "second spaced");
        T.True(Math.Abs(a.X - b.X) > 1 || Math.Abs(a.Z - b.Z) > 1, "gap " + a + " " + b);
    }

    static void SameXZOnSeparateFloors()
    {
        var c = new PoiRegistry<SlotState>().Get(Key(1), 0);
        var cand = new List<Candidate> {
            new Candidate { Stand = new Cell(0, 2, 0), Clearance = 99 }, new Candidate { Stand = new Cell(0, 8, 0), Clearance = 99 } };
        Cell a, b;
        T.Eq(Allocation.New, Alloc(c, 0, 0, new Cell(0, 2, 0), cand, out a), "low");
        T.Eq(Allocation.New, Alloc(c, 1, 0, new Cell(0, 8, 0), cand, out b), "high");
        T.Eq(new Cell(0, 2, 0), a, "low floor"); T.Eq(new Cell(0, 8, 0), b, "high floor");
    }

    static void PrefersOriginalElevation()
    {
        var c = new PoiRegistry<SlotState>().Get(Key(1), 0);
        var cand = Grid(3, 2).Concat(Grid(3, 12)).ToList();
        Cell p;
        Alloc(c, 0, 0, new Cell(1, 11, 1), cand, out p);
        T.Eq(12, p.Y, "upper level for upper floor sleeper");
        Alloc(c, 0, 1, new Cell(1, 1, 1), cand, out p);
        T.Eq(2, p.Y, "lower level for ground floor sleeper");
    }

    static void DeterministicRegardlessOfCandidateOrder()
    {
        var cand = Grid(5, 5);
        var rev = Enumerable.Reverse(cand).ToList();
        Cell a, b;
        Alloc(new PoiRegistry<SlotState>().Get(Key(1), 0), 0, 0, new Cell(2, 5, 9), cand, out a);
        Alloc(new PoiRegistry<SlotState>().Get(Key(1), 0), 0, 0, new Cell(2, 5, 9), rev, out b);
        T.Eq(a, b, "same choice");
    }

    static void SameSlotKeepsPerchUntilInvalid()
    {
        var c = new PoiRegistry<SlotState>().Get(Key(1), 0);
        var cand = Grid(4, 5);
        Cell a, b;
        Alloc(c, 0, 0, new Cell(0, 5, 0), cand, out a);
        T.Eq(Allocation.Kept, Alloc(c, 0, 0, new Cell(3, 5, 3), cand, out b), "kept");
        T.Eq(a, b, "same perch");
        var damaged = cand.Where(k => !k.Stand.Equals(a)).ToList();
        T.Eq(Allocation.New, Alloc(c, 0, 0, new Cell(0, 5, 0), damaged, out b), "moved after support lost");
        T.False(a.Equals(b), "different perch");
        T.Eq(1, c.Slots.Count, "still one reservation");
    }

    static void HiddenPreferredVisibleAsLastResort()
    {
        var c = new PoiRegistry<SlotState>().Get(Key(1), 0);
        var cand = Grid(3, 5);
        Func<Cell, bool> visible = k => k.Z != 2;
        Cell p;
        Alloc(c, 0, 0, new Cell(1, 5, 0), cand, out p, visible);
        T.Eq(2, p.Z, "hidden row although farther");
        var c2 = new PoiRegistry<SlotState>().Get(Key(1), 0);
        T.Eq(Allocation.New, Alloc(c2, 0, 0, new Cell(1, 5, 0), cand, out p, k => true), "all visible still allocates");
    }

    static void NoCrossPoiOwnership()
    {
        var r = new PoiRegistry<SlotState>();
        var a = r.Get(Key(1), 0); var b = r.Get(Key(2), 0);
        var cand = Grid(1, 5);
        Cell p;
        T.Eq(Allocation.New, Alloc(a, 0, 0, new Cell(0, 5, 0), cand, out p), "a");
        T.Eq(Allocation.New, Alloc(b, 0, 0, new Cell(0, 5, 0), cand, out p), "b has its own reservations");
        bool threw = false;
        try { PerchAllocator.Allocate(a, b.Slot(0, 0), p, cand, null, out p); } catch (ArgumentException) { threw = true; }
        T.True(threw, "slot of another POI rejected");
    }

    static void ReleaseAndResetFreeSpace()
    {
        var r = new PoiRegistry<SlotState>();
        var c = r.Get(Key(1), 0);
        var cand = Grid(1, 5);
        Cell p;
        Alloc(c, 0, 0, new Cell(0, 5, 0), cand, out p);
        T.Eq(Allocation.NoSpace, Alloc(c, 0, 1, new Cell(0, 5, 0), cand, out p), "full");
        PerchAllocator.Release(c, c.Slot(0, 0));
        T.Eq(Allocation.New, Alloc(c, 0, 1, new Cell(0, 5, 0), cand, out p), "after release");
        r.Reset(Key(1), 0, 1);
        T.Eq(Allocation.New, Alloc(c, 0, 0, new Cell(0, 5, 0), cand, out p), "after reset (new generation)");
    }

    static void GroundLevelPerchOnlyWhenNothingHigherIsFree()
    {
        var c = new PoiRegistry<SlotState>().Get(Key(1), 0);
        var cand = new List<Candidate> {
            new Candidate { Stand = new Cell(0, 39, 0), Clearance = 1 },     // porch floor next to the door
            new Candidate { Stand = new Cell(0, 44, 3), Clearance = 6 } };   // porch roof
        Cell p;
        Alloc(c, 0, 0, new Cell(0, 38, 0), cand, out p);
        T.Eq(44, p.Y, "porch roof beats the step for a ground floor sleeper");
        Alloc(c, 0, 1, new Cell(0, 38, 0), cand, out p);
        T.Eq(39, p.Y, "low perch still used when higher ones are taken");
    }
}
