using System.Collections.Generic;
using System.Linq;
using HitchcocksBirds.Core;

static class GeometryTests
{
    sealed class Fake : IVoxels
    {
        internal readonly Dictionary<Cell, Vox> Map = new Dictionary<Cell, Vox>();
        internal readonly HashSet<long> Unloaded = new HashSet<long>();
        public bool Loaded(int x, int z) { return !Unloaded.Contains(((long)x << 32) ^ (uint)z); }
        public Vox Get(int x, int y, int z)
        {
            if (y <= 0) return Vox.Terrain;
            Vox v;
            return Map.TryGetValue(new Cell(x, y, z), out v) ? v : Vox.Air;
        }
        internal void Box(int x1, int y1, int z1, int x2, int y2, int z2, Vox v)
        {
            for (int x = x1; x <= x2; x++) for (int y = y1; y <= y2; y++) for (int z = z1; z <= z2; z++)
                Map[new Cell(x, y, z)] = v;
        }
        internal void Hollow(int x1, int y1, int z1, int x2, int y2, int z2)
        {
            Box(x1 + 1, y1, z1 + 1, x2 - 1, y2, z2 - 1, Vox.Air);
        }
    }

    // House 2..7 x 2..7: floor y1, walls y1..4, closed room y2..4, roof slab y5. Porch in front (z 0..1):
    // floor y1, roof y4. A car (vehicle block) at (9,1,9).
    static Fake House()
    {
        var f = new Fake();
        f.Box(2, 1, 2, 7, 4, 7, Vox.Solid);
        f.Hollow(2, 2, 2, 7, 4, 7);
        f.Box(2, 5, 2, 7, 5, 7, Vox.Solid);
        f.Box(2, 1, 0, 7, 1, 1, Vox.Solid);
        f.Box(2, 4, 0, 7, 4, 1, Vox.Solid);
        f.Map[new Cell(9, 1, 9)] = Vox.Vehicle;
        return f;
    }

    static List<Candidate> Scan(IVoxels f, out PerchScan s, int budget = 0)
    {
        s = new PerchScan(f, new Cell(2, 1, 0), new Cell(6, 5, 8), 1);
        int steps = 0;
        while (!s.Step(budget)) steps++;
        return s.Found;
    }

    static bool Has(List<Candidate> c, int x, int y, int z) { return c.Any(k => k.Stand.Equals(new Cell(x, y, z))); }

    static void RoofIsOpenWithEdges()
    {
        PerchScan s;
        var c = Scan(House(), out s);
        T.Eq(PerchScan.State.Done, s.Phase, "done");
        var roof = c.Where(k => k.Stand.Y == 6).ToList();
        T.Eq(36, roof.Count, "roof cells");
        T.True(roof.All(k => k.Exposure == Exposure.Open), "roof open");
        T.Eq(20, roof.Count(k => k.Edge), "roof perimeter edges");
        T.Eq(5, roof[0].Height, "height above base");
        T.Eq(5, roof[0].Clearance, "clearance: stand y6 - (terrain top y0 + 1)");
    }

    static void ClosedRoomHasNoCandidates()
    {
        PerchScan s;
        var c = Scan(House(), out s);
        T.False(c.Any(k => k.Stand.X > 2 && k.Stand.X < 7 && k.Stand.Z > 2 && k.Stand.Z < 7 && k.Stand.Y < 6), "inside");
    }

    static void PorchFloorCoveredAndPorchRoofOpenSameColumn()
    {
        PerchScan s;
        var c = Scan(House(), out s);
        var floor = c.Where(k => k.Stand.X == 4 && k.Stand.Z == 0 && k.Stand.Y == 2).ToList();
        T.Eq(1, floor.Count, "porch floor front row");
        T.Eq(Exposure.Covered, floor[0].Exposure, "covered");
        T.True(Has(c, 4, 5, 0), "porch roof top, same XZ, higher level");
        T.False(Has(c, 4, 2, 1), "deep under porch roof is not next to sky");
    }

    static void LowVehicleRoofIncluded()
    {
        PerchScan s;
        var c = Scan(House(), out s);
        var car = c.Where(k => k.Stand.Equals(new Cell(9, 2, 9))).ToList();
        T.Eq(1, car.Count, "car top");
        T.Eq(Vox.Vehicle, car[0].Support, "vehicle support");
    }

    static void TerrainIsNotAPerch()
    {
        PerchScan s;
        var c = Scan(House(), out s);
        T.False(c.Any(k => k.Stand.Y == 1), "ground");
    }

    static void BrokenWindowDoesNotOpenInterior()
    {
        var f = House();
        f.Map[new Cell(4, 3, 2)] = Vox.Air;   // hole in the front wall
        PerchScan s;
        var c = Scan(f, out s);
        T.False(c.Any(k => k.Stand.X > 2 && k.Stand.X < 7 && k.Stand.Z > 2 && k.Stand.Z < 7 && k.Stand.Y < 6), "inside");
    }

    static void MissingChunkIsIncomplete()
    {
        var f = House();
        f.Unloaded.Add(((long)5 << 32) ^ (uint)4);
        PerchScan s;
        Scan(f, out s);
        T.Eq(PerchScan.State.Incomplete, s.Phase, "incomplete");
    }

    static void BudgetSplitsWorkWithSameResult()
    {
        PerchScan a;
        var full = Scan(House(), out a);
        var s = new PerchScan(House(), new Cell(2, 1, 0), new Cell(6, 5, 8), 1);
        int steps = 1;
        while (!s.Step(300)) steps++;
        T.True(steps > 5, "several steps: " + steps);
        T.Eq(full.Count, s.Found.Count, "same candidates");
        T.True(s.Summary().Contains("candidates=" + full.Count), "summary");
    }

    static void TowerLedgesAtSeveralHeights()
    {
        var f = new Fake();
        f.Box(0, 1, 0, 2, 20, 2, Vox.Solid);
        f.Map[new Cell(3, 10, 1)] = Vox.Solid;  // ledge
        var s = new PerchScan(f, new Cell(0, 1, 0), new Cell(3, 20, 3), 1);
        while (!s.Step()) { }
        T.True(s.Found.Any(k => k.Stand.Equals(new Cell(3, 11, 1)) && k.Edge), "ledge");
        T.Eq(9, s.Found.Count(k => k.Stand.Y == 21), "top");
        T.True(s.Summary().Contains("h6-11=1") && s.Summary().Contains("h12+=9"), s.Summary());
    }

    static void RevalidationRejectsRemovedSupportOrBlockedHeadroom()
    {
        var f = House();
        PerchScan s;
        var c = Scan(f, out s).First(k => k.Stand.Equals(new Cell(4, 6, 4)));
        T.True(PerchScan.StillValid(f, c), "valid");
        f.Map[new Cell(4, 5, 4)] = Vox.Air;
        T.False(PerchScan.StillValid(f, c), "support destroyed");
        f.Map[new Cell(4, 5, 4)] = Vox.Solid;
        f.Map[new Cell(4, 7, 4)] = Vox.Solid;
        T.False(PerchScan.StillValid(f, c), "headroom blocked");
        T.True(s.Covers(4, 7, 4) && !s.Covers(40, 7, 4), "invalidation range");
    }

    static void RotationRoundTripAndBounds()
    {
        int sx = 5, sz = 3;
        var o = new Cell(100, 10, -50);
        for (int rot = 0; rot < 4; rot++)
        {
            int wx = rot % 2 == 0 ? sx : sz, wz = rot % 2 == 0 ? sz : sx;
            var seen = new HashSet<Cell>();
            for (int x = 0; x < sx; x++)
                for (int z = 0; z < sz; z++)
                {
                    var l = new Cell(x, 2, z);
                    var w = PoiFrame.ToWorld(l, sx, sz, rot, o);
                    T.True(w.X >= o.X && w.X < o.X + wx && w.Z >= o.Z && w.Z < o.Z + wz, "inside rotated bounds r" + rot);
                    T.Eq(l, PoiFrame.ToLocal(w, sx, sz, rot, o), "round trip r" + rot);
                    T.True(seen.Add(w), "bijection r" + rot);
                }
        }
        T.Eq(new Cell(100, 10, -46), PoiFrame.ToWorld(new Cell(0, 0, 0), sx, sz, 1, o), "r1 corner");
    }

    static void TuningDefaultsValid()
    {
        T.Eq(null, Tuning.Default.Validate(), "defaults");
        T.True(new Tuning { Headroom = 0 }.Validate() != null, "invalid headroom");
    }
}

static class BlockKindTests
{
    static void Vehicles()
    {
        foreach (var n in new[] { "cntSedan01White", "cntSUV3Wide01White", "cntSemiTruck01White", "cntBusSchool", "forkliftWhite" })
            T.True(BlockKinds.IsVehicle(n), n);
        foreach (var n in new[] { "cntLootCrateCarParts", "cntForgeBusted", "glassBusinessBlock", "treeSnowyDeadBush", "cntCardboardBox", "laundryCartFull", "cntTiltTruckFull", "woodFrameBlock" })
            T.False(BlockKinds.IsVehicle(n), n);
    }

    static void KindOrder()
    {
        T.Eq(Vox.Air, BlockKinds.Kind(false, false, false, "plant", "Mplants"), "no collision is air");
        T.Eq(Vox.Terrain, BlockKinds.Kind(false, true, true, "terrDirt", "Mdirt"), "terrain");
        T.Eq(Vox.Glass, BlockKinds.Kind(false, true, false, "glassBusinessBlock", "Mglass"), "glass");
        T.Eq(Vox.Vehicle, BlockKinds.Kind(false, true, false, "cntSedan01White", "Mmetal"), "vehicle");
        T.Eq(Vox.Solid, BlockKinds.Kind(false, true, false, "concreteBlock", "Mconcrete"), "solid");
    }
}
