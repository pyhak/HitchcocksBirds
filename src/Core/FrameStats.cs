using System;
using System.Collections.Generic;

namespace HitchcocksBirds.Core
{
    // R6: frame-time percentiles over a window (ms). Pure, allocation only on Report.
    internal sealed class FrameStats
    {
        readonly List<float> samples = new List<float>(4096);
        internal int Count { get { return samples.Count; } }

        internal void Add(float ms) { samples.Add(ms); }

        internal static float Percentile(List<float> sorted, float p)
        {
            if (sorted.Count == 0) return 0f;
            int i = (int)Math.Ceiling(p / 100f * sorted.Count) - 1;
            return sorted[Math.Max(0, Math.Min(sorted.Count - 1, i))];
        }

        // "n=… mean=… p50=… p95=… p99=… max=…" and resets the window.
        internal string Report()
        {
            var s = new List<float>(samples);
            samples.Clear();
            if (s.Count == 0) return "n=0";
            s.Sort();
            double sum = 0;
            foreach (var x in s) sum += x;
            return string.Format(System.Globalization.CultureInfo.InvariantCulture,
                "n={0} mean={1:0.00} p50={2:0.00} p95={3:0.00} p99={4:0.00} max={5:0.00}",
                s.Count, sum / s.Count, Percentile(s, 50), Percentile(s, 95), Percentile(s, 99), s[s.Count - 1]);
        }
    }
}
