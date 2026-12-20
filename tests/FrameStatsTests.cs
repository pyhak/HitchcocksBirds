using HitchcocksBirds.Core;

static class FrameStatsTests
{
    static void Percentiles()
    {
        var f = new FrameStats();
        for (int i = 1; i <= 100; i++) f.Add(i);
        var r = f.Report();
        T.True(r.Contains("n=100") && r.Contains("p50=50.00") && r.Contains("p95=95.00") && r.Contains("p99=99.00") && r.Contains("max=100.00"), r);
        T.Eq("n=0", f.Report(), "window reset");
    }
}
