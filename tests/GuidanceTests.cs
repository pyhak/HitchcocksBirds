using HitchcocksBirds.Core;

static class GuidanceTests
{
    static readonly P3 Center = new P3(247.5f, 40f, -876f);
    static readonly P3 Bird = new P3(251.5f, 51f, -880f);

    static void RevealPointsToBirdNotRoom()
    {
        var g = new GuidanceMap();
        var shown = g.OnAdd(Center, Bird);
        T.True(shown.Dist(Bird) < 0.01f, "shows bird");
        T.True(g.OnRemove(Center).Dist(Bird) < 0.01f, "vanilla remove by center removes the bird marker");
        T.Eq(0, g.Count, "cleared");
    }

    static void UnknownBirdKeepsVanillaCenter()
    {
        var g = new GuidanceMap();
        T.True(g.OnAdd(Center, null).Dist(Center) < 0.01f, "center");
    }

    static void FollowsFlyingBirdAndOwnReAddPasses()
    {
        var g = new GuidanceMap();
        g.OnAdd(Center, Bird);
        T.Eq(0, g.Moves(c => Bird).Count, "not moved");
        var flying = new P3(260f, 60f, -870f);
        var moves = g.Moves(c => flying);
        T.Eq(1, moves.Count, "moved");
        // Updater: remove old shown point (unknown key -> passes), set, re-add (known shown -> passes).
        T.True(g.OnRemove(g.Shown(Center)).Dist(Bird) < 0.01f, "old point passes");
        g.Set(Center, flying);
        T.True(g.OnAdd(flying, null).Dist(flying) < 0.01f, "re-add passes");
        T.Eq(1, g.Count, "still one marker");
        T.True(g.OnRemove(Center).Dist(flying) < 0.01f, "final vanilla remove hits the moved marker");
    }

    static void DeadBirdLeavesMarkerUntilVanillaRemoves()
    {
        var g = new GuidanceMap();
        g.OnAdd(Center, Bird);
        T.Eq(0, g.Moves(c => null).Count, "no bird -> no move");
        T.Eq(1, g.Count, "kept");
    }
}
