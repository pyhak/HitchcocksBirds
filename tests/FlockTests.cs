using System.Collections.Generic;
using HitchcocksBirds.Core;

static class FlockTests
{
    sealed class Seq : IRng
    {
        readonly double[] v; int i;
        internal Seq(params double[] v) { this.v = v; }
        public double Next() { return v[i++ % v.Length]; }
    }

    sealed class Sky : IVoxels
    {
        internal int Wall = int.MaxValue;
        public bool Loaded(int x, int z) { return true; }
        public Vox Get(int x, int y, int z) { return y <= 0 || (x >= Wall && y < 80) ? Vox.Solid : Vox.Air; }
    }

    static void SizeRangeInclusive()
    {
        var t = new Tuning();
        int size;
        var lo = new FlockScheduler(new Seq(0, 0), t);
        lo.Poll(0, 0, out size); lo.Poll(1e6, 0, out size);
        T.Eq(10, size, "min");
        var hi = new FlockScheduler(new Seq(0, 0.9999), t);
        hi.Poll(0, 0, out size); hi.Poll(1e6, 0, out size);
        T.Eq(20, size, "max");
    }

    static void IrregularIntervalsAndNoOverlap()
    {
        var t = new Tuning();
        var s = new FlockScheduler(new SeededRng(7), t);
        int size;
        var gaps = new HashSet<int>();
        double now = 0, last = 0;
        int events = 0, polls = 0;
        T.Eq(FlockWait.Waiting, s.Poll(now, 0, out size), "not at start");
        while (events < 6 && polls < 100000)
        {
            now += 1; polls++;
            var w = s.Poll(now, 0, out size);
            if (w != FlockWait.Due) continue;
            s.Started();
            T.Eq(FlockWait.Active, s.Poll(now + 1, 0, out size), "one event at a time");
            gaps.Add((int)(now - last));
            T.True(now - last >= t.FlockIntervalMin - 1, "not too often");
            last = now; events++;
            s.Ended(now);
        }
        T.Eq(6, events, "events");
        T.True(gaps.Count >= 5, "irregular");
    }

    static void CapPostponesWithoutBusyLoop()
    {
        var t = new Tuning();
        var s = new FlockScheduler(new Seq(0, 0.5), t);
        int size;
        s.Poll(0, 0, out size);
        T.Eq(FlockWait.Capped, s.Poll(1e5, 35, out size), "35 + 15 > 40");
        T.True(s.NextAt >= 1e5 + t.FlockRetry, "retry later");
        T.Eq(FlockWait.Waiting, s.Poll(1e5 + 1, 0, out size), "no per-frame retry");
    }

    static void SpawnBehindPlayerInOpenAirAvoidingPoi()
    {
        var t = new Tuning();
        Cell at;
        T.True(FlockSpawn.Pick(new Seq(0.5, 0.5), t, 0, 0, 0, (x, z) => 10, (x, z) => false, new Sky(), out at), "picked");
        T.True(at.Z < -60, "behind (player looks +z)");
        T.Eq(35, at.Y, "ground + 25");
        T.False(FlockSpawn.Pick(new Seq(0.5, 0.5), t, 0, 0, 0, (x, z) => 10, (x, z) => true, new Sky(), out at), "all over POI");
        T.False(FlockSpawn.Pick(new Seq(0.5, 0.5), t, 0, 0, 0, (x, z) => 10, (x, z) => false, new Sky { Wall = -1000 }, out at), "no open air");
    }

    static void WaveGateOrder()
    {
        var t = new Tuning();
        T.Eq(WaveBlock.BloodMoon, WaveGate.Check(true, 0, 0, 10, t), "postpone during Blood Moon");
        T.Eq(WaveBlock.NativeWave, WaveGate.Check(false, 3, 0, 10, t), "no double flock with a native horde");
        T.Eq(WaveBlock.Budget, WaveGate.Check(false, 0, 35, 10, t), "own budget");
        T.Eq(WaveBlock.None, WaveGate.Check(false, 0, 20, 20, t), "inclusive budget");
    }
}
