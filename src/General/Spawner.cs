using System;
using System.Collections.Generic;
using HarmonyLib;
using HitchcocksBirds.Core;
using UnityEngine;

namespace HitchcocksBirds.General
{
    // E2.5: general POI sleeper spawn integration (opt-in HB_GENERAL=1, not with the E1 fixture).
    // - UpdateSpawn prefix: defers the whole vanilla spawn step of a volume until its POI scan is done,
    //   so no class is selected and nothing is created before a perch can be chosen. After
    //   SpawnDeferLimit the step runs anyway (bird at the original point, logged) – a Clear slot is
    //   never stranded and never becomes a humanoid.
    // - Spawn IL callback (SpawnIL): enemy class -> bird class, position -> allocated perch. Friendly
    //   and non-enemy classes are untouched.
    // - AddEnemyToWorld postfix: commits entity <-> slot only for the verified spawn index.
    // - EntityDied postfix: forgets the entity and releases its perch.
    internal static class Spawner
    {
        const string Tag = "[HB.E2.5] ";
        internal const string BirdName = "animalZombieVulture";
        internal const double SpawnDeferLimit = 30.0;
        const float ViewRange = 150f;

        static int birdClass = -1;
        static readonly Dictionary<SleeperVolume, double> deferredSince = new Dictionary<SleeperVolume, double>();
        static int tickFrame = -1;

        internal static bool Install(Harmony harmony)
        {
            try
            {
                var update = AccessTools.Method(typeof(SleeperVolume), "UpdateSpawn", new[] { typeof(World) });
                var added = AccessTools.Method(typeof(SleeperVolume), "AddEnemyToWorld");
                var died = AccessTools.Method(typeof(SleeperVolume), "EntityDied", new[] { typeof(EntityAlive) });
                if (update == null || added == null || died == null) throw new MissingMethodException("SleeperVolume");
                harmony.Patch(SpawnIL.Target(), transpiler: new HarmonyMethod(typeof(Spawner), nameof(Rewrite)));
                harmony.Patch(update, prefix: new HarmonyMethod(typeof(Spawner), nameof(BeforeUpdate)));
                harmony.Patch(added, postfix: new HarmonyMethod(typeof(Spawner), nameof(Added)));
                harmony.Patch(died, postfix: new HarmonyMethod(typeof(Spawner), nameof(Died)));
                Log.Out(Tag + "ready bird=" + BirdName);
                return true;
            }
            catch (Exception e)
            {
                Log.Error(Tag + "unsupported build, general spawn disabled: " + e.GetType().Name + " " + e.Message);
                return false;
            }
        }

        // Entity classes load after InitMod: resolve and validate on first use. Missing class = feature off.
        static bool Bird()
        {
            if (birdClass >= 0) return true;
            if (birdClass == -2 || EntityClass.list == null || EntityClass.list.Count == 0) return false;
            int id = EntityClass.FromString(BirdName);
            EntityClass bird;
            if (!EntityClass.list.TryGetValue(id, out bird) || bird.classname != typeof(EntityVulture))
            {
                birdClass = -2;
                Log.Error(Tag + "bird class " + BirdName + " missing, general spawn off");
                return false;
            }
            birdClass = id;
            return true;
        }

        static IEnumerable<CodeInstruction> Rewrite(IEnumerable<CodeInstruction> instructions)
        {
            return SpawnIL.Insert(instructions, AccessTools.Method(typeof(Spawner), nameof(Choose)));
        }

        static double Now() { return Time.realtimeSinceStartupAsDouble; }

        static bool Applies(SleeperVolume v, World world)
        {
            return Bird() && v != null && v.prefabInstance != null && world != null && !world.IsRemote() &&
                   ReferenceEquals(world, GameManager.Instance.World);
        }

        static bool BeforeUpdate(SleeperVolume __instance, World __0)
        {
            var v = __instance;
            try
            {
                if (!Applies(v, __0)) return true;
                double now = Now();
                Persist.EnsureLoaded(now);
                if (Time.frameCount != tickFrame) { tickFrame = Time.frameCount; Perches.Tick(); Persist.Tick(now); }
                if (Perches.Get(__0, v.prefabInstance, now) != null) { deferredSince.Remove(v); return true; }
                double since;
                if (!deferredSince.TryGetValue(v, out since))
                {
                    deferredSince[v] = since = now;
                    Log.Out(Tag + "defer poi=" + Poi.Key(v.prefabInstance) + " reason=scan");
                }
                if (now - since < SpawnDeferLimit) return false;
                Log.Warning(Tag + "defer limit poi=" + Poi.Key(v.prefabInstance) + " – spawning without perch scan");
                return true;
            }
            catch (Exception e)
            {
                Log.Warning(Tag + "defer failed " + e.GetType().Name);
                return true;
            }
        }

        static int Choose(int original, SleeperVolume v, World world, int index, ref Vector3 position)
        {
            try
            {
                if (!Applies(v, world)) return original;
                EntityClass selected;
                if (!EntityClass.list.TryGetValue(original, out selected) || !selected.bIsEnemyEntity) return original;
                PoiKey key;
                int volume;
                if (!Poi.Volume(v, out key, out volume) || index < 0 || index >= v.spawnPointList.Count)
                    return Fallback(original, v, "scope");
                double now = Now();
                var poi = Poi.Registry.Get(key, now);
                var slot = poi.Slot(volume, index);
                var spot = v.spawnPointList[index].pos;
                var candidates = Perches.Get(world, v.prefabInstance, now);
                var cell = default(Cell);
                var result = candidates == null ? Allocation.NoSpace :
                    PerchAllocator.Allocate(poi, slot, new Cell(spot.x, spot.y, spot.z), candidates, c => Visible(world, c), out cell);
                if (result == Allocation.NoSpace)
                    return Fallback(original, v, candidates == null ? "scan" : "nospace");
                var state = poi.Slots[slot];
                int bird = Restored(state.Bird);
                state.BirdClass = bird;
                if (result != Allocation.Kept || state.Bird == null) Persist.MarkDirty();
                state.Bird = EntityClass.list[bird].entityClassName;
                position = Surface(cell);
                Log.Out(Tag + "replace slot=" + slot + " original=" + selected.entityClassName + " alloc=" + result +
                        " perch=" + cell + " bird=" + state.Bird);
                return bird;
            }
            catch (Exception e)
            {
                return Fallback(original, v, e.GetType().Name);
            }
        }

        // Same bird class after reload (E2.6); a missing or non-vulture class falls back to the default.
        static int Restored(string name)
        {
            if (string.IsNullOrEmpty(name)) return birdClass;
            int id = EntityClass.FromString(name);
            EntityClass c;
            return EntityClass.list.TryGetValue(id, out c) && c.classname == typeof(EntityVulture) ? id : birdClass;
        }

        // Last resort: still a bird (never the original humanoid), at the vanilla spawn point.
        static int Fallback(int original, SleeperVolume v, string reason)
        {
            Log.Warning(Tag + "fallback reason=" + reason + " original=" + original + " at=original-point");
            return birdClass >= 0 ? birdClass : original;
        }

        // Bird stands on the collider top inside the support cell (slabs, roof shapes).
        static Vector3 Surface(Cell c)
        {
            var top = new Vector3(c.X + .5f, c.Y + .9f, c.Z + .5f);
            RaycastHit hit;
            if (Physics.Raycast(top - Origin.position, Vector3.down, out hit, 1.8f, Physics.DefaultRaycastLayers,
                    QueryTriggerInteraction.Ignore))
                return hit.point + Origin.position + Vector3.up * .05f;
            return new Vector3(c.X + .5f, c.Y, c.Z + .5f);
        }

        // Conservative: a perch counts as visible unless world geometry hides it from every nearby player.
        static bool Visible(World world, Cell c)
        {
            var point = new Vector3(c.X + .5f, c.Y, c.Z + .5f);
            foreach (var player in world.Players.list)
            {
                if (player == null || player.IsDead()) continue;
                var head = player.getHeadPosition();
                if ((head - point).sqrMagnitude > ViewRange * ViewRange) continue;
                if (!EarlyBird.Hidden(world, head, point)) return true;
            }
            return false;
        }

        static void Added(SleeperVolume __instance, EntityAlive __1, int __2)
        {
            try
            {
                if (__1 == null || __1.entityClass != birdClass) return;
                PoiKey key;
                int volume;
                if (!Poi.Volume(__instance, out key, out volume)) return;
                var poi = Poi.Registry.Find(key);
                if (poi == null) return;
                var slot = poi.Slot(volume, __2);
                if (!poi.Slots.ContainsKey(slot)) return;
                Poi.Registry.Associate(__1.entityId, slot);
                Log.Out(Tag + "added id=" + __1.entityId + " slot=" + slot);
            }
            catch (Exception e) { Log.Warning(Tag + "added failed " + e.GetType().Name); }
        }

        static void Died(EntityAlive __0)
        {
            if (__0 == null) return;
            SlotKey slot;
            if (!Poi.Registry.SlotOf(__0.entityId, out slot)) return;
            Poi.Registry.Forget(__0.entityId);
            var poi = Poi.Registry.Find(slot.Poi);
            if (poi != null) PerchAllocator.Release(poi, slot);
            Persist.MarkDirty();
            Log.Out(Tag + "died id=" + __0.entityId + " slot=" + slot);
        }
    }
}
