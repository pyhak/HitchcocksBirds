using System.Collections.Generic;
using HitchcocksBirds.Core;

static class SettingsTests
{
    static string None(string k) { return null; }

    static void DefaultsOnlyVerifiedModules()
    {
        var s = Settings.Load(null, None);
        T.True(s.Enabled && s.General, "on");
        T.False(s.Arrival || s.Entry || s.Sources, "unverified off");
        T.Eq("default", s.Source, "source");
        T.Eq(0, s.Errors.Count, "no errors");
    }

    static void FileValuesAndComments()
    {
        var s = Settings.Load(new[] { "# comment", "arrival = on", "HoldRadius = 60 # shorter", "", "entry=1" }, None);
        T.True(s.Arrival && s.Entry, "flags");
        T.True(s.Tuning.HoldRadius == 60f, "tuning");
        T.Eq("file", s.Source, "source");
    }

    static void InvalidEntriesReportedAndDefaulted()
    {
        var s = Settings.Load(new[] { "bogus = 1", "arrival = maybe", "MaxArrivals = many", "novalue" }, None);
        T.Eq(4, s.Errors.Count, "four errors");
        T.False(s.Arrival, "default kept");
        T.Eq(2, s.Tuning.MaxArrivals, "default tuning kept");
    }

    static void InvalidTuningFallsBackAsAWhole()
    {
        var s = Settings.Load(new[] { "Headroom = 9", "HoldRadius = 50" }, None);
        T.Eq(1, s.Errors.Count, "validate error");
        T.True(s.Tuning.HoldRadius == 80f && s.Tuning.Headroom == 2, "all defaults");
    }

    static void EnvironmentOverridesFile()
    {
        var env = new Dictionary<string, string> { { "HB_GENERAL", "0" }, { "HB_SOURCES", "1" } };
        var s = Settings.Load(new[] { "general = on" }, k => env.ContainsKey(k) ? env[k] : null);
        T.False(s.General, "trial off");
        T.True(s.Sources, "trial on");
        T.Eq("file+env", s.Source, "source");
    }

    static void DisabledSummaryMeansNoPatches()
    {
        var s = Settings.Load(new[] { "enabled = off" }, None);
        T.True(s.Summary().Contains("no patches"), "summary");
    }

    static void ShippedFileParsesClean()
    {
        var s = Settings.Load(System.IO.File.ReadAllLines("HitchcocksBirds.cfg"), None);
        T.Eq(0, s.Errors.Count, "shipped cfg");
        T.True(s.Enabled && s.General && !s.Arrival && !s.Entry && !s.Sources && !s.Flocks && !s.Scouts && !s.BloodMoon, "shipped defaults = verified only");
    }

    // R2: all 2^8 combinations of the module keys: every module is effective only through its own key
    // (with enabled + general); nothing switches another module on; patch groups only when needed.
    static void ConfigurationMatrixIndependent()
    {
        string[] keys = { "enabled", "general", "arrival", "entry", "sources", "flocks", "scouts", "bloodmoon" };
        for (int mask = 0; mask < 256; mask++)
        {
            var lines = new List<string>();
            for (int k = 0; k < keys.Length; k++) lines.Add(keys[k] + " = " + (((mask >> k) & 1) == 1 ? "on" : "off"));
            var s = Settings.Load(lines, None);
            bool b = (mask & 3) == 3;
            System.Func<int, bool> on = k => b && ((mask >> k) & 1) == 1;
            string m = " mask=" + mask;
            T.Eq(b, s.UseGeneral, "general" + m);
            T.Eq(on(2), s.UseArrival, "arrival" + m);
            T.Eq(on(3), s.UseEntry, "entry" + m);
            T.Eq(on(4), s.UseSources, "sources" + m);
            T.Eq(on(5), s.UseFlocks, "flocks" + m);
            T.Eq(on(6), s.UseScouts, "scouts" + m);
            T.Eq(on(7), s.UseBloodMoon, "bloodmoon" + m);
            T.Eq(on(2) || on(3) || on(4) || on(7), s.NeedFlight, "flight patches" + m);
            T.Eq(on(4) || on(7), s.NeedRoutes, "route patches" + m);
            T.Eq(on(5) || on(6), s.NeedWaves, "wave patches" + m);
        }
    }

    static void ProfileNames()
    {
        T.Eq("conservative", Settings.Load(null, None).Profile, "defaults");
        var all = new[] { "arrival=on", "entry=on", "sources=on", "flocks=on", "scouts=on", "bloodmoon=on" };
        T.Eq("all-birds", Settings.Load(all, None).Profile, "all");
        T.True(Settings.Load(all, None).Summary().Contains("profile=all-birds"), "in summary");
        T.Eq("custom", Settings.Load(new[] { "sources=on" }, None).Profile, "custom");
        T.Eq("off", Settings.Load(new[] { "enabled=off" }, None).Profile, "off");
    }

    static void SourcesDoesNotEnableBloodMoon()
    {
        var s = Settings.Load(new[] { "sources = on", "bloodmoon = off" }, None);
        T.True(s.UseSources && !s.UseBloodMoon, "independent");
        T.True(s.Summary().Contains("off=") && s.Summary().Contains("bloodmoon"), "summary lists bloodmoon off");
    }

    static void TrialConfigOverride()
    {
        var env = new Dictionary<string, string> { { "HB_CONFIG", "FlockIntervalMin=60; FlockIntervalMax=90;enabled=off" } };
        var s = Settings.Load(new[] { "general = on" }, k => env.ContainsKey(k) ? env[k] : null);
        T.True(s.Tuning.FlockIntervalMin == 60 && s.Tuning.FlockIntervalMax == 90, "tuning");
        T.False(s.Enabled, "off");
        T.Eq(0, s.Errors.Count, "clean");
    }
}
