using HarmonyLib;
using HitchcocksBirds.Core;
using System;
using UnityEngine;

namespace HitchcocksBirds.General
{
    // E2.2: game adapter for POI identity. Opt-in (HB_GENERAL=1) until runtime gate A.
    internal static class Poi
    {
        internal static bool Enabled { get { return Config.Current.Enabled && Config.Current.General; } }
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
            if (Environment.GetEnvironmentVariable("HB_E1B") == "1")
            {
                Log.Warning(Tag + "general path off: E1 fixture (HB_E1B) is active");
                return;
            }
            if (!Spawner.Install()) return;
            try
            {
                harmony.Patch(AccessTools.Method(typeof(SleeperVolume), "Reset"),
                    postfix: new HarmonyMethod(typeof(Poi), nameof(Reset)));
                Perches.Install(harmony);
                Early.Install(harmony);
                Guidance.Install(harmony);
                Perceive.Install(harmony);
                Alarm.Install(harmony);
                harmony.Patch(AccessTools.Method(typeof(World), "UnloadWorld"),
                    prefix: new HarmonyMethod(typeof(Poi), nameof(Unload)));
            }
            catch (Exception e)
            {
                // All or nothing: without reset/unload tracking the spawn patches must not stay active.
                try { harmony.UnpatchSelf(); new Harmony(Spawner.HarmonyId).UnpatchSelf(); }
                catch (Exception u) { Log.Error(Tag + "unpatch failed " + u); }
                Log.Error(Tag + "general path disabled, patches removed: " + e);
                return;
            }
            Log.Out(Tag + "identity ready");
            // R2: optional modules, each fail-closed on its own Harmony id: a failure removes only that
            // module's patches and leaves it off; the verified base keeps running.
            Arrive.Installed = Optional("flight", Config.Current.NeedFlight, Arrive.Install);
            Optional("routes", Config.Current.NeedRoutes, Sources.Install);
            Optional("budget", true, SpawnBudget.Install);
            Optional("waves", Config.Current.NeedWaves, Flocks.Install);
            Optional("bloodmoonraid", Config.Current.UseBloodMoon, BloodMoonRaid.Install);
            Optional("attacklog", Config.Current.UseBloodMoon, AttackLog.Install);
            Optional("census", true, Census.Install);
            Optional("loot", true, LootProfile.Install);   // E5.5: converted birds keep the original enemy's loot bag rules   // logging only: new non-bird enemies per route, profile tooltip
        }

        internal const string OptionalPrefix = "pyhak.hitchcocksbirds.general.";

        static bool Optional(string name, bool wanted, Action<Harmony> install)
        {
            if (!wanted) return false;
            var h = new Harmony(OptionalPrefix + name);
            try
            {
                install(h);
                return true;
            }
            catch (Exception e)
            {
                try { h.UnpatchSelf(); } catch (Exception u) { Log.Error(Tag + "unpatch " + name + " failed " + u); }
                Log.Error(Tag + "module " + name + " disabled, its patches removed: " + e);
                return false;
            }
        }

        static void Reset(SleeperVolume __instance)
        {
            try
            {
                PoiKey key;
                int volume;
                // Only the host owns POI bird state and its save file; a remote client must not write one.
                var world = GameManager.Instance != null ? GameManager.Instance.World : null;
                if (world == null || world.IsRemote()) return;
                if (!Volume(__instance, out key, out volume)) return;
                Persist.EnsureLoaded(Time.realtimeSinceStartupAsDouble);
                int g = Registry.Reset(key, volume, Time.realtimeSinceStartupAsDouble);
                Persist.MarkDirty();
                Log.Out(Tag + "reset poi=" + key + " volume=" + volume + " generation=" + g);
            }
            catch (Exception e) { Log.Warning(Tag + "reset failed " + e); }
        }

        static void Unload()
        {
            var world = GameManager.Instance != null ? GameManager.Instance.World : null;
            if (world == null || !world.IsRemote()) Persist.Unload(Time.realtimeSinceStartupAsDouble);
            int n = Registry.Count;
            Registry.ClearWorld(WorldScope());
            var scope = WorldScope();
            Perches.Forget(k => k.World == scope);
            Early.ClearWorld();
            Spawner.ClearWorld();
            Sources.BloodMoonBirds.Clear();
            Sources.QuestBirds.Clear();
            SpawnBudget.ClearWorld();
            BloodMoonRaid.ClearWorld();
            Sources.NativeWaveBirds.Clear();
            Nature.ClearWorld();
            Arrive.ClearTracking();
            Census.ClearWorld();
            LootProfile.Unload(Time.realtimeSinceStartupAsDouble);
            Guidance.ClearWorld();
            Perceive.ClearWorld();
            Log.Out(Tag + "unload contexts=" + n + "->" + Registry.Count);
        }
    }
}
