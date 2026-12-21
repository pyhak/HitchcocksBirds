using System;
using HitchcocksBirds.Core;

static class NatureTests
{
    static void WeightsMatchTheApprovedShares()
    {
        int tree = 0, post = 0, circle = 0, hop = 0, n = 10000;
        for (int i = 0; i < n; i++)
        {
            switch (NaturePolicy.Choose((i + .5) / n))
            {
                case NatureKind.Tree: tree++; break;
                case NatureKind.Post: post++; break;
                case NatureKind.Circle: circle++; break;
                default: hop++; break;
            }
        }
        T.Eq(3500, tree, "tree 35%");
        T.Eq(3000, post, "post 30%");
        T.Eq(2500, circle, "circle 25%");
        T.Eq(1000, hop, "hop 10%");
    }

    static void RandomRollsLandNearTheShares()
    {
        var rng = new Random(7);
        int tree = 0, n = 20000;
        for (int i = 0; i < n; i++) if (NaturePolicy.Choose(rng.NextDouble()) == NatureKind.Tree) tree++;
        T.True(Math.Abs(tree / (double)n - .35) < .02, "tree share with random rolls");
    }

    static void TreeSupportLostOnlyWhenTheLoadedRootIsNoLongerATree()
    {
        T.False(NaturePolicy.TreeSupportLost(false, false), "unloaded root (model far from host camera) keeps the bird");
        T.False(NaturePolicy.TreeSupportLost(false, true), "unloaded, tree recorded");
        T.False(NaturePolicy.TreeSupportLost(true, true), "tree still standing");
        T.True(NaturePolicy.TreeSupportLost(true, false), "felled tree");
    }

    static void FallbackOrder()
    {
        foreach (var k in new[] { NatureKind.Tree, NatureKind.Post, NatureKind.Hop })
            T.Eq(Support.Utility, NaturePolicy.Order(k)[0], "prefer pole " + k);
        T.Eq(Support.Tree, NaturePolicy.Order(NatureKind.Tree)[1], "tree first");
        T.Eq(Support.Post, NaturePolicy.Order(NatureKind.Tree)[2], "then post");
        T.Eq(Support.Post, NaturePolicy.Order(NatureKind.Post)[1], "post first");
        T.Eq(3, NaturePolicy.Order(NatureKind.Hop).Length, "hop needs a perch");
        T.Eq(0, NaturePolicy.Order(NatureKind.Circle).Length, "circle needs none");
    }

    static void ClassifiesInstalledNames()
    {
        foreach (var t in new[] { "treeOakSml01", "treeMountainPine19m", "treePlainsTree2", "treeBurntMaple01", "treeFirLrg", "treeDeadTree01" })
            T.Eq(Support.Tree, NaturePolicy.Classify(t), t);
        foreach (var t in new[] { "treeTallGrassDiagonal", "treeDesertShrub", "treePlantedOak1", "treeMaster", "treeLargeRandomHelper", "treeShortGrass", "treeDeadPineLeaf" })
            T.True(NaturePolicy.Classify(t) != Support.Tree, t + " is not a tree perch");
        foreach (var p in new[] { "woodPoleUtilitySupport", "chainlinkFencePole", "resourceRock01", "rockResource02", "treeStump", "cntSedanWreck01", "boulder01" })
            T.Eq(Support.Post, NaturePolicy.Classify(p), p);
        foreach (var x in new[] { "terrDirt", "grass", "cobblestoneShapes:cube", "", null })
            T.Eq(Support.None, NaturePolicy.Classify(x), x ?? "null");
    }

    static void UtilityPoles()
    {
        foreach (var p in new[] { "woodPoleUtilitySupport", "woodPillar50UtilityTop", "utilityPole01", "telephonePole", "PowerPole" })
            T.True(NaturePolicy.UtilityPole(p), p);
        foreach (var p in new[] { "chainlinkFencePole", "flagpole_01", "poleBarrier", "rock01", "woodPillar50", "utilityGasMeter01", null })
            T.False(NaturePolicy.UtilityPole(p), p ?? "null");
        T.False(NaturePolicy.TallEnough(Support.Utility, 2), "short remnant");
        T.True(NaturePolicy.TallEnough(Support.Utility, 3), "intact pole");
    }

    static void HeightRules()
    {
        T.False(NaturePolicy.TallEnough(Support.Tree, 3), "sapling");
        T.True(NaturePolicy.TallEnough(Support.Tree, 7), "small oak");
        T.True(NaturePolicy.TallEnough(Support.Post, 1), "rock");
        T.False(NaturePolicy.TallEnough(Support.Post, 0), "ground");
        T.False(NaturePolicy.TallEnough(Support.None, 9), "none");
    }
}
