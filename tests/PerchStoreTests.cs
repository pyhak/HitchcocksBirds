using System;
using System.IO;
using HitchcocksBirds.Core;

static class PerchStoreTests
{
    const string W = "Pregen06k01/save1";
    static PoiKey Key(int id, string world = W) { return new PoiKey(world, id, "house_burnt_01", id * 100, 37, -892, id % 4); }

    static PoiRegistry<SlotState> Sample()
    {
        var r = new PoiRegistry<SlotState>();
        var a = r.Get(Key(1), 0);
        r.Reset(Key(1), 2, 0); r.Reset(Key(1), 2, 0);
        a.Slots[a.Slot(0, 0)] = new SlotState { Perch = new Cell(1, 50, -3), Bird = "animalZombieVulture" };
        a.Slots[a.Slot(2, 1)] = new SlotState { Perch = new Cell(2, 44, -4), Bird = "animalZombieVulture" };
        var b = r.Get(Key(2), 0);
        b.Slots[b.Slot(0, 0)] = new SlotState { Perch = new Cell(201, 41, -890) };
        var other = r.Get(Key(3, "Other/save"), 0);
        other.Slots[other.Slot(0, 0)] = new SlotState { Perch = new Cell(0, 0, 0) };
        return r;
    }

    static string Dir()
    {
        var d = Path.Combine(Path.GetTempPath(), "hb-store-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(d);
        return d;
    }

    static void RoundTripTwoPoisWithGenerations()
    {
        var text = PerchStore.Write(Sample().All);
        var r = new PoiRegistry<SlotState>();
        int slots; string error;
        T.True(PerchStore.Read(text, r, W, 1, out slots, out error), "read " + error);
        T.Eq(3, slots, "slots of this world");
        T.Eq(2, r.Count, "other world ignored");
        var a = r.Find(Key(1));
        T.Eq(2, a.Generation(2), "generation restored");
        T.Eq(new Cell(2, 44, -4), a.Slots[a.Slot(2, 1)].Perch, "slot key matches restored generation");
        T.Eq("animalZombieVulture", a.Slots[a.Slot(0, 0)].Bird, "bird class kept");
        T.Eq(null, r.Find(Key(2)).Slots[r.Find(Key(2)).Slot(0, 0)].Bird, "no class");
        T.Eq(3, r.Reset(Key(1), 2, 2), "reset after load continues the generation");
        T.Eq(text, PerchStore.Write(Sample().All), "deterministic output");
    }

    static void TruncatedOrCorruptRejectedWithoutPartialState()
    {
        var text = PerchStore.Write(Sample().All);
        int slots; string error;
        var r = new PoiRegistry<SlotState>();
        T.False(PerchStore.Read(text.Substring(0, text.Length / 2), r, W, 0, out slots, out error), "truncated");
        T.Eq(0, r.Count, "no partial state");
        T.False(PerchStore.Read(text.Replace("\t44\t", "\tx\t"), r, W, 0, out slots, out error), "corrupt number");
        T.False(PerchStore.Read(text.Replace("HB-PERCHES 1", "HB-PERCHES 9"), r, W, 0, out slots, out error), "version");
        T.False(PerchStore.Read("", r, W, 0, out slots, out error), "empty");
        T.Eq(0, r.Count, "still nothing");
    }

    static void StaleSlotOfOlderGenerationDropped()
    {
        var text = "HB-PERCHES 1\npoi\tw\t1\tp\t0\t0\t0\t0\ngen\t0\t3\nslot\t0\t0\t2\t1\t2\t3\t-\nend\t3\n";
        var r = new PoiRegistry<SlotState>();
        int slots; string error;
        T.True(PerchStore.Read(text, r, "w", 0, out slots, out error), "read " + error);
        T.Eq(0, slots, "old generation slot not restored");
    }

    static void AtomicSaveKeepsBackupAndLoadFallsBack()
    {
        var dir = Dir();
        try
        {
            var path = Path.Combine(dir, PerchStore.FileName);
            int slots; string source;
            T.False(PerchStore.Load(path, new PoiRegistry<SlotState>(), W, 0, out slots, out source), "missing file");
            var text = PerchStore.Write(Sample().All);
            PerchStore.Save(path, text);
            PerchStore.Save(path, text);
            T.False(File.Exists(path + ".tmp"), "no temp left");
            T.True(File.Exists(path + ".bak"), "backup kept");
            File.WriteAllText(path, text.Substring(0, 20));            // interrupted/corrupt main
            var r = new PoiRegistry<SlotState>();
            T.True(PerchStore.Load(path, r, W, 0, out slots, out source), "backup used");
            T.True(source.StartsWith("backup,main-rejected:"), "source with reason: " + source);
            T.Eq(3, slots, "slots from backup");
        }
        finally { Directory.Delete(dir, true); }
    }

    static void TabsAndNewlinesInNamesCannotBreakFormat()
    {
        var r = new PoiRegistry<SlotState>();
        var c = r.Get(new PoiKey("a\tb\nc", 1, "p\tq", 0, 0, 0, 0), 0);
        c.Slots[c.Slot(0, 0)] = new SlotState { Bird = "x\ty" };
        int slots; string error;
        T.True(PerchStore.Read(PerchStore.Write(r.All), new PoiRegistry<SlotState>(), "a b c", 0, out slots, out error), "read " + error);
        T.Eq(1, slots, "one slot");
    }

    static void CrashBetweenRenamesUsesCompleteTemp()
    {
        var dir = Dir();
        try
        {
            var path = Path.Combine(dir, PerchStore.FileName);
            var text = PerchStore.Write(Sample().All);
            File.WriteAllText(path + ".bak", "HB-PERCHES 1\nend 0\n");    // older, empty state
            File.WriteAllText(path + ".tmp", text);                          // newest, complete
            int slots; string source;
            var r = new PoiRegistry<SlotState>();
            T.True(PerchStore.Load(path, r, W, 0, out slots, out source), "loaded");
            T.Eq("temp", source, "temp preferred over older backup");
            T.Eq(3, slots, "newest slots");
        }
        finally { Directory.Delete(dir, true); }
    }

    static void CorruptMainNeverReplacesGoodBackup()
    {
        var dir = Dir();
        try
        {
            var path = Path.Combine(dir, PerchStore.FileName);
            var text = PerchStore.Write(Sample().All);
            PerchStore.Save(path, text);
            PerchStore.Save(path, text);                         // good main + good backup
            File.WriteAllText(path, "garbage");
            PerchStore.Save(path, text);
            T.True(File.Exists(path + ".corrupt"), "corrupt kept aside");
            int slots; string error;
            T.True(PerchStore.Read(File.ReadAllText(path + ".bak"), new PoiRegistry<SlotState>(), W, 0, out slots, out error), "backup still good");
        }
        finally { Directory.Delete(dir, true); }
    }

    static void VersionMismatchIsNamed()
    {
        int slots; string error;
        T.False(PerchStore.Read("HB-PERCHES 2\nend 0\n", new PoiRegistry<SlotState>(), W, 0, out slots, out error), "rejected");
        T.Eq("version 2", error, "diagnostic");
    }
}
