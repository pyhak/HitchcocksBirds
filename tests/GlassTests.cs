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

static class BaseAttackTests
{
    sealed class W : IVoxels
    {
        internal readonly Dictionary<Cell, Vox> Map = new Dictionary<Cell, Vox>();
        public bool Loaded(int x, int z) { return true; }
        public Vox Get(int x, int y, int z)
        {
            if (y <= 0) return Vox.Terrain;
            Vox v;
            return Map.TryGetValue(new Cell(x, y, z), out v) ? v : Vox.Air;
        }
    }

    // Closed hut x0..6 z0..6, walls y1..3, roof y4; player inside at (3,1,3).
    static W Hut()
    {
        var w = new W();
        for (int x = 0; x <= 6; x++) for (int z = 0; z <= 6; z++)
        {
            w.Map[new Cell(x, 4, z)] = Vox.Solid;
            if (x == 0 || x == 6 || z == 0 || z == 6) for (int y = 1; y <= 3; y++) w.Map[new Cell(x, y, z)] = Vox.Solid;
        }
        return w;
    }

    static void WeakestReachableShellBlock()
    {
        var w = Hut();
        var weak = new Cell(6, 2, 3);
        EntryPlan plan;
        var above = new Cell(6, 3, 3);
        T.True(GlassEntry.Structure(w, c => c.Equals(weak) || c.Equals(above) ? 10 : 500, new Cell(20, 8, 3), new Cell(3, 1, 3), out plan), "plan");
        T.True(plan.Glass[0].Equals(weak) && plan.Glass.Count == 2, "weakest 2-high wall opening");
        T.True(plan.Structural && GlassEntry.GlassLeft(w, plan), "still standing");
        w.Map.Remove(weak);
        T.True(GlassEntry.GlassLeft(w, plan), "upper block left");
        w.Map.Remove(above);
        T.False(GlassEntry.GlassLeft(w, plan), "broken");
    }

    static void RoofIsACandidate()
    {
        var w = Hut();
        var roof = new Cell(3, 4, 3);
        EntryPlan plan;
        T.True(GlassEntry.Structure(w, c => c.Equals(roof) ? 1 : 500, new Cell(3, 12, 3), new Cell(3, 1, 3), out plan), "plan");
        T.True(plan.Glass[0].Equals(roof) && plan.Outside.Y == 5, "attack from above");
    }

    static void OrdinaryRoofEntryOnlyFromAbove()
    {
        var w = Hut();
        EntryPlan plan;
        var player = new Cell(3, 1, 3);
        T.True(GlassEntry.Structure(w, c => c.Y == 4 ? 500 : 1, new Cell(3, 7, 3), player, out plan, true), "roof");
        T.True(plan.Outside.Y == 5 && plan.Inside.Y == 3 && plan.Glass.Count == 1, "ignore weaker walls");
        T.False(GlassEntry.Structure(w, c => 1, new Cell(7, 3, 3), player, out plan, true), "below roof");
        for (int x = 0; x <= 6; x++) for (int z = 0; z <= 6; z++) w.Map[new Cell(x, 5, z)] = Vox.Solid;
        T.False(GlassEntry.Structure(w, c => 1, new Cell(3, 7, 3), player, out plan, true), "double layer");
    }

    static void NeverDigsRock()
    {
        var w = new W();
        // Player in a cave: all surroundings terrain.
        for (int x = -12; x <= 12; x++) for (int z = -12; z <= 12; z++) for (int y = 1; y <= 10; y++)
            if (!(x == 0 && z == 0 && y <= 2)) w.Map[new Cell(x, y, z)] = Vox.Terrain;
        EntryPlan plan;
        T.False(GlassEntry.Structure(w, c => 1, new Cell(0, 20, 0), new Cell(0, 1, 0), out plan), "rock is never a target");
    }
}
