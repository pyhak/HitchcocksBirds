namespace HitchcocksBirds.Core
{
    // Central provisional tuning values (ROADMAP: defaults are tunable, not design changes).
    // E1 values are kept as the baseline; new values are documented where introduced.
    internal sealed class Tuning
    {
        // E1 baseline
        internal float HoldRadius = 80f;        // keep birds while a player is within this XZ distance of the POI
        internal float TouchWakeGuard = 10f;    // group Touch wakes a bird only if a player is this close
        internal int MaxArrivals = 2;           // birds per POI that arrive by flight
        internal float ArrivalSpeed = 7f;       // m/s

        // E2.3 geometry
        internal int Margin = 3;                // blocks around POI bounds where perches are allowed
        internal int Headroom = 2;              // free cells above a support
        internal int ScanCellsPerStep = 20000;  // bounded geometry work per tick

        internal static readonly Tuning Default = new Tuning();

        internal string Validate()
        {
            if (HoldRadius < 0 || TouchWakeGuard < 0) return "radius < 0";
            if (MaxArrivals < 0) return "MaxArrivals < 0";
            if (ArrivalSpeed <= 0) return "ArrivalSpeed <= 0";
            if (Margin < 0 || Margin > 16) return "Margin outside 0..16";
            if (Headroom < 1 || Headroom > 4) return "Headroom outside 1..4";
            if (ScanCellsPerStep < 256) return "ScanCellsPerStep < 256";
            return null;
        }
    }
}
