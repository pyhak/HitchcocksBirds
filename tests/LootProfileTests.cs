using System.Collections.Generic;
using HitchcocksBirds.Core;

static class LootProfileTests
{
    static void ExpectationMatchesTheBirdClassOldestFirst()
    {
        var q = new LootExpect();
        q.Add(1, "zombieNurse", 0);
        q.Add(2, "zombieSoldierFeral", 1);
        q.Add(1, "zombieBoe", 2);
        T.Eq("zombieSoldierFeral", q.Take(2, 3), "other bird class");
        T.Eq("zombieNurse", q.Take(1, 3), "oldest first");
        T.Eq("zombieBoe", q.Take(1, 3), "then the next");
        T.Eq(null, q.Take(1, 3), "none left: a native vulture keeps its own profile");
    }

    static void StaleExpectationsExpire()
    {
        var q = new LootExpect();
        q.Add(1, "zombieNurse", 0);
        T.Eq(null, q.Take(1, LootExpect.Ttl + 1), "an expectation without a spawn does not attach later");
        T.Eq(0, q.Count, "dropped");
        q.Add(1, null, 0);
        T.Eq(0, q.Count, "no original, no expectation");
    }

    static void FileRoundTripAndBadLines()
    {
        var map = new Dictionary<int, string> { { 205, "zombieNurse" }, { 17, "zombieBikerCharged" } };
        var lines = LootFile.Write(map);
        T.True(lines[0].StartsWith("#"), "header");
        T.Eq("17 zombieBikerCharged", lines[1], "sorted by id");
        var back = LootFile.Parse(lines);
        T.Eq(2, back.Count, "round trip");
        T.Eq("zombieNurse", back[205], "value");
        var bad = LootFile.Parse(new[] { "x zombieBoe", "12", "", "  ", "13 a b", "14 zombieBoe" });
        T.Eq(1, bad.Count, "bad lines skipped");
        T.Eq("zombieBoe", bad[14], "good line kept");
    }
}
