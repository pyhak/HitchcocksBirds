namespace HitchcocksBirds.Core
{
    internal enum KadaCue { None, Bird, PrivateCrack }

    // One instance per server-confirmed hbKada stone. Never construct from client hit claims.
    // Preserve the normal damage pipeline, attribution, quest credit and loot on every hit.
    internal sealed class KadaShot
    {
        internal const float FullDrawSeconds = 1.2f;
        readonly bool full;
        bool resolved, birdHit, head, notified;

        internal KadaShot(float heldSeconds)
        {
            full = heldSeconds >= FullDrawSeconds && !float.IsInfinity(heldSeconds);
        }

        static bool KnownBird(string bird)
        {
            return Tiers.IsGiant(bird) || bird == Tiers.BaseBird || bird == Tiers.BirdOf(Tier.Feral)
                || bird == Tiers.BirdOf(Tier.Radiated) || bird == Tiers.BirdOf(Tier.Charged)
                || bird == Tiers.BirdOf(Tier.Infernal);
        }

        internal static int Chance(string bird, bool scout, bool asleep)
        {
            if (bird == Tiers.Behemoth) return 0;
            if (bird == Tiers.Titan) return 10;
            int chance;
            if (bird == Tiers.BaseBird) chance = 95;
            else if (bird == Tiers.BirdOf(Tier.Feral)) chance = 80;
            else if (bird == Tiers.BirdOf(Tier.Radiated)) chance = 60;
            else if (bird == Tiers.BirdOf(Tier.Charged) || bird == Tiers.BirdOf(Tier.Infernal))
                chance = 0; // No approved rate for these tiers yet.
            else return 0;
            if (scout) chance = 75;
            if (chance == 0) return 0;
            return System.Math.Min(100, chance + (asleep ? 15 : 0));
        }

        // First confirmed impact only. Take sleeping state BEFORE applying hit reactions.
        // True requests lethal damage. False leaves native damage intact.
        internal bool Impact(string bird, bool scout, bool asleep, bool headHit, System.Random hostRandom)
        {
            if (resolved) return false;
            resolved = true;
            birdHit = KnownBird(bird);
            head = headHit && birdHit;
            if (!full || !head) return false;
            int pct = Chance(bird, scout, asleep);
            return pct > 0 && hostRandom.Next(100) < pct;
        }

        // Call once after the same hit completes, including ordinary lethal headshots.
        internal KadaCue TakeImpactCue(bool killedByThisImpact)
        {
            if (!resolved || notified || !birdHit) return KadaCue.None;
            notified = true;
            return head && killedByThisImpact ? KadaCue.PrivateCrack : KadaCue.Bird;
        }
    }
}
