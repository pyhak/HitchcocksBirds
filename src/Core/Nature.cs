using System;

namespace HitchcocksBirds.Core
{
    // E6.5: lone biome zombies become nature birds 1:1 (same vanilla biome budget).
    internal enum NatureKind { Tree, Post, Circle, Hop }
    internal enum Support { None, Tree, Post, Utility }

    internal static class NaturePolicy
    {
        // Owner-approved start weights (WORK.md 20.12.2026): 35% tree, 30% pole/fence/wreck/rock, 25% circling,
        // 10% hopping between perches.
        internal const double TreeShare = .35, PostShare = .30, CircleShare = .25;

        internal static NatureKind Choose(double roll)
        {
            if (roll < TreeShare) return NatureKind.Tree;
            if (roll < TreeShare + PostShare) return NatureKind.Post;
            if (roll < TreeShare + PostShare + CircleShare) return NatureKind.Circle;
            return NatureKind.Hop;
        }

        // Supports to try, in order; an empty list (or none found) means circling.
        static readonly Support[] TreeFirst = { Support.Utility, Support.Tree, Support.Post };
        static readonly Support[] PostFirst = { Support.Utility, Support.Post, Support.Tree };
        static readonly Support[] NoSupport = new Support[0];

        internal static Support[] Order(NatureKind k)
        {
            switch (k)
            {
                case NatureKind.Tree: return TreeFirst;
                case NatureKind.Post: return PostFirst;
                case NatureKind.Hop: return TreeFirst;
                default: return NoSupport;
            }
        }

        static readonly string[] NotTree = { "grass", "shrub", "bush", "planted", "helper", "master", "plant", "cactus", "stump", "treehouse", "leaf" };
        static readonly string[] PostWords = { "pole", "fence", "rock", "boulder", "stump", "cactus", "post" };
        static readonly string[] NotPost = { "rockslide", "rocket", "flagpole_", "poleBarrier" };

        internal static bool UtilityPole(string name)
        {
            return !string.IsNullOrEmpty(name) &&
                (name.IndexOf("poleutility", StringComparison.OrdinalIgnoreCase) >= 0 ||
                 name.IndexOf("utilitypole", StringComparison.OrdinalIgnoreCase) >= 0 ||
                 name.IndexOf("telephonepole", StringComparison.OrdinalIgnoreCase) >= 0 ||
                 name.IndexOf("powerpole", StringComparison.OrdinalIgnoreCase) >= 0 ||
                 // V3.5.0 prefabs build utility poles from woodPillar50 + woodPoleUtilitySupport + woodPillar50UtilityTop.
                 name.IndexOf("pillar50utility", StringComparison.OrdinalIgnoreCase) >= 0);
        }

        // Installed V3.5.0 names: trees are tree<Species>… multi-blocks (MultiBlockDim height 7–21); poles are
        // *PoleUtility*/utilityPole*/telephonePole*, fences *Fence*, rocks rock*/resourceRock*/boulder*, wrecks cnt<Car>….
        internal static Support Classify(string name)
        {
            if (string.IsNullOrEmpty(name)) return Support.None;
            var n = name.ToLowerInvariant();
            if (n.StartsWith("tree", StringComparison.Ordinal))
            {
                bool tree = true;
                foreach (var bad in NotTree) if (n.Contains(bad)) { tree = false; break; }
                if (tree) return Support.Tree;
            }
            foreach (var bad in NotPost) if (n.Contains(bad.ToLowerInvariant())) return Support.None;
            foreach (var good in PostWords) if (n.Contains(good)) return Support.Post;
            if (BlockKinds.IsVehicle(name)) return Support.Post;
            return Support.None;
        }

        // A tree perch must be on a real crown, not a sapling; a post at least one block above the ground.
        internal static bool TallEnough(Support s, int heightAboveGround)
        {
            if (s == Support.Utility) return heightAboveGround >= 3;
            return s == Support.Tree ? heightAboveGround >= 4 : s == Support.Post && heightAboveGround >= 1;
        }

        // A tree perch is lost only when its chunk is loaded and no tree stands at the root any more
        // (decoration store, chunk block and block entity all agree it is gone: felled or destroyed).
        // A missing or re-created model transform is not evidence: on a listen host, decoration models exist
        // only near the host's camera, so birds near a guest or behind the host must stay perched.
        internal static bool TreeSupportLost(bool rootLoaded, bool treeAtRoot)
        {
            return rootLoaded && !treeAtRoot;
        }
    }
}
