using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;

namespace HitchcocksBirds.Core
{
    // E5.4: production configuration. File `HitchcocksBirds.cfg` in the mod folder (key = value, # comments);
    // trial environment variables override single keys (HB_GENERAL, HB_ARRIVAL, HB_ENTRY, HB_SOURCES).
    // Default: on, with only runtime-verified modules enabled. Invalid entries keep their default and are
    // reported; nothing is silently ignored.
    internal sealed class Settings
    {
        internal bool Enabled = true;
        internal bool General = true;    // POI sleepers -> birds, early population, guidance, wake guard, alarm (gates A, E3/E4 pass 1)
        internal bool Arrival;           // E4.3 partial runtime
        internal bool Entry;             // E4.4 not exercised in game
        internal bool Sources;           // E5.3 not exercised in game
        internal bool Flocks;            // E6 wild flocks, not exercised in game
        internal bool Scouts;            // E6.3 scout bird replaces screamers (needs flocks)
        internal bool BloodMoon;         // E7 Blood Moon waves become birds
        internal readonly Tuning Tuning = new Tuning();
        internal string Source = "default";
        internal readonly List<string> Errors = new List<string>();

        static readonly string[,] Env = { { "HB_GENERAL", "general" }, { "HB_ARRIVAL", "arrival" }, { "HB_ENTRY", "entry" }, { "HB_SOURCES", "sources" }, { "HB_FLOCKS", "flocks" }, { "HB_SCOUTS", "scouts" }, { "HB_BLOODMOON", "bloodmoon" } };

        internal static Settings Load(IEnumerable<string> lines, Func<string, string> env)
        {
            var s = new Settings();
            if (lines != null)
            {
                s.Source = "file";
                int n = 0;
                foreach (var raw in lines)
                {
                    n++;
                    var line = raw;
                    int hash = line.IndexOf('#');
                    if (hash >= 0) line = line.Substring(0, hash);
                    line = line.Trim();
                    if (line.Length == 0) continue;
                    int eq = line.IndexOf('=');
                    if (eq <= 0) { s.Errors.Add("line " + n + ": expected key = value"); continue; }
                    s.Set(line.Substring(0, eq).Trim(), line.Substring(eq + 1).Trim(), "line " + n);
                }
            }
            if (env != null)
                for (int i = 0; i < Env.GetLength(0); i++)
                {
                    var v = env(Env[i, 0]);
                    if (v == null) continue;
                    s.Set(Env[i, 1], v, Env[i, 0]);
                    if (s.Source == "default") s.Source = "env";
                    else if (!s.Source.EndsWith("+env", StringComparison.Ordinal)) s.Source += "+env";
                }
            // Trial only: HB_CONFIG = "key=value;key=value" (any cfg key), applied last.
            var extra = env == null ? null : env("HB_CONFIG");
            if (!string.IsNullOrEmpty(extra))
            {
                foreach (var part in extra.Split(';'))
                {
                    int eq = part.IndexOf('=');
                    if (eq <= 0) { if (part.Trim().Length > 0) s.Errors.Add("HB_CONFIG: expected key=value"); continue; }
                    s.Set(part.Substring(0, eq).Trim(), part.Substring(eq + 1).Trim(), "HB_CONFIG");
                }
                if (!s.Source.EndsWith("+env", StringComparison.Ordinal)) s.Source += "+env";
            }
            var problem = s.Tuning.Validate();
            if (problem != null)
            {
                s.Errors.Add("tuning: " + problem + " – defaults used");
                s.CopyTuning(new Tuning());
            }
            return s;
        }

        void Set(string key, string value, string where)
        {
            switch (key.ToLowerInvariant())
            {
                case "enabled": Flag(ref Enabled, value, key, where); return;
                case "general": Flag(ref General, value, key, where); return;
                case "arrival": Flag(ref Arrival, value, key, where); return;
                case "entry": Flag(ref Entry, value, key, where); return;
                case "sources": Flag(ref Sources, value, key, where); return;
                case "flocks": Flag(ref Flocks, value, key, where); return;
                case "scouts": Flag(ref Scouts, value, key, where); return;
                case "bloodmoon": Flag(ref BloodMoon, value, key, where); return;
            }
            var f = typeof(Tuning).GetField(key, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.IgnoreCase);
            if (f == null || f.IsInitOnly) { Errors.Add(where + ": unknown key " + key); return; }
            try { f.SetValue(Tuning, Convert.ChangeType(value, f.FieldType, CultureInfo.InvariantCulture)); }
            catch (Exception) { Errors.Add(where + ": " + key + " expects " + f.FieldType.Name); }
        }

        void Flag(ref bool target, string value, string key, string where)
        {
            switch (value.ToLowerInvariant())
            {
                case "1": case "true": case "on": case "yes": target = true; return;
                case "0": case "false": case "off": case "no": target = false; return;
            }
            Errors.Add(where + ": " + key + " expects on/off");
        }

        internal void CopyTuning(Tuning from)
        {
            foreach (var f in typeof(Tuning).GetFields(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public))
                if (!f.IsInitOnly) f.SetValue(Tuning, f.GetValue(from));
        }

        internal void ApplyTo(Tuning target)
        {
            foreach (var f in typeof(Tuning).GetFields(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public))
                if (!f.IsInitOnly) f.SetValue(target, f.GetValue(Tuning));
        }

        // R2: every module is on only by its own key (plus enabled + general, the POI base it builds on).
        // No module switches another one on. Patch groups follow from the effective modules.
        bool Base { get { return Enabled && General; } }
        internal bool UseGeneral { get { return Base; } }
        internal bool UseArrival { get { return Base && Arrival; } }
        internal bool UseEntry { get { return Base && Entry; } }
        internal bool UseSources { get { return Base && Sources; } }      // biome/territorial/horde/scout-horde/quest/event/block routes
        internal bool UseBloodMoon { get { return Base && BloodMoon; } }  // Blood Moon route + base attack
        internal bool UseFlocks { get { return Base && Flocks; } }        // timed roaming waves
        internal bool UseScouts { get { return Base && Scouts; } }        // heat scout + its one summoned wave
        internal bool NeedFlight { get { return UseArrival || UseEntry || UseSources || UseBloodMoon; } }   // sources: E6.5 circling/hops
        internal bool NeedRoutes { get { return UseSources || UseBloodMoon; } }
        internal bool NeedWaves { get { return UseFlocks || UseScouts; } }

        // Named after the shipped profile files: all-birds = profiles/all-birds-test.cfg, conservative = shipped cfg.
        internal string Profile
        {
            get
            {
                if (!Enabled) return "off";
                bool all = UseGeneral && UseArrival && UseEntry && UseSources && UseFlocks && UseScouts && UseBloodMoon;
                bool none = !UseArrival && !UseEntry && !UseSources && !UseFlocks && !UseScouts && !UseBloodMoon;
                return all ? "all-birds" : UseGeneral && none ? "conservative" : "custom";
            }
        }

        internal string Summary()
        {
            if (!Enabled) return "source=" + Source + " enabled=off (no patches)";
            var on = new List<string>();
            var off = new List<string>();
            (UseGeneral ? on : off).Add("general");
            (UseArrival ? on : off).Add("arrival");
            (UseEntry ? on : off).Add("entry");
            (UseSources ? on : off).Add("sources");
            (UseFlocks ? on : off).Add("flocks");
            (UseScouts ? on : off).Add("scouts");
            (UseBloodMoon ? on : off).Add("bloodmoon");
            return "source=" + Source + " enabled=on profile=" + Profile + " modules=" + string.Join(",", on.ToArray()) +
                   " off=" + string.Join(",", off.ToArray()) +
                   " unsupported=multiplayer-clients(E8) errors=" + Errors.Count;
        }
    }
}
