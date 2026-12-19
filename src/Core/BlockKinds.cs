using System;

namespace HitchcocksBirds.Core
{
    // Name/material based block classification shared by the game adapter. Installed V3.5.0 data:
    // vehicles are cnt* containers (cntSedan…, cntSUV…, cntSemiTruck…, cntBusSchool…, forklift…),
    // glass uses material Mglass*.
    internal static class BlockKinds
    {
        static readonly string[] Vehicle =
        {
            "sedan", "suv", "truck", "bus", "van", "pickup", "police", "ambulance", "hatchback", "wagon",
            "forklift", "tractor", "jeep", "cardealer", "racer", "minivan", "car0", "carlot",
        };
        static readonly string[] NotVehicle = { "carparts", "cart", "cardboard", "carpet", "tilttruck", "handtruck", "busted", "business", "bush", "shoes", "sign", "wheel" };

        internal static bool IsVehicle(string name)
        {
            if (string.IsNullOrEmpty(name)) return false;
            var n = name.ToLowerInvariant();
            foreach (var bad in NotVehicle) if (n.Contains(bad)) return false;
            foreach (var good in Vehicle) if (n.Contains(good)) return true;
            return false;
        }

        internal static bool IsGlass(string material)
        {
            return material != null && material.StartsWith("Mglass", StringComparison.OrdinalIgnoreCase);
        }

        internal static Vox Kind(bool air, bool collides, bool terrain, string name, string material)
        {
            if (air || !collides) return Vox.Air;
            if (terrain) return Vox.Terrain;
            if (IsGlass(material)) return Vox.Glass;
            if (IsVehicle(name)) return Vox.Vehicle;
            return Vox.Solid;
        }
    }
}
