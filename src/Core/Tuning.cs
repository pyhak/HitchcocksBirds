namespace HitchcocksBirds.Core
{
    // Central provisional tuning values (ROADMAP: defaults are tunable, not design changes).
    // E1 values are kept as the baseline; new values are documented where introduced.
    internal sealed class Tuning
    {
        // E1 baseline
        internal float HoldRadius = 80f;        // keep birds while a player is within this XZ distance of the POI
        internal float EarlyRadius = 80f;       // populate a volume early when a player is within this XZ distance of it (capped at HoldRadius)
        internal float TouchWakeGuard = 10f;    // group Touch wakes a bird only if a player is this close
        internal float NoticeRange = 18f;       // E4.1b: a sleeping bird runs vanilla sight/noise wake checks while a player is this close
        internal int MaxArrivals = 2;           // birds per POI that arrive by flight
        internal float ArrivalSpeed = 7f;       // m/s

        // One giant replacement per Blood Moon party. Zero disables that variant.
        internal int TitanStage = 80;
        internal int BehemothStage = 250;

        // E2.3 geometry
        internal int Margin = 3;                // blocks around POI bounds where perches are allowed
        internal int Headroom = 2;              // free cells above a support
        internal int ScanCellsPerStep = 20000;  // bounded geometry work per tick

        // E4.2 local alarm
        internal float AlarmRadius = 12f;        // neighbours a waking bird / broken glass can alert
        internal float NoiseAlarmRadius = 20f;   // neighbours alerted by player gunfire/explosions
        internal int AlarmMaxNeighbors = 3;      // per event
        internal float AlarmCooldown = 10f;      // seconds per POI

        // E4.4 glass entry
        internal float EntryDelay = 3f;          // seconds the target must stay out of sight
        internal int GlassDamage = 30;           // block damage per hit (1 hit/s), normal damage pipeline
        internal bool RoofEntry = true;
        internal float EntryTimeout = 30f;       // give up hammering after this

        // E6.1 wild flocks
        internal int FlockMin = 10, FlockMax = 20;              // birds per event (inclusive)
        internal float FlockIntervalMin = 900f, FlockIntervalMax = 2700f; // seconds between events
        internal float FlockRetry = 60f;                        // postpone when blocked
        internal int FlockEntityCap = 40;                       // all wild-flock birds alive at once
        internal float FlockSpawnMin = 70f, FlockSpawnMax = 110f; // distance from the player
        internal float FlockAltitude = 25f;                     // above ground at spawn

        internal static readonly Tuning Default = new Tuning();

        internal string Validate()
        {
            if (HoldRadius < 0 || TouchWakeGuard < 0 || NoticeRange < 0) return "radius < 0";
            if (EarlyRadius < 12) return "EarlyRadius < 12";
            if (TitanStage < 0 || BehemothStage < 0) return "negative giant stage";
            if (MaxArrivals < 0) return "MaxArrivals < 0";
            if (ArrivalSpeed <= 0) return "ArrivalSpeed <= 0";
            if (Margin < 0 || Margin > 16) return "Margin outside 0..16";
            if (Headroom < 1 || Headroom > 4) return "Headroom outside 1..4";
            if (ScanCellsPerStep < 256) return "ScanCellsPerStep < 256";
            if (FlockMin < 1 || FlockMax < FlockMin || FlockEntityCap < FlockMin) return "flock size/cap";
            if (FlockIntervalMin < 60 || FlockIntervalMax < FlockIntervalMin || FlockRetry < 5) return "flock interval";
            if (FlockSpawnMin < 30 || FlockSpawnMax < FlockSpawnMin) return "flock distance";
            if (EntryDelay < 0 || GlassDamage < 1 || EntryTimeout <= 0) return "entry values";
            if (AlarmRadius < 0 || NoiseAlarmRadius < 0 || AlarmMaxNeighbors < 0 || AlarmCooldown < 0) return "alarm values < 0";
            return null;
        }
    }
}
