namespace HitchcocksBirds.Core
{
    // One row per ball. Gravity scales the stone's fall: a lower value is a flatter arc.
    internal sealed class KadaAmmo
    {
        internal string Item;
        internal float Damage, Gravity;

        internal static readonly KadaAmmo Stone = new KadaAmmo { Item = "resourceRockSmall", Damage = 1, Gravity = 1 };
        internal static readonly KadaAmmo Iron = new KadaAmmo { Item = "hbAmmoIronBall", Damage = 1.25f, Gravity = .85f };
        internal static readonly KadaAmmo Steel = new KadaAmmo { Item = "hbAmmoSteelBall", Damage = 1.5f, Gravity = .7f };
    }

    // Values of quality 1; higher quality adds damage and durability in xml/kada_items.xml.
    // One row per slingshot; the only place where they differ in code. Ammo is in the order of the item's
    // Magazine_items (weakest first), so an index means the same ball on every peer.
    internal sealed class KadaType
    {
        internal const float BaseDamage = 25, BaseSpeed = 40;   // DamageEntity and Velocity of the hbKadaStone projectile

        internal string Item, Model;
        internal float FullDraw, MinDamage, MaxDamage, Speed;
        internal KadaAmmo[] Ammo;

        internal static readonly KadaType[] All =
        {
            new KadaType { Item = "hbKada", Model = "HB_Kada", FullDraw = 1.2f, MinDamage = 15, MaxDamage = 25, Speed = 40,
                Ammo = new[] { KadaAmmo.Stone } },
            new KadaType { Item = "hbKadaHunter", Model = "HB_KadaHunter", FullDraw = 1f, MinDamage = 25, MaxDamage = 40, Speed = 55,
                Ammo = new[] { KadaAmmo.Stone, KadaAmmo.Iron } },
            new KadaType { Item = "hbKadaTactical", Model = "HB_KadaTactical", FullDraw = .8f, MinDamage = 40, MaxDamage = 60, Speed = 75,
                Ammo = new[] { KadaAmmo.Stone, KadaAmmo.Iron, KadaAmmo.Steel } },
        };

        internal static KadaType Of(string item)
        {
            foreach (var t in All) if (t.Item == item) return t;
            return null;
        }

        // A ball this slingshot cannot load counts as a stone.
        internal int AmmoIndex(int index) { return index >= 0 && index < Ammo.Length ? index : 0; }

        internal bool IsFull(float held) { return held >= FullDraw && !float.IsInfinity(held); }
        internal float Strain(float held) { return held > 0 ? System.Math.Min(1f, held / FullDraw) : 0; }
        internal float Damage(int ammo, float strain) { return (MinDamage + (MaxDamage - MinDamage) * strain) * Ammo[AmmoIndex(ammo)].Damage; }
        internal float DamageScale(int ammo, float strain) { return Damage(ammo, strain) / BaseDamage; }
        internal float SpeedScale(float strain) { return Speed / BaseSpeed * (.35f + .65f * strain); }

        // Draw and fire packages may arrive unevenly; a fast slingshot gets less allowance.
        internal float Jitter { get { return System.Math.Min(.35f, .3f * FullDraw); } }
    }
}
