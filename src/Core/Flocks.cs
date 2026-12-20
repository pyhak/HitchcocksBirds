using System;

namespace HitchcocksBirds.Core
{
    internal interface IRng { double Next(); }   // [0,1)

    internal sealed class SeededRng : IRng
    {
        readonly Random r;
        internal SeededRng(int seed) { r = new Random(seed); }
        public double Next() { return r.NextDouble(); }
    }

    internal enum FlockWait { Due, Waiting, Active, Capped }

    // E6.1: one controlled loop for wild flocks. Irregular interval in [min, max]; one event at a time;
    // the global cap counts every live wild-flock bird; blocked events retry after FlockRetry, never per frame.
    internal sealed class FlockScheduler
    {
        readonly IRng rng;
        readonly Tuning t;
        double next = -1;
        internal bool EventActive;

        internal FlockScheduler(IRng rng, Tuning t) { this.rng = rng; this.t = t; }

        internal double NextAt { get { return next; } }

        double Interval() { return t.FlockIntervalMin + rng.Next() * (t.FlockIntervalMax - t.FlockIntervalMin); }

        // Returns Due with size when an event should start now; the caller reports Started/Ended.
        internal FlockWait Poll(double now, int liveBirds, out int size)
        {
            size = 0;
            if (next < 0) next = now + Interval();
            if (EventActive) return FlockWait.Active;
            if (now < next) return FlockWait.Waiting;
            int n = t.FlockMin + (int)Math.Floor(rng.Next() * (t.FlockMax - t.FlockMin + 1));
            if (n > t.FlockMax) n = t.FlockMax;
            if (liveBirds + n > t.FlockEntityCap) { next = now + t.FlockRetry; return FlockWait.Capped; }
            size = n;
            return FlockWait.Due;
        }

        // E6.3 summon by a scout: same size range, cap and one-event rule, ignores the timer.
        internal FlockWait Force(int liveBirds, out int size)
        {
            size = 0;
            if (EventActive) return FlockWait.Active;
            int n = t.FlockMin + (int)Math.Floor(rng.Next() * (t.FlockMax - t.FlockMin + 1));
            if (n > t.FlockMax) n = t.FlockMax;
            if (liveBirds + n > t.FlockEntityCap) return FlockWait.Capped;
            size = n;
            return FlockWait.Due;
        }

        internal void Started() { EventActive = true; }

        // Event over (birds gone/left), or the spawn failed: schedule the next irregular interval.
        internal void Ended(double now) { EventActive = false; next = now + Interval(); }

        internal void Failed(double now) { EventActive = false; next = now + t.FlockRetry; }
    }

    // E6.1 spawn point: behind the player (outside a 200° forward cone), at FlockSpawnMin..Max, in open air
    // FlockAltitude above ground, not over an active POI. Deterministic for a given RNG; bounded tries.
    internal static class FlockSpawn
    {
        internal const int Tries = 16;

        internal static bool Pick(IRng rng, Tuning t, float px, float pz, float yawDeg, Func<int, int, int> ground,
            Func<int, int, bool> overPoi, IVoxels air, out Cell at)
        {
            at = default(Cell);
            for (int i = 0; i < Tries; i++)
            {
                double back = (yawDeg + 180.0) * Math.PI / 180.0;
                double a = back + (rng.Next() - 0.5) * (160.0 * Math.PI / 180.0);   // ±80° around "behind"
                double d = t.FlockSpawnMin + rng.Next() * (t.FlockSpawnMax - t.FlockSpawnMin);
                int x = (int)Math.Floor(px + Math.Sin(a) * d), z = (int)Math.Floor(pz + Math.Cos(a) * d);
                if (!air.Loaded(x, z) || overPoi(x, z)) continue;
                var c = new Cell(x, ground(x, z) + (int)t.FlockAltitude, z);
                bool open = true;
                for (int dx = -2; dx <= 2 && open; dx++)
                    for (int dz = -2; dz <= 2 && open; dz++)
                        open = FlightPath.Flyable(air, new Cell(x + dx, c.Y, z + dz));
                if (!open) continue;
                at = c;
                return true;
            }
            return false;
        }
    }

    internal enum ScoutState { Warning, Called, Killed, Expired }

    // E6.3: a scout bird replaces the vanilla screamer. It circles the heat target and warns for WarnTime;
    // alive at the end -> it calls one flock (if the global cooldown and scheduler allow), killed first ->
    // no call. Never spawns recursively: one scout per vanilla SpawnScouts, summons go through the scheduler.
    internal sealed class ScoutCall
    {
        internal const double WarnTime = 20, Cooldown = 600, Lifetime = 90;
        double cooldownUntil = -1;

        internal bool Allowed(double now) { return now >= cooldownUntil; }

        internal ScoutState Step(double now, double started, bool alive, bool called)
        {
            if (!alive) return called ? ScoutState.Expired : ScoutState.Killed;
            if (called) return now - started >= Lifetime ? ScoutState.Expired : ScoutState.Called;
            return now - started >= WarnTime ? ScoutState.Called : ScoutState.Warning;
        }

        internal void Summoned(double now) { cooldownUntil = now + Cooldown; }
    }

    internal enum WaveBlock { None, BloodMoon, NativeWave, Budget }

    // R4: a new custom wave (timed or scout-summoned) may start only outside Blood Moon, while no native
    // wandering/scout horde (converted birds) is alive, and within the mod's own budget (FlockEntityCap,
    // counted over custom wave birds). Live fighting birds are never removed by this gate.
    internal static class WaveGate
    {
        internal static WaveBlock Check(bool bloodMoon, int nativeWaveBirds, int customBirds, int size, Tuning t)
        {
            if (bloodMoon) return WaveBlock.BloodMoon;
            if (nativeWaveBirds > 0) return WaveBlock.NativeWave;
            if (customBirds + size > t.FlockEntityCap) return WaveBlock.Budget;
            return WaveBlock.None;
        }
    }
}
