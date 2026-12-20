using System.Collections.Generic;
using HitchcocksBirds.Core;

static class AirSpotTests
{
    sealed class W : IVoxels
    {
        internal readonly HashSet<Cell> Solid = new HashSet<Cell>();
        internal int LoadedFromX = int.MinValue;
        public bool Loaded(int x, int z) { return x >= LoadedFromX; }
        public Vox Get(int x, int y, int z) { return y <= 1 ? Vox.Terrain : Solid.Contains(new Cell(x, y, z)) ? Vox.Solid : Vox.Air; }
        internal int Height(int x, int z) { int h = 1; for (int y = 1; y < 256; y++) if (Solid.Contains(new Cell(x, y, z))) h = y; return h; }
    }

    static void TowerTopNotInside()
    {
        var w = new W();
        for (int x = 0; x <= 10; x++) for (int z = 0; z <= 10; z++) for (int y = 1; y <= 20; y++) w.Solid.Add(new Cell(x, y, z));
        Cell s;
        T.True(AirSpot.Find(w, w.Height, new Cell(2, 2, 2), new Cell(8, 6, 8), out s), "found");
        T.True(s.Y == 21 && s.X == 5 && s.Z == 5, "on the tower top above the volume " + s);
    }

    static void RoofBeatsGround()
    {
        var w = new W();
        for (int x = 0; x <= 3; x++) for (int z = 0; z <= 3; z++) w.Solid.Add(new Cell(x, 4, z));  // small roof off-centre
        Cell s;
        T.True(AirSpot.Find(w, w.Height, new Cell(0, 1, 0), new Cell(10, 3, 10), out s), "found");
        T.True(s.Y == 5, "roof, not ground " + s);
    }

    static void GroundWhenNothingElse()
    {
        var w = new W();
        Cell s;
        T.True(AirSpot.Find(w, w.Height, new Cell(0, 1, 0), new Cell(10, 3, 10), out s), "found");
        T.True(s.Y == 2 && s.X == 5, "open ground outside");
    }

    static void UnloadedOrNoHeadroom()
    {
        var w = new W { LoadedFromX = 1000 };
        Cell s;
        T.False(AirSpot.Find(w, w.Height, new Cell(0, 1, 0), new Cell(10, 3, 10), out s), "not loaded");
    }

    // R1 last-resort path: every doubtful column is rejected so the caller defers instead of guessing.
    static void ColumnTopRejectsDoubt()
    {
        var w = new W();
        Cell s;
        T.True(AirSpot.ColumnTop(w, w.Height, 3, 3, out s) && s.Y == 2, "plain ground");
        T.False(AirSpot.ColumnTop(new W { LoadedFromX = 100 }, w.Height, 3, 3, out s), "unloaded column");
        T.False(AirSpot.ColumnTop(w, (x, z) => 0, 3, 3, out s), "height 0 (unknown)");
        T.False(AirSpot.ColumnTop(w, (x, z) => 255, 3, 3, out s), "height at world top");
        T.False(AirSpot.ColumnTop(w, (x, z) => 30, 3, 3, out s), "stale height: support is air (destroyed roof)");
        var low = new W();
        low.Solid.Add(new Cell(3, 4, 3)); low.Solid.Add(new Cell(3, 6, 3));   // roof under an overhang: no headroom
        T.False(AirSpot.ColumnTop(low, (x, z) => 4, 3, 3, out s), "no headroom");
    }
}
