using System;
using System.Collections.Generic;
using HarmonyLib;
using HitchcocksBirds.Core;
using UnityEngine;

namespace HitchcocksBirds.General
{
    // E4.2: local alarms for general-path birds (AlarmPlanner in Core): a bird woken by vanilla
    // (damage, sight, noise, near touch), broken glass, or player gunfire/explosions wakes a few
    // sleeping neighbours of the same POI with line of sight. No chains, per-POI cooldown.
    internal static class Alarm
    {
        const string Tag = "[HB.E4.2] ";
        static readonly AlarmPlanner planner = new AlarmPlanner();
        static readonly HashSet<string> clips = new HashSet<string>();
        static bool waking;
        internal static int Hush = -1;   // a bird whose waking raises no alarm (silent slingshot kill, lure)

        internal static void Install(Harmony harmony)
        {
            harmony.Patch(AccessTools.Method(typeof(EntityAlive), "ConditionalTriggerSleeperWakeUp"),
                prefix: new HarmonyMethod(typeof(Alarm), nameof(BeforeWake)),
                postfix: new HarmonyMethod(typeof(Alarm), nameof(AfterWake)));
            harmony.Patch(AccessTools.Method(typeof(GameManager), "ChangeBlocks"),
                prefix: new HarmonyMethod(typeof(Alarm), nameof(Blocks)));
            harmony.Patch(AccessTools.Method(typeof(AIDirector), "NotifyNoise"),
                postfix: new HarmonyMethod(typeof(Alarm), nameof(Noise)));
        }

        static P3 P(Vector3 v) { return new P3(v.x, v.y, v.z); }
        static Vector3 V(P3 p) { return new Vector3(p.X, p.Y, p.Z); }

        static void BeforeWake(EntityAlive __instance, out bool __state) { __state = __instance != null && __instance.IsSleeping; }

        static void AfterWake(EntityAlive __instance, bool __state)
        {
            try
            {
                if (waking || !__state || __instance.IsSleeping || __instance.entityId == Hush) return;
                SlotKey slot;
                if (!Poi.Registry.SlotOf(__instance.entityId, out slot)) return;
                if (planner.WokenByAlarm(__instance.entityId)) return;
                Raise(AlarmSource.BirdWoke, slot.Poi, __instance.getChestPosition(), __instance.entityId);
            }
            catch (Exception e) { Log.Warning(Tag + "wake alarm failed " + e); }
        }

        static void Blocks(List<BlockChangeInfo> _blocksToChange)
        {
            try
            {
                var w = GameManager.Instance.World;
                if (w == null || w.IsRemote() || _blocksToChange == null) return;
                foreach (var c in _blocksToChange)
                {
                    Vector3i pos;
                    if (c == null || !c.bChangeBlockValue || !c.blockValue.isair || !c.blockValueRef.TryGetBlockPos(out pos)) continue;
                    var old = w.GetBlock(pos.x, pos.y, pos.z).Block;
                    if (old == null || old.blockMaterial == null || !BlockKinds.IsGlass(old.blockMaterial.id)) continue;
                    PoiKey key;
                    if (PoiAt(pos.x, pos.z, out key)) Raise(AlarmSource.Glass, key, pos.ToVector3() + Vector3.one * .5f, -1);
                }
            }
            catch (Exception e) { Log.Warning(Tag + "glass alarm failed " + e); }
        }

        // Gun/explosion clip names are calibrated at runtime: the first distinct player clips are logged.
        static void Noise(Entity instigator, Vector3 position, string clipName)
        {
            try
            {
                if (!(instigator is EntityPlayer) || string.IsNullOrEmpty(clipName)) return;
                if (clips.Count < 30 && clips.Add(clipName)) Log.Out(Tag + "noise clip=" + clipName);
                var n = clipName.ToLowerInvariant();
                if (!(n.Contains("fire") || n.Contains("shot") || n.Contains("explo"))) return;
                PoiKey key;
                if (PoiAt((int)position.x, (int)position.z, out key, 24)) Raise(AlarmSource.Gunfire, key, position, -1);
            }
            catch (Exception e) { Log.Warning(Tag + "noise alarm failed " + e); }
        }

        // E6.5: a diving nature bird may call the birds of a POI within 24 m (same bounded planner, BirdWoke source).
        internal static void Call(EntityAlive bird)
        {
            try
            {
                PoiKey key;
                var p = bird.position;
                if (PoiAt((int)p.x, (int)p.z, out key, 24)) Raise(AlarmSource.BirdWoke, key, bird.getChestPosition(), bird.entityId);
            }
            catch (Exception e) { Log.Warning(Tag + "nature call failed " + e); }
        }

        static bool PoiAt(int x, int z, out PoiKey key, int margin = 0)
        {
            key = default(PoiKey);
            var d = GameManager.Instance.GetDynamicPrefabDecorator();
            var p = d == null ? null : margin > 0 ? d.GetPrefabFromWorldPosInsideWithOffset(x, z, margin) : d.GetPrefabFromWorldPos(x, z);
            if (p == null || Poi.Registry.Find(Poi.Key(p)) == null) return false;
            key = Poi.Key(p);
            return true;
        }

        static void Raise(AlarmSource source, PoiKey poi, Vector3 at, int sourceBird)
        {
            var w = GameManager.Instance.World;
            var birds = new List<AlarmBird>();
            foreach (var pair in Poi.Registry.Entities)
            {
                if (!pair.Value.Poi.Equals(poi)) continue;
                var e = w.GetEntity(pair.Key) as EntityAlive;
                if (e == null || e.IsDead()) continue;
                birds.Add(new AlarmBird { Id = pair.Key, Poi = poi, Position = P(e.getChestPosition()), Sleeping = e.IsSleeping });
            }
            var woken = planner.Plan(source, poi, P(at), sourceBird, Time.realtimeSinceStartupAsDouble, birds, Sight, Tuning.Default);
            if (woken.Count == 0) return;
            Log.Out(Tag + "alarm source=" + source + " poi=" + poi + " woken=" + string.Join(",", woken));
            waking = true;
            try
            {
                foreach (int id in woken)
                {
                    var e = w.GetEntity(id) as EntityAlive;
                    if (e == null) continue;
                    e.IsSleeperPassive = false;
                    e.ConditionalTriggerSleeperWakeUp();
                }
            }
            finally { waking = false; }
        }

        // A hit within 1 m of the target counts as clear (the bird's own perch edge).
        static bool Sight(P3 from, P3 to)
        {
            RaycastHit hit;
            var a = V(from); var b = V(to);
            if (!Physics.Linecast(a - Origin.position, b - Origin.position, out hit, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return true;
            return Vector3.Distance(hit.point + Origin.position, b) < 1f;
        }
    }
}
