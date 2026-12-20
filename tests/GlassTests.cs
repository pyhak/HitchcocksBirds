using System.Collections.Generic;
using HitchcocksBirds.Core;

static class GlassTests
{
    sealed class World : IVoxels
    {
        internal readonly Dictionary<Cell, Vox> Map = new Dictionary<Cell, Vox>();
        public bool Loaded(int x, int z) { return true; }
        public Vox Get(int x, int y, int z)
        {
            if (y <= 0) return Vox.Terrain;
            Vox v;
            return Map.TryGetValue(new Cell(x, y, z), out v) ? v : Vox.Air;
        }
        internal void Set(int x, int y, int z, Vox v) { Map[new Cell(x, y, z)] = v; }
    }

    // Closed house x 0..8, z 0..8, floor y0 (terrain), walls y1..4, roof y5. Window in the south wall (z=0).
    static World House(int windowHeight, Vox pane = Vox.Glass)
    {
        var w = new World();
        for (int x = 0; x <= 8; x++)
            for (int z = 0; z <= 8; z++)
            {
                w.Set(x, 5, z, Vox.Solid);
                if (x == 0 || x == 8 || z == 0 || z == 8)
                    for (int y = 1; y <= 4; y++) w.Set(x, y, z, Vox.Solid);
            }
        for (int y = 1; y < 1 + windowHeight; y++) w.Set(4, y + 1, 0, pane);
        return w;
    }

    static readonly Cell Player = new Cell(4, 1, 5), Bird = new Cell(4, 8, -12);

    static void TwoHighWindowIsTheEntry()
    {
        var w = House(2);
        EntryPlan plan;
        T.True(GlassEntry.Plan(w, Bird, Player, out plan), "plan");
        T.True(plan.Outside.Equals(new Cell(4, 2, -1)) && plan.Inside.Equals(new Cell(4, 2, 1)), "through the window");
        T.Eq(2, plan.Glass.Count, "both panes");
        T.True(plan.Approach[plan.Approach.Count - 1].Equals(plan.Outside), "approach ends outside");
        T.True(GlassEntry.GlassLeft(w, plan), "glass still there");
        foreach (var g in plan.Glass) w.Map.Remove(g);
        T.False(GlassEntry.GlassLeft(w, plan), "broken");
        T.True(GlassEntry.Open(w, plan), "opening flyable");
    }

    static void OneHighWindowTooSmall()
    {
        EntryPlan plan;
        T.False(GlassEntry.Plan(House(1), Bird, Player, out plan), "no squeezing");
    }

    static void SolidWallsNeverDemolished()
    {
        EntryPlan plan;
        T.False(GlassEntry.Plan(House(2, Vox.Solid), Bird, Player, out plan), "no glass, no entry");
    }

    static void BoardedOpeningAborts()
    {
        var w = House(2);
        EntryPlan plan;
        GlassEntry.Plan(w, Bird, Player, out plan);
        foreach (var g in plan.Glass) w.Map.Remove(g);
        w.Set(plan.Inside.X, plan.Inside.Y, plan.Inside.Z, Vox.Solid);   // player blocked it from inside
        T.False(GlassEntry.Open(w, plan), "blocked");
    }
}
