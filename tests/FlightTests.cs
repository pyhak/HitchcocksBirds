using System.Collections.Generic;
using HitchcocksBirds.Core;

static class FlightTests
{
    sealed class World : IVoxels
    {
        internal readonly HashSet<Cell> Solid = new HashSet<Cell>();
        internal int UnloadedX = int.MaxValue;
        public bool Loaded(int x, int z) { return x < UnloadedX; }
        public Vox Get(int x, int y, int z) { return y <= 0 || Solid.Contains(new Cell(x, y, z)) ? Vox.Solid : Vox.Air; }
        internal void Box(int x1, int y1, int z1, int x2, int y2, int z2)
        {
            for (int x = x1; x <= x2; x++) for (int y = y1; y <= y2; y++) for (int z = z1; z <= z2; z++) Solid.Add(new Cell(x, y, z));
        }
    }

    static bool AllClear(World w, List<Cell> p)
    {
        for (int i = 0; i + 1 < p.Count; i++) if (!FlightPath.Clear(w, p[i], p[i + 1])) return false;
        return true;
    }

    static void OpenSkyIsOneLeg()
    {
        var w = new World();
        var p = FlightPath.Find(w, new Cell(0, 10, 0), new Cell(20, 6, 5));
        T.True(p != null, "found");
        T.Eq(2, p.Count, "straight");
    }

    static void GoesAroundAWallNotThroughIt()
    {
        var w = new World();
        w.Box(10, 1, -6, 10, 12, 6);   // wall between start and goal
        var p = FlightPath.Find(w, new Cell(2, 4, 0), new Cell(18, 4, 0));
        T.True(p != null, "found");
        T.True(p.Count > 2, "detour");
        T.True(AllClear(w, p), "every leg in air");
    }

    static void ClosedRoomUnreachable()
    {
        var w = new World();
        w.Box(0, 1, 0, 8, 8, 8);
        for (int x = 1; x <= 7; x++) for (int y = 2; y <= 7; y++) for (int z = 1; z <= 7; z++) w.Solid.Remove(new Cell(x, y, z));
        T.True(FlightPath.Find(w, new Cell(20, 4, 4), new Cell(4, 3, 4), 5000) == null, "no path into a sealed room");
    }

    static void HeadroomRequired()
    {
        var w = new World();
        w.Box(5, 5, 0, 5, 5, 0);   // overhang right above the goal
        T.True(FlightPath.Find(w, new Cell(0, 4, 0), new Cell(5, 4, 0)) == null, "goal without headroom");
    }

    static void UnloadedChunksBlock()
    {
        var w = new World { UnloadedX = 10 };
        T.True(FlightPath.Find(w, new Cell(0, 5, 0), new Cell(12, 5, 0)) == null, "goal unloaded");
    }

    static void HiddenStartDeterministic()
    {
        var w = new World();
        Cell a, b;
        List<Cell> pa, pb;
        System.Func<Cell, bool> hidden = c => c.X < 0;   // viewer sees only x >= 0
        T.True(FlightPath.Start(w, new Cell(0, 5, 0), hidden, out a, out pa), "start");
        T.True(a.X < 0, "hidden side");
        FlightPath.Start(w, new Cell(0, 5, 0), hidden, out b, out pb);
        T.True(a.Equals(b), "deterministic");
        T.True(pa[pa.Count - 1].Equals(new Cell(0, 5, 0)), "ends at goal");
    }
}
