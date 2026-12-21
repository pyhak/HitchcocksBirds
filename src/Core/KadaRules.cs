using System;
using System.Collections.Generic;

namespace HitchcocksBirds.Core
{
    internal enum KadaMessage { None, Draw, Fire }

    // The int userData of the vanilla item action effects package carries the kada's draw and fire events:
    // bits 0-11 held time in 10 ms, 12-27 shot number, 28-29 message.
    internal static class KadaWire
    {
        internal static int Encode(KadaMessage kind, float heldSeconds, int shot)
        {
            int held = heldSeconds > 0 ? (int)Math.Min(4095f, heldSeconds * 100f + .01f) : 0;
            return (int)kind << 28 | (shot & 0xffff) << 12 | held;
        }

        internal static KadaMessage Kind(int data)
        {
            int k = data >> 28 & 3;
            return k == 1 ? KadaMessage.Draw : k == 2 ? KadaMessage.Fire : KadaMessage.None;
        }

        internal static float Held(int data) { return (data & 4095) / 100f; }
        internal static int Shot(int data) { return data >> 12 & 0xffff; }
    }

    internal static class KadaRules
    {
        internal static float Strain(float heldSeconds)
        {
            return heldSeconds <= 0 ? 0 : Math.Min(1f, heldSeconds / KadaShot.FullDrawSeconds);
        }

        // Full draw: the item's EntityDamage (25). No draw: 60 % (15).
        internal static float DamageScale(float strain) { return .6f + .4f * strain; }
        internal static float SpeedScale(float strain) { return .35f + .65f * strain; }

        // K6: how far a stone landing on this surface attracts birds (metres).
        internal static float LureRadius(string surface)
        {
            switch (surface)
            {
                case "metal": return 8;
                case "wood": return 4;
                case "earth": case "stone": case "plant": return 2;
            }
            return 0;
        }
    }

    // Host only: one KadaShot per stone the host saw leave a kada. A hit names its shot, so a missed stone
    // never lends its full draw to a later one, and a repeated hit of the same stone is recognised.
    internal sealed class KadaLedger
    {
        internal const double Life = 10;
        internal const float Jitter = .35f;   // draw and fire packages may arrive unevenly
        sealed class Entry { internal KadaShot Shot; internal double Until; internal bool Used; }

        readonly Dictionary<int, double> draws = new Dictionary<int, double>();
        readonly Dictionary<long, Entry> shots = new Dictionary<long, Entry>();
        readonly List<long> old = new List<long>();

        static long Key(int shooter, int shot) { return (long)shooter << 16 | (uint)(shot & 0xffff); }
        internal int Count { get { return shots.Count; } }

        internal void Draw(int shooter, double now) { draws[shooter] = now; }
        internal void Cancel(int shooter) { draws.Remove(shooter); }

        // The claimed draw time counts only as far as the host itself saw the draw begin. Returns the accepted time.
        internal float Fire(int shooter, int shot, float claimed, double now)
        {
            Expire(now);
            double began;
            float seen = draws.TryGetValue(shooter, out began) ? (float)(now - began) : 0;
            draws.Remove(shooter);
            float held = Math.Min(claimed, seen + Jitter);
            var key = Key(shooter, shot);
            if (!shots.ContainsKey(key)) shots[key] = new Entry { Shot = new KadaShot(held), Until = now + Life };
            return held;
        }

        // First hit: the shot. Later hits of the same stone: null with duplicate = true. Unknown stone: null.
        internal KadaShot Take(int shooter, int shot, double now, out bool duplicate)
        {
            duplicate = false;
            Expire(now);
            Entry e;
            if (!shots.TryGetValue(Key(shooter, shot), out e)) return null;
            if (e.Used) { duplicate = true; return null; }
            e.Used = true;
            return e.Shot;
        }

        internal void Forget(int shooter)
        {
            draws.Remove(shooter);
            old.Clear();
            foreach (var k in shots.Keys) if ((int)(k >> 16) == shooter) old.Add(k);
            foreach (var k in old) shots.Remove(k);
        }

        internal void Clear() { draws.Clear(); shots.Clear(); }

        void Expire(double now)
        {
            old.Clear();
            foreach (var p in shots) if (now > p.Value.Until) old.Add(p.Key);
            foreach (var k in old) shots.Remove(k);
        }
    }
}
