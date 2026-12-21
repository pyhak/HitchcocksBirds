using System.Collections.Generic;

namespace HitchcocksBirds.Core
{
    internal enum TrackAction { None, Lose, Drop }

    // alpha.4 P1: hidden-target timer per bird, bound to the target it measures. A new target, a target that
    // died or left the world, or a sighting restarts it; only LoseAfter of continuous hiding for the same
    // target loses it. Drop = the target is gone (dead or no longer in the world): clear it at once.
    internal sealed class TargetTrack
    {
        struct Entry { internal int Target; internal double Since; }

        readonly Dictionary<int, Entry> hidden = new Dictionary<int, Entry>();
        readonly double loseAfter;

        internal TargetTrack(double loseAfter) { this.loseAfter = loseAfter; }

        internal int Count { get { return hidden.Count; } }

        // target < 0: no target. present: alive and still in the world. seen: line of sight this check.
        internal TrackAction Update(int bird, int target, bool present, bool seen, double now)
        {
            if (target < 0) { hidden.Remove(bird); return TrackAction.None; }
            if (!present) { hidden.Remove(bird); return TrackAction.Drop; }
            Entry e;
            if (seen) { hidden.Remove(bird); return TrackAction.None; }
            if (!hidden.TryGetValue(bird, out e) || e.Target != target)
            {
                hidden[bird] = new Entry { Target = target, Since = now };
                return TrackAction.None;
            }
            if (now - e.Since < loseAfter) return TrackAction.None;
            hidden.Remove(bird);
            return TrackAction.Lose;
        }

        internal double HiddenFor(int bird, double now)
        {
            Entry e;
            return hidden.TryGetValue(bird, out e) ? now - e.Since : 0;
        }

        internal void Forget(int bird) { hidden.Remove(bird); }
        internal void Clear() { hidden.Clear(); }
    }
}
