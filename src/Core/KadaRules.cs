using System;
using System.Collections.Generic;

namespace HitchcocksBirds.Core
{
    internal enum KadaMessage { None, Draw, Fire }

    // The int userData of the vanilla item action effects package carries the kada's draw and fire events:
    // bits 0-11 held time in 10 ms, 12-27 shot number, 28-29 message, 30-31 ammo index.
    internal static class KadaWire
    {
        internal static int Encode(KadaMessage kind, float heldSeconds, int shot, int ammo = 0)
        {
            int held = heldSeconds > 0 ? (int)Math.Min(4095f, heldSeconds * 100f + .01f) : 0;
            return (ammo & 3) << 30 | (int)kind << 28 | (shot & 0xffff) << 12 | held;
        }

        internal static KadaMessage Kind(int data)
        {
            int k = data >> 28 & 3;
            return k == 1 ? KadaMessage.Draw : k == 2 ? KadaMessage.Fire : KadaMessage.None;
        }

        internal static float Held(int data) { return (data & 4095) / 100f; }
        internal static int Shot(int data) { return data >> 12 & 0xffff; }
        internal static int Ammo(int data) { return data >> 30 & 3; }
    }

    internal static class KadaRules
    {
        // Host only: the most a guest's hit can honestly do. damage = weapon, ball and draw as the host saw them;
        // bonus = the shooter's perks and buffs as the host computes them (1 = none). The host may miss a book or
        // a candy (1.2) and the sneak attack condition (3 at rank 5). A head hit: head multiplier, times 2 at
        // the highest attribute. server = difficulty and server settings.
        internal static int Ceiling(float damage, float bonus, bool crouching, bool head, float headMultiplier, float server)
        {
            float most = damage * (Math.Max(1f, bonus) + 1.2f + (crouching ? 3 : 0)) * (head ? 2 * Math.Max(1f, headMultiplier) : 1) * Math.Max(0f, server);
            return (int)Math.Min(60000f, most) + 1;
        }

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

    internal sealed class KadaFired
    {
        internal KadaShot Shot;
        internal KadaType Type;
        internal int Ammo;
        internal float Held;
        internal float Damage { get { return Type.Damage(Ammo, Type.Strain(Held)); } }
    }

    // Host only: one KadaFired per stone the host saw leave a slingshot. A hit names its shot, so a missed stone
    // never lends its full draw to a later one, and a repeated hit of the same stone is recognised.
    internal sealed class KadaLedger
    {
        internal const double Life = 10;
        sealed class Entry { internal KadaFired Fired; internal double Until; internal bool Used; }

        readonly Dictionary<int, double> draws = new Dictionary<int, double>();
        readonly Dictionary<long, Entry> shots = new Dictionary<long, Entry>();
        readonly List<long> old = new List<long>();

        static long Key(int shooter, int shot) { return (long)shooter << 16 | (uint)(shot & 0xffff); }
        internal int Count { get { return shots.Count; } }

        internal void Draw(int shooter, double now) { draws[shooter] = now; }
        internal void Cancel(int shooter) { draws.Remove(shooter); }

        // The claimed draw time counts only as far as the host itself saw the draw begin, and the claimed ball only
        // as far as the slingshot can load it and the shooter has it selected (selected: the host's view).
        internal KadaFired Fire(int shooter, int shot, KadaType type, int ammo, int selected, float claimed, double now)
        {
            Expire(now);
            double began;
            float seen = draws.TryGetValue(shooter, out began) ? (float)(now - began) : 0;
            draws.Remove(shooter);
            float held = Math.Min(claimed, seen + type.Jitter);
            var key = Key(shooter, shot);
            Entry e;
            if (shots.TryGetValue(key, out e)) return e.Fired;
            var fired = new KadaFired { Shot = new KadaShot(type.IsFull(held)), Type = type, Held = held,
                Ammo = Math.Min(type.AmmoIndex(ammo), type.AmmoIndex(selected)) };
            shots[key] = new Entry { Fired = fired, Until = now + Life };
            return fired;
        }

        internal KadaFired Find(int shooter, int shot)
        {
            Entry e;
            return shots.TryGetValue(Key(shooter, shot), out e) ? e.Fired : null;
        }

        // First hit: the shot. Later hits of the same stone: null with duplicate = true. Unknown stone: null.
        internal KadaFired Take(int shooter, int shot, double now, out bool duplicate)
        {
            duplicate = false;
            Expire(now);
            Entry e;
            if (!shots.TryGetValue(Key(shooter, shot), out e)) return null;
            if (e.Used) { duplicate = true; return null; }
            e.Used = true;
            return e.Fired;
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
