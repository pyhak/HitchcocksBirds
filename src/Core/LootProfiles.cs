using System;
using System.Collections.Generic;
using System.Globalization;

namespace HitchcocksBirds.Core
{
    // E5.5: a converted bird keeps the loot-bag profile of the enemy it replaced. The class is swapped
    // before the entity exists, so the conversion leaves an expectation (bird class, original class);
    // the next new bird of that class takes the oldest live one.
    internal sealed class LootExpect
    {
        internal const double Ttl = 60;
        struct Entry { internal double At; internal int Bird; internal string Original; }
        readonly List<Entry> queue = new List<Entry>();

        internal int Count { get { return queue.Count; } }

        internal void Add(int birdClass, string original, double now)
        {
            if (string.IsNullOrEmpty(original)) return;
            queue.Add(new Entry { At = now, Bird = birdClass, Original = original });
        }

        internal string Take(int birdClass, double now)
        {
            queue.RemoveAll(e => now - e.At > Ttl);
            for (int i = 0; i < queue.Count; i++)
            {
                if (queue[i].Bird != birdClass) continue;
                var original = queue[i].Original;
                queue.RemoveAt(i);
                return original;
            }
            return null;
        }

        internal void Clear() { queue.Clear(); }
    }

    // Per-save file in the host's save folder: one "entityId originalClass" line per living converted bird.
    internal static class LootFile
    {
        internal const string FileName = "HitchcocksBirds-loot.txt";
        const string Header = "# HitchcocksBirds loot profiles v1: entityId originalEntityClass";

        internal static Dictionary<int, string> Parse(IEnumerable<string> lines)
        {
            var result = new Dictionary<int, string>();
            foreach (var raw in lines)
            {
                var line = raw == null ? "" : raw.Trim();
                if (line.Length == 0 || line[0] == '#') continue;
                var parts = line.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
                int id;
                if (parts.Length != 2 || !int.TryParse(parts[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out id)) continue;
                result[id] = parts[1];
            }
            return result;
        }

        internal static List<string> Write(IDictionary<int, string> profiles)
        {
            var ids = new List<int>(profiles.Keys);
            ids.Sort();
            var lines = new List<string> { Header };
            foreach (var id in ids) lines.Add(id.ToString(CultureInfo.InvariantCulture) + " " + profiles[id]);
            return lines;
        }
    }

    // alpha.3 (owner request): bird bags hold the vanilla bag loot plus at most one antibiotic.
    // Vanilla DropBagServer sets bag.OverrideLootList to the dying entity's own list ("" for zombies and
    // vultures), so a vanilla bag opens with its class LootList (zPack*). A bird bag gets the matching
    // hbBird* container from xml/loot.xml instead. Yellow = the zpackPrefab bags, blue = Strong,
    // red = Boss; Plague (gold) and anything else stays vanilla.
    internal static class BirdBags
    {
        internal static string ListFor(string bagClass)
        {
            switch (bagClass)
            {
                case "EntityLootContainerRegular": return "hbBirdZPackReg";
                case "EntityLootContainerNurse": return "hbBirdZPackNurse";
                case "EntityLootContainerLab": return "hbBirdZPackLab";
                case "EntityLootContainerUtility": return "hbBirdZPackUtility";
                case "EntityLootContainerSoldier": return "hbBirdZPackSoldier";
                case "EntityLootContainerThug": return "hbBirdZPackThug";
                case "EntityLootContainerStrong": return "hbBirdZPackStrong";
                case "EntityLootContainerBoss": return "hbBirdZPackBoss";
                default: return null;
            }
        }
    }
}
