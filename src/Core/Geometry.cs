using System;
using System.Collections.Generic;

namespace HitchcocksBirds.Core
{
    internal struct Cell : IEquatable<Cell>
    {
        internal readonly int X, Y, Z;
        internal Cell(int x, int y, int z) { X = x; Y = y; Z = z; }
        public bool Equals(Cell o) { return X == o.X && Y == o.Y && Z == o.Z; }
        public override bool Equals(object o) { return o is Cell && Equals((Cell)o); }
        public override int GetHashCode() { unchecked { return (X * 73856093) ^ (Y * 19349663) ^ (Z * 83492791); } }
        public override string ToString() { return "(" + X + "," + Y + "," + Z + ")"; }
    }

    // What the scanner needs to know about one block. The game adapter maps blocks to these.
    internal enum Vox : byte { Air = 0, Solid = 1, Terrain = 2, Vehicle = 3, Glass = 4 }

    internal interface IVoxels
    {
        // False if the chunk column is not loaded; the scanner never forces a load.
        bool Loaded(int x, int z);
        Vox Get(int x, int y, int z);
    }

    internal enum Exposure : byte { Open = 0, Covered = 1 }

    internal struct Candidate
    {
        internal Cell Stand;        // air cell the bird occupies; support is the cell below
        internal Vox Support;
        internal Exposure Exposure; // Open: sky above; Covered: roof above but next to open sky
        internal bool Edge;         // a horizontal neighbour drops off (roof edge, ledge, railing top)
        internal int Height;        // Stand.Y - POI base Y
        internal int Clearance;     // Stand.Y - (highest terrain cell in the column + 1); 99 if none
    }

    // POI-local <-> world mapping for a prefab of local size (sx, sz) rotated by rot*90° clockwise and
    // placed so that its rotated bounding box starts at origin. Pure bijection, tested both ways.
    internal static class PoiFrame
    {
        internal static Cell ToWorld(Cell local, int sx, int sz, int rot, Cell origin)
        {
            int x = local.X, z = local.Z, wx, wz;
            switch (rot & 3)
            {
                case 1: wx = z; wz = sx - 1 - x; break;
                case 2: wx = sx - 1 - x; wz = sz - 1 - z; break;
                case 3: wx = sz - 1 - z; wz = x; break;
                default: wx = x; wz = z; break;
            }
            return new Cell(origin.X + wx, origin.Y + local.Y, origin.Z + wz);
        }

        internal static Cell ToLocal(Cell world, int sx, int sz, int rot, Cell origin)
        {
            int wx = world.X - origin.X, wz = world.Z - origin.Z, x, z;
            switch (rot & 3)
            {
                case 1: x = sx - 1 - wz; z = wx; break;
                case 2: x = sx - 1 - wx; z = sz - 1 - wz; break;
                case 3: x = wz; z = sz - 1 - wx; break;
                default: x = wx; z = wz; break;
            }
            return new Cell(x, world.Y - origin.Y, z);
        }
    }

    // Bounded, resumable scan of one POI's world-space AABB (+ margin) for exterior perch candidates.
    // 1. copy voxels column by column (aborts as Incomplete if a column is not loaded),
    // 2. flood exterior air from the box boundary (closed rooms stay interior, glass blocks),
    // 3. every non-terrain support whose stand cell is exterior air with headroom and sky (Open) or
    //    next to sky air (Covered: porch roof underside, covered balcony edge) becomes a candidate.
    internal sealed class PerchScan
    {
        internal enum State { Copy, Flood, Classify, Done, Incomplete }

        readonly IVoxels world;
        readonly Tuning tuning;
        readonly int x0, y0, z0, sx, sy, sz, baseY;
        readonly byte[] cells;      // Vox per cell
        readonly bool[] outside;    // exterior air
        readonly int[] top;         // highest blocking y per column (local), -1 if none
        readonly int[] ground;      // highest terrain y per column (local), -1 if none
        readonly Queue<int> queue = new Queue<int>();
        int cursor;
        internal State Phase { get; private set; }
        internal readonly List<Candidate> Found = new List<Candidate>();
        internal int Work { get; private set; }

        // min/size: POI bounding box in world cells. The scan box adds tuning.Margin around it and
        // Headroom + 1 on top. baseY is the POI floor used for Height.
        internal PerchScan(IVoxels world, Cell min, Cell size, int baseY, Tuning tuning = null)
        {
            this.world = world;
            this.tuning = tuning ?? Tuning.Default;
            int m = this.tuning.Margin;
            x0 = min.X - m; z0 = min.Z - m; y0 = Math.Max(0, min.Y - 1);
            sx = size.X + 2 * m; sz = size.Z + 2 * m; sy = Math.Min(255, min.Y + size.Y + this.tuning.Headroom + 1) - y0;
            if (sx <= 0 || sy <= 0 || sz <= 0) throw new ArgumentException("empty box");
            this.baseY = baseY;
            cells = new byte[sx * sy * sz];
            outside = new bool[cells.Length];
            top = new int[sx * sz];
            ground = new int[sx * sz];
            Phase = State.Copy;
        }

        int I(int x, int y, int z) { return (y * sz + z) * sx + x; }
        static bool Blocks(byte v) { return v != (byte)Vox.Air; }

        // Runs at most `budget` cell operations; returns true when finished (Done or Incomplete).
        internal bool Step(int budget = 0)
        {
            if (budget <= 0) budget = tuning.ScanCellsPerStep;
            while (budget > 0 && Phase != State.Done && Phase != State.Incomplete)
            {
                switch (Phase)
                {
                    case State.Copy: budget -= CopyColumn(); break;
                    case State.Flood: budget -= FloodSome(budget); break;
                    case State.Classify: budget -= ClassifySome(budget); break;
                }
            }
            return Phase == State.Done || Phase == State.Incomplete;
        }

        int CopyColumn()
        {
            int x = cursor % sx, z = cursor / sx;
            if (!world.Loaded(x0 + x, z0 + z)) { Phase = State.Incomplete; return 1; }
            int high = -1, terrain = -1;
            for (int y = 0; y < sy; y++)
            {
                var v = (byte)world.Get(x0 + x, y0 + y, z0 + z);
                cells[I(x, y, z)] = v;
                if (Blocks(v)) high = y;
                if (v == (byte)Vox.Terrain) terrain = y;
            }
            top[z * sx + x] = high;
            ground[z * sx + x] = terrain;
            Work += sy;
            if (++cursor == sx * sz) { cursor = 0; SeedFlood(); Phase = State.Flood; }
            return sy;
        }

        void SeedFlood()
        {
            for (int y = 0; y < sy; y++)
                for (int z = 0; z < sz; z++)
                    for (int x = 0; x < sx; x++)
                        if ((x == 0 || z == 0 || x == sx - 1 || z == sz - 1 || y == sy - 1) && !Blocks(cells[I(x, y, z)]))
                            Mark(I(x, y, z));
        }

        void Mark(int i) { if (!outside[i]) { outside[i] = true; queue.Enqueue(i); } }

        int FloodSome(int budget)
        {
            int done = 0;
            while (done < budget && queue.Count > 0)
            {
                int i = queue.Dequeue(), x = i % sx, z = (i / sx) % sz, y = i / (sx * sz);
                done++;
                if (x > 0) Visit(x - 1, y, z);
                if (x < sx - 1) Visit(x + 1, y, z);
                if (z > 0) Visit(x, y, z - 1);
                if (z < sz - 1) Visit(x, y, z + 1);
                if (y > 0) Visit(x, y - 1, z);
                if (y < sy - 1) Visit(x, y + 1, z);
            }
            Work += done;
            if (queue.Count == 0) { Phase = State.Classify; cursor = 0; }
            return Math.Max(done, 1);
        }

        void Visit(int x, int y, int z) { int i = I(x, y, z); if (!Blocks(cells[i])) Mark(i); }

        bool Sky(int x, int y, int z) { return y > top[z * sx + x]; }
        bool OpenAir(int x, int y, int z) { return outside[I(x, y, z)] && Sky(x, y, z); }

        int ClassifySome(int budget)
        {
            int done = 0, total = sx * sy * sz;
            while (done < budget && cursor < total)
            {
                Consider(cursor++);
                done++;
            }
            Work += done;
            if (cursor >= total) Phase = State.Done;
            return Math.Max(done, 1);
        }

        void Consider(int i)
        {
            int x = i % sx, z = (i / sx) % sz, y = i / (sx * sz);
            var support = (Vox)cells[i];
            if (support != Vox.Solid && support != Vox.Vehicle) return;
            int h = tuning.Headroom;
            if (y + h >= sy) return;
            for (int k = 1; k <= h; k++) if (Blocks(cells[I(x, y + k, z)])) return;
            if (!outside[I(x, y + 1, z)]) return;
            Exposure exposure;
            if (Sky(x, y + 1, z)) exposure = Exposure.Open;
            else if (NextToOpenAir(x, y + 1, z)) exposure = Exposure.Covered;
            else return;
            Found.Add(new Candidate
            {
                Stand = new Cell(x0 + x, y0 + y + 1, z0 + z),
                Support = support,
                Exposure = exposure,
                Edge = Drop(x - 1, y, z) || Drop(x + 1, y, z) || Drop(x, y, z - 1) || Drop(x, y, z + 1),
                Height = y0 + y + 1 - baseY,
                Clearance = ground[z * sx + x] < 0 ? 99 : y - ground[z * sx + x],
            });
        }

        bool NextToOpenAir(int x, int y, int z)
        {
            return (x > 0 && OpenAir(x - 1, y, z)) || (x < sx - 1 && OpenAir(x + 1, y, z)) ||
                   (z > 0 && OpenAir(x, y, z - 1)) || (z < sz - 1 && OpenAir(x, y, z + 1));
        }

        // Neighbour support cell at the same level is air (or outside the box): the surface ends here.
        bool Drop(int x, int y, int z)
        {
            if (x < 0 || z < 0 || x >= sx || z >= sz) return true;
            return !Blocks(cells[I(x, y, z)]) && outside[I(x, y + 1, z)];
        }

        // Compact debug summary: counts by height band and type, no per-cell output.
        internal string Summary()
        {
            int[] bands = new int[4];
            int open = 0, covered = 0, edge = 0, vehicle = 0;
            foreach (var c in Found)
            {
                bands[c.Height < 3 ? 0 : c.Height < 6 ? 1 : c.Height < 12 ? 2 : 3]++;
                if (c.Exposure == Exposure.Open) open++; else covered++;
                if (c.Edge) edge++;
                if (c.Support == Vox.Vehicle) vehicle++;
            }
            return "state=" + Phase + " candidates=" + Found.Count + " h0-2=" + bands[0] + " h3-5=" + bands[1] +
                   " h6-11=" + bands[2] + " h12+=" + bands[3] + " open=" + open + " covered=" + covered +
                   " edge=" + edge + " vehicle=" + vehicle + " work=" + Work;
        }

        // Live revalidation of one candidate before use (block damage since the scan).
        internal static bool StillValid(IVoxels world, Candidate c, Tuning tuning = null)
        {
            var t = tuning ?? Tuning.Default;
            var s = c.Stand;
            if (!world.Loaded(s.X, s.Z)) return false;
            var support = world.Get(s.X, s.Y - 1, s.Z);
            if (support != Vox.Solid && support != Vox.Vehicle) return false;
            for (int k = 0; k < t.Headroom; k++) if (world.Get(s.X, s.Y + k, s.Z) != Vox.Air) return false;
            return true;
        }

        // Whether a changed block can affect this scan (for cache invalidation).
        internal bool Covers(int x, int y, int z)
        {
            return x >= x0 && z >= z0 && y >= y0 && x < x0 + sx && z < z0 + sz && y < y0 + sy;
        }
    }
}
