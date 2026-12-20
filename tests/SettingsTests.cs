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
}
