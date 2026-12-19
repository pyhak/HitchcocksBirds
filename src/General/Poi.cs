using HarmonyLib;
using HitchcocksBirds.Core;
using System;
using UnityEngine;

namespace HitchcocksBirds.General
{
    // Per-slot state of the general (non-fixture) path; fields arrive with the allocator (E2.4).
    internal sealed class SlotState { }

    // E2.2: game adapter for POI identity. Opt-in (HB_GENERAL=1) until runtime gate A.
    internal static class Poi
    {
        internal static readonly bool Enabled = Environment.GetEnvironmentVariable("HB_GENERAL") == "1";
        const string Tag = "[HB.E2] ";
        internal static readonly PoiRegistry<SlotState> Registry = new PoiRegistry<SlotState>();

        internal static string WorldScope()
        {
            return GamePrefs.GetString(EnumGamePrefs.GameWorld) + "/" + GamePrefs.GetString(EnumGamePrefs.GameName);
        }

        internal static PoiKey Key(PrefabInstance p)
        {
            var o = p.boundingBoxPosition;
            return new PoiKey(WorldScope(), p.id, p.prefab != null ? p.prefab.PrefabName : p.name, o.x, o.y, o.z, p.rotation);
        }

        internal static bool Volume(SleeperVolume v, out PoiKey key, out int volume)
        {
            key = default(PoiKey);
            volume = -1;
            var p = v != null ? v.prefabInstance : null;
            if (p == null || p.sleeperVolumes == null) return false;
            volume = p.sleeperVolumes.IndexOf(v);
            if (volume < 0) return false;
            key = Key(p);
            return true;
        }

        internal static void Install(Harmony harmony)
        {
            if (!Enabled) return;
            harmony.Patch(AccessTools.Method(typeof(SleeperVolume), "Reset"),
                postfix: new HarmonyMethod(typeof(Poi), nameof(Reset)));
            Perches.Install(harmony);
            harmony.Patch(AccessTools.Method(typeof(World), "UnloadWorld"),
                prefix: new HarmonyMethod(typeof(Poi), nameof(Unload)));
            Log.Out(Tag + "identity ready");
        }

        static void Reset(SleeperVolume __instance)
        {
            try
            {
                PoiKey key;
                int volume;
                if (!Volume(__instance, out key, out volume)) return;
                int g = Registry.Reset(key, volume, Time.realtimeSinceStartupAsDouble);
                Log.Out(Tag + "reset poi=" + key + " volume=" + volume + " generation=" + g);
            }
            catch (Exception e) { Log.Warning(Tag + "reset failed " + e.GetType().Name); }
        }

        static void Unload()
        {
            int n = Registry.Count;
            Registry.ClearWorld(WorldScope());
            var scope = WorldScope();
            Perches.Forget(k => k.World == scope);
            Log.Out(Tag + "unload contexts=" + n + "->" + Registry.Count);
        }
    }
}
