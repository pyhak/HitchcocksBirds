using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace HitchcocksBirds.Core
{
    // E2.6: versioned multi-POI perch records for one save. Text, one record per line, tab separated:
    //   HB-PERCHES 1
    //   poi  world instance prefab x y z rot
    //   gen  volume generation
    //   slot volume index generation x y z birdName
    //   end  <number of poi+gen+slot lines>
    // A file without a matching end line (truncated write) or with a malformed line is rejected as a
    // whole and the backup is tried. Entity ids are never stored (runtime only).
    internal static class PerchStore
    {
        internal const string FileName = "HitchcocksBirds-perches.txt";
        const string Header = "HB-PERCHES 1";
        static readonly CultureInfo C = CultureInfo.InvariantCulture;

        internal static string Write(IEnumerable<PoiContext<SlotState>> contexts)
        {
            var sb = new StringBuilder();
            sb.Append(Header).Append('\n');
            int n = 0;
            foreach (var c in contexts)
            {
                var k = c.Key;
                var gens = new SortedDictionary<int, int>();
                foreach (var s in c.Slots.Keys) gens[s.Volume] = c.Generation(s.Volume);
                foreach (var v in c.Volumes) gens[v] = c.Generation(v);
                if (c.Slots.Count == 0 && gens.Count == 0) continue;
                Line(sb, "poi", Clean(k.World), I(k.Instance), Clean(k.Prefab), I(k.X), I(k.Y), I(k.Z), I(k.Rotation)); n++;
                foreach (var g in gens) { Line(sb, "gen", I(g.Key), I(g.Value)); n++; }
                var slots = new List<KeyValuePair<SlotKey, SlotState>>(c.Slots);
                slots.Sort((a, b) => a.Key.Volume != b.Key.Volume ? a.Key.Volume.CompareTo(b.Key.Volume) : a.Key.Index.CompareTo(b.Key.Index));
                foreach (var pair in slots)
                {
                    var s = pair.Key; var p = pair.Value.Perch;
                    Line(sb, "slot", I(s.Volume), I(s.Index), I(s.Generation), I(p.X), I(p.Y), I(p.Z), Clean(pair.Value.Bird ?? "-"));
                    n++;
                }
            }
            Line(sb, "end", I(n));
            return sb.ToString();
        }

        // Fills the registry with the records of `world`; other worlds' records are ignored.
        internal static bool Read(string text, PoiRegistry<SlotState> registry, string world, double now,
            out int slots, out string error)
        {
            slots = 0;
            error = null;
            var lines = (text ?? "").Split('\n');
            var head = lines[0].TrimEnd('\r');
            if (head != Header)
            {
                error = head.StartsWith("HB-PERCHES ", StringComparison.Ordinal) ? "version " + head.Substring(11) : "header";
                return false;
            }
            if (lines.Length < 2) { error = "header"; return false; }
            var parsed = new List<string[]>();
            int count = -1;
            for (int i = 1; i < lines.Length; i++)
            {
                var line = lines[i].TrimEnd('\r');
                if (line.Length == 0) continue;
                if (count >= 0) { error = "data after end"; return false; }
                var f = line.Split('\t');
                if (f[0] == "end") { if (f.Length != 2 || !int.TryParse(f[1], NumberStyles.Integer, C, out count)) { error = "end"; return false; } continue; }
                parsed.Add(f);
            }
            if (count < 0) { error = "truncated"; return false; }
            if (count != parsed.Count) { error = "count"; return false; }
            // Validate everything before touching the registry.
            var batch = new List<KeyValuePair<PoiKey, string[]>>();
            PoiKey? poi = null;
            foreach (var f in parsed)
            {
                int[] n;
                switch (f[0])
                {
                    case "poi":
                        if (f.Length != 8 || !Ints(f, 2, 1, out n) || !Ints(f, 4, 4, out n)) { error = "poi"; return false; }
                        poi = new PoiKey(f[1], int.Parse(f[2], C), f[3], int.Parse(f[4], C), int.Parse(f[5], C), int.Parse(f[6], C), int.Parse(f[7], C));
                        break;
                    case "gen":
                        if (poi == null || f.Length != 3 || !Ints(f, 1, 2, out n) || n[0] < 0 || n[1] < 0) { error = "gen"; return false; }
                        batch.Add(new KeyValuePair<PoiKey, string[]>(poi.Value, f));
                        break;
                    case "slot":
                        if (poi == null || f.Length != 8 || !Ints(f, 1, 6, out n) || n[0] < 0 || n[1] < 0 || n[2] < 0 || n[4] < 0 || n[4] > 255)
                        { error = "slot"; return false; }
                        batch.Add(new KeyValuePair<PoiKey, string[]>(poi.Value, f));
                        break;
                    default: error = "record " + f[0]; return false;
                }
            }
            foreach (var pair in batch)
            {
                if (pair.Key.World != world) continue;
                var c = registry.Get(pair.Key, now);
                var f = pair.Value;
                int[] n;
                if (f[0] == "gen") { Ints(f, 1, 2, out n); c.SetGeneration(n[0], n[1]); continue; }
                Ints(f, 1, 6, out n);
                c.SetGeneration(n[0], n[2]);
                if (n[2] != c.Generation(n[0])) continue; // older generation than a later reset: stale
                c.Slots[new SlotKey(pair.Key, n[0], n[1], n[2])] =
                    new SlotState { Perch = new Cell(n[3], n[4], n[5]), Bird = f[7] == "-" ? null : f[7] };
                slots++;
            }
            return true;
        }

        // Atomic replace: write temp, then swap; the previous file becomes .bak.
        internal static void Save(string path, string text)
        {
            string tmp = path + ".tmp", bak = path + ".bak";
            using (var fs = new FileStream(tmp, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                var bytes = Encoding.UTF8.GetBytes(text);
                fs.Write(bytes, 0, bytes.Length);
                fs.Flush(true);
            }
            if (File.Exists(path))
            {
                // E8.4: an unreadable main file must not replace a good backup: keep it aside for diagnosis.
                string error;
                int n;
                bool valid = Read(File.ReadAllText(path, Encoding.UTF8), new PoiRegistry<SlotState>(), null, 0, out n, out error);
                string aside = valid ? bak : path + ".corrupt";
                if (File.Exists(aside)) File.Delete(aside);
                File.Move(path, aside);
            }
            File.Move(tmp, path);
        }

        // Main file, else backup, else null (no records yet). `source` tells which was used.
        internal static bool Load(string path, PoiRegistry<SlotState> registry, string world, double now,
            out int slots, out string source)
        {
            slots = 0;
            source = "none";
            // E8.4: main, then a complete temp file (crash between the two renames: newest state), then backup.
            var rejected = new List<string>();
            var names = new[] { "main", "temp", "backup" };
            var files = new[] { path, path + ".tmp", path + ".bak" };
            for (int k = 0; k < files.Length; k++)
            {
                if (!File.Exists(files[k])) continue;
                string error;
                var probe = new PoiRegistry<SlotState>();
                if (!Read(File.ReadAllText(files[k], Encoding.UTF8), probe, world, now, out slots, out error))
                {
                    rejected.Add(names[k] + "-rejected:" + error);
                    continue;
                }
                Read(File.ReadAllText(files[k], Encoding.UTF8), registry, world, now, out slots, out error);
                rejected.Insert(0, names[k]);
                source = string.Join(",", rejected.ToArray());
                return true;
            }
            slots = 0;
            if (rejected.Count > 0) source = string.Join(",", rejected.ToArray());
            return false;
        }

        static string I(int v) { return v.ToString(C); }
        static string Clean(string s) { return (s ?? "").Replace('\t', ' ').Replace('\n', ' ').Replace('\r', ' '); }

        static void Line(StringBuilder sb, params string[] f) { sb.Append(string.Join("\t", f)).Append('\n'); }

        static bool Ints(string[] f, int start, int count, out int[] n)
        {
            n = new int[count];
            for (int i = 0; i < count; i++)
                if (start + i >= f.Length || !int.TryParse(f[start + i], NumberStyles.Integer, C, out n[i])) return false;
            return true;
        }
    }
}
