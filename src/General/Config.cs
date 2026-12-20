using System;
using System.IO;
using HitchcocksBirds.Core;

namespace HitchcocksBirds.General
{
    // E5.4: loads HitchcocksBirds.cfg from the mod folder once at InitMod, applies tuning, logs one summary.
    internal static class Config
    {
        const string Tag = "[HB] ";
        internal const string FileName = "HitchcocksBirds.cfg";
        internal static Settings Current = Settings.Load(null, null);

        internal static void Load(string modPath)
        {
            string[] lines = null;
            try
            {
                var path = string.IsNullOrEmpty(modPath) ? null : Path.Combine(modPath, FileName);
                if (path != null && File.Exists(path)) lines = File.ReadAllLines(path);
            }
            catch (Exception e) { Log.Warning(Tag + "config read failed " + e.Message); }
            Current = Settings.Load(lines, Environment.GetEnvironmentVariable);
            Current.ApplyTo(Tuning.Default);
            foreach (var error in Current.Errors) Log.Warning(Tag + "config " + error);
            Log.Out(Tag + "config " + Current.Summary());
        }
    }
}
