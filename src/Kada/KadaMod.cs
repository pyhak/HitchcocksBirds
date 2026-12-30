using System;
using System.IO;
using HarmonyLib;
using UnityEngine;

namespace HitchcocksBirds.Kada
{
    internal static class KadaMod
    {
        const string Id = "pyhak.hitchcocksbirds.kada";
        static string dir;

        // False (mod switched off, or its patches failed): the item exists but does nothing.
        internal static bool Ready { get; private set; }

        internal static string File(string name) { return Path.Combine(dir, name); }

        internal static void Install(string modPath)
        {
            dir = Path.Combine(modPath ?? ".", "Kada");
            var h = new Harmony(Id);
            try
            {
                h.Patch(AccessTools.Method(typeof(ItemActionLauncher), "instantiateProjectile"), prefix: new HarmonyMethod(typeof(KadaMod), nameof(Load)));
                h.Patch(AccessTools.Method(typeof(ItemClass), "InitializeModel"), postfix: new HarmonyMethod(typeof(KadaMod), nameof(Model)));
                h.Patch(AccessTools.Method(typeof(EntityPlayerLocal), "SetupStartingItems"), prefix: new HarmonyMethod(typeof(KadaMod), nameof(Starter)));
                KadaHost.Install(h);
                Ready = true;
                Log.Out("[HB.KADA] ready");
            }
            catch (Exception e)
            {
                try { h.UnpatchSelf(); } catch (Exception u) { Log.Error("[HB.KADA] unpatch " + u); }
                Log.Error("[HB.KADA] slingshot disabled: " + e);
            }
        }

        // ItemClass.GetItem would roll a random quality.
        internal static ItemValue Item(Core.KadaType type, int quality)
        {
            quality = Mathf.Clamp(quality, 1, 6);
            return new ItemValue(ItemClass.GetItemClass(type.Item).Id, quality, quality);
        }

        // The starter slingshot is always quality 1.
        static void Starter(EntityPlayerLocal __instance)
        {
            foreach (var stack in __instance.itemsOnEnterGame)
            {
                var c = stack.itemValue.ItemClass;
                var type = c != null ? Core.KadaType.Of(c.Name) : null;
                if (type != null) stack.itemValue = Item(type, 1);
            }
        }

        // The magazine item is the ordinary Small Stone, which is no projectile: load our stone instead.
        static bool Load(ItemActionLauncher __instance, ItemActionData __0, Vector3 __1, ref Transform __result)
        {
            if (!(__instance is ItemActionHbKada)) return true;
            __instance.LastProjectileType = ItemClass.GetItem(__instance.MagazineItemNames[__0.invData.itemValue.SelectedAmmoTypeIndex]);
            __result = KadaStone.Create((ItemActionLauncher.ItemActionDataLauncher)__0, __1);
            return false;
        }

        static void Model(ItemClass __instance, GameObject __0, bool __result)
        {
            var type = __result && !GameManager.IsDedicatedServer ? Core.KadaType.Of(__instance.Name) : null;
            if (type == null) return;
            try { KadaView.Build(__0, type); }
            catch (Exception e) { Log.Error("[HB.KADA] model " + e); }
        }
    }
}
