using System;

namespace HitchcocksBirds.Core
{
    // R1: when no perch can be allocated (no candidates, all taken, scan not ready in time), the bird must
    // still never appear inside the POI. AirSpot picks the top surface of a loaded column over or next to
    // the volume: the cell above the highest non-air block (World.GetHeight), so everything above is sky by
    // definition. It must be flyable (body + headroom). Roof/structure tops beat bare ground; nearest to
    // the volume centre wins. No loaded column -> false: the caller keeps deferring (vanilla slot kept).
    internal static class AirSpot
    {
        internal const int Margin = 4;
        internal const float GroundPenalty = 50f;

        internal const int WorldTop = 253;

        // One column: the cell above its highest block, if the column is loaded, the height is sane, the support
        // is a real block and the bird fits (flyable). Any doubt -> false (the caller defers instead).
        internal static bool ColumnTop(IVoxels w, Func<int, int, int> height, int x, int z, out Cell stand)
        {
            stand = default(Cell);
            if (!w.Loaded(x, z)) return false;
            int h = height(x, z);
            if (h <= 0 || h >= WorldTop) return false;
            if (w.Get(x, h, z) == Vox.Air) return false;
            var c = new Cell(x, h + 1, z);
            if (!FlightPath.Flyable(w, c)) return false;
            stand = c;
            return true;
        }

        internal static bool Find(IVoxels w, Func<int, int, int> height, Cell min, Cell max, out Cell stand)
        {
            stand = default(Cell);
            int cx = (min.X + max.X) / 2, cz = (min.Z + max.Z) / 2;
            float best = float.MaxValue;
            for (int x = min.X - Margin; x <= max.X + Margin; x++)
                for (int z = min.Z - Margin; z <= max.Z + Margin; z++)
                {
                    Cell c;
                    if (!ColumnTop(w, height, x, z, out c)) continue;
                    var support = w.Get(x, c.Y - 1, z);
                    float d = (x - cx) * (x - cx) + (z - cz) * (z - cz) + (support == Vox.Terrain ? GroundPenalty : 0f);
                    if (d < best) { best = d; stand = c; }
                }
            return best < float.MaxValue;
        }
    }
}
