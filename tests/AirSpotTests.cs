using System.Collections.Generic;
using HitchcocksBirds.Core;

static class AirSpotTests
{
    sealed class W : IVoxels
    {
        internal readonly HashSet<Cell> Solid = new HashSet<Cell>();
        internal int LoadedFromX = int.MinValue;
        public bool Loaded(int x, int z) { return x >= LoadedFromX; }
        public Vox Get(int x, int y, int z) { return y <= 0 ? Vox.Terrain : Solid.Contains(new Cell(x, y, z)) ? Vox.Solid : Vox.Air; }
        internal int Height(int x, int z) { int h = 0; for (int y = 1; y < 256; y++) if (Solid.Contains(new Cell(x, y, z))) h = y; return h; }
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
        T.True(s.Y == 1 && s.X == 5, "open ground outside");
    }

    static void UnloadedOrNoHeadroom()
    {
        var w = new W { LoadedFromX = 1000 };
        Cell s;
        T.False(AirSpot.Find(w, w.Height, new Cell(0, 1, 0), new Cell(10, 3, 10), out s), "not loaded");
    }
}
