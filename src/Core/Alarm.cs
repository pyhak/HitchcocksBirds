using System;
using System.Collections.Generic;

namespace HitchcocksBirds.Core
{
    internal enum AlarmSource { BirdWoke, Glass, Gunfire }

    internal struct AlarmBird
    {
        internal int Id;
        internal PoiKey Poi;
        internal P3 Position;
        internal bool Sleeping;
    }

    // E4.2: one alarm event wakes at most AlarmMaxNeighbors sleeping birds of the same POI within the
    // source's radius and line of sight, nearest first, then the POI is on cooldown. Birds woken by an
    // alarm do not raise new alarms (no chain), so a quiet distant player never triggers the whole POI.
    internal sealed class AlarmPlanner
    {
        readonly Dictionary<PoiKey, double> cooldown = new Dictionary<PoiKey, double>();
        readonly HashSet<int> alarmed = new HashSet<int>();

        // Call when a bird woke: true if it was woken by an alarm (must not raise another).
        internal bool WokenByAlarm(int id) { return alarmed.Contains(id); }

        internal List<int> Plan(AlarmSource source, PoiKey poi, P3 at, int sourceBird, double now,
            IEnumerable<AlarmBird> birds, Func<P3, P3, bool> lineOfSight, Tuning t)
        {
            var woken = new List<int>();
            if (source == AlarmSource.BirdWoke && alarmed.Contains(sourceBird)) return woken;
            double until;
            if (cooldown.TryGetValue(poi, out until) && now < until) return woken;
            float radius = source == AlarmSource.Gunfire ? t.NoiseAlarmRadius : t.AlarmRadius;
            var near = new List<KeyValuePair<float, AlarmBird>>();
            foreach (var b in birds)
            {
                if (!b.Sleeping || b.Id == sourceBird || !b.Poi.Equals(poi)) continue;
                float d = b.Position.Dist(at);
                if (d <= radius) near.Add(new KeyValuePair<float, AlarmBird>(d, b));
            }
            near.Sort((x, y) => x.Key != y.Key ? x.Key.CompareTo(y.Key) : x.Value.Id.CompareTo(y.Value.Id));
            foreach (var pair in near)
            {
                if (woken.Count >= t.AlarmMaxNeighbors) break;
                if (lineOfSight != null && !lineOfSight(at, pair.Value.Position)) continue;
                woken.Add(pair.Value.Id);
                alarmed.Add(pair.Value.Id);
            }
            if (woken.Count > 0) cooldown[poi] = now + t.AlarmCooldown;
            return woken;
        }

        internal void Forget(int id) { alarmed.Remove(id); }
    }
}
