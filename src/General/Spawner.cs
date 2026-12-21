using System;
using System.Collections.Generic;
using System.Reflection.Emit;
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

        static readonly ClassRef bird = new ClassRef(BirdName);
        static readonly Dictionary<SleeperVolume, double> deferredSince = new Dictionary<SleeperVolume, double>();
        static int tickFrame = -1;
        static readonly Dictionary<SleeperVolume, double> waitLogged = new Dictionary<SleeperVolume, double>();

        internal const string HarmonyId = "pyhak.hitchcocksbirds.general.spawn";

        // All or nothing: on any failure every patch of this Harmony id is removed again.
        internal static bool Install()
        {
            var harmony = new Harmony(HarmonyId);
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
                try { harmony.UnpatchSelf(); } catch (Exception u) { Log.Error(Tag + "unpatch failed " + u); }
                Log.Error(Tag + "unsupported build, general spawn disabled, patches removed: " + e);
                return false;
            }
        }

        internal static bool Active { get { return Bird(); } }

        internal static void ClearWorld() { deferredSince.Clear(); waitLogged.Clear(); deferPause.Clear(); }
        const double DeferPause = 5.0;
        static readonly Dictionary<SleeperVolume, double> deferPause = new Dictionary<SleeperVolume, double>();

        // Entity classes load after InitMod: resolve and validate on first use. Missing class = feature off.
        static bool Bird()
        {
            if (bird.Status == ClassRef.State.Valid) return true;
            if (bird.Status == ClassRef.State.Missing) return false;
            bool ok = bird.Resolve(() => EntityClass.list != null && EntityClass.list.Count > 0,
                EntityClass.FromString, id => { EntityClass c; return EntityClass.list.TryGetValue(id, out c) && c.classname == typeof(EntityVulture); });
            if (bird.Status == ClassRef.State.Missing) Log.Error(Tag + "bird class " + BirdName + " missing, general spawn off");
            else if (ok) Log.Out(Tag + "bird class " + BirdName + " id=" + bird.Id);
            return ok;
        }

        static IEnumerable<CodeInstruction> Rewrite(IEnumerable<CodeInstruction> instructions, ILGenerator il)
        {
            return SpawnIL.Insert(instructions, AccessTools.Method(typeof(Spawner), nameof(Choose)), il);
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
                FrameTick(now);
                double pause;
                if (deferPause.TryGetValue(v, out pause))
                {
                    if (now < pause) return false;   // R1: a deferred volume retries every DeferPause seconds
                    deferPause.Remove(v);
                }
                if (Perches.Get(__0, v.prefabInstance, now) != null) { deferredSince.Remove(v); return true; }
                double since;
                if (!deferredSince.TryGetValue(v, out since))
                {
                    deferredSince[v] = since = now;
                    Log.Out(Tag + "defer poi=" + Poi.Key(v.prefabInstance) + " reason=scan");
                }
                if (now - since < SpawnDeferLimit) return false;
                // R1: after the limit spawn only if an outside top surface exists; otherwise keep the vanilla
                // slot waiting (no interior bird, no lost slot) and say why once a minute.
                Cell outside;
                if (OutsideSpot(__0, v, out outside))
                {
                    Log.Warning(Tag + "defer limit poi=" + Poi.Key(v.prefabInstance) + " – scan not ready, birds go to outside top surfaces");
                    return true;
                }
                double said;
                if (!waitLogged.TryGetValue(v, out said) || now - said >= 60)
                {
                    waitLogged[v] = now;
                    Log.Warning(Tag + "defer waiting poi=" + Poi.Key(v.prefabInstance) + " – no scan and no loaded outside surface yet");
                }
                return false;
            }
            catch (Exception e)
            {
                Log.Warning(Tag + "defer failed " + e);
                return true;
            }
        }

        // Scan and persistence work, once per frame, from any server-side caller (UpdateSpawn deferral or
        // E3.2 early population, which waits for a ready scan before touching a volume).
        internal static void FrameTick(double now)
        {
            Persist.EnsureLoaded(now);
            if (Time.frameCount == tickFrame) return;
            tickFrame = Time.frameCount;
            Perches.Tick();
            Persist.Tick(now);
            LootProfile.Tick(now);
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
                    return Fallback(original, v, world, "scope", ref position);
                double now = Now();
                var poi = Poi.Registry.Get(key, now);
                var slot = poi.Slot(volume, index);
                var spot = v.spawnPointList[index].pos;
                var candidates = Perches.Get(world, v.prefabInstance, now);
                var cell = default(Cell);
                var result = candidates == null ? Allocation.NoSpace :
                    PerchAllocator.Allocate(poi, slot, new Cell(spot.x, spot.y, spot.z), candidates, c => Visible(world, c), out cell, Perches.Poles(key));
                string air = null;
                if (Force != null) result = Allocation.NoSpace;   // trial: exercise the R1 paths at runtime
                if (Force == "defer") return Fallback(original, v, world, "forced", ref position);
                if (result == Allocation.NoSpace)
                {
                    // R1: never the interior spawn point. Top surface of a loaded column at the volume.
                    air = candidates == null ? "scan" : "nospace";
                    if (!OutsideSpot(world, v, out cell)) return Fallback(original, v, world, air, ref position);
                    SlotState s0;
                    if (!poi.Slots.TryGetValue(slot, out s0)) poi.Slots[slot] = s0 = new SlotState();
                    s0.Perch = cell;
                }
                var state = poi.Slots[slot];
                var name = Tiers.Choose(state.Bird, selected.entityClassName, IsBird);
                int chosen = name == null ? bird.Id : EntityClass.FromString(name);
                state.BirdClass = chosen;
                LootProfile.Expect(chosen, selected.entityClassName);
                if (result != Allocation.Kept || state.Bird == null) Persist.MarkDirty();
                state.Bird = EntityClass.list[chosen].entityClassName;
                position = Surface(cell);
                Nature.Yield(world, cell, "poi-slot");   // alpha.4 P4: no shared perch with a nature bird
                if (result != Allocation.Kept && air == null) Arrive.Prepare(world, slot, cell, ref position);
                Log.Out(Tag + "replace slot=" + slot + " original=" + selected.entityClassName + " alloc=" +
                        (air == null ? result.ToString() : "Air reason=" + air) + " perch=" + cell + " bird=" + state.Bird);
                return chosen;
            }
            catch (Exception e)
            {
                Log.Warning(Tag + "choose failed " + e);
                return Fallback(original, v, world, e.GetType().Name, ref position);
            }
        }

        // E5.2: same bird after reload (E2.6); otherwise the original's tier (Core.Tiers). Only existing
        // EntityVulture classes qualify, so a missing mod XML degrades to vanilla birds.
        internal static bool IsBird(string name)
        {
            if (string.IsNullOrEmpty(name)) return false;
            EntityClass c;
            return EntityClass.list.TryGetValue(EntityClass.FromString(name), out c) && c.classname == typeof(EntityVulture);
        }

        // R1: loaded top surface over/next to the volume (Core.AirSpot); used when no perch is available.
        internal static bool OutsideSpot(World world, SleeperVolume v, out Cell stand)
        {
            var min = new Cell(v.BoxMin.x, v.BoxMin.y, v.BoxMin.z);
            var max = new Cell(v.BoxMax.x, v.BoxMax.y, v.BoxMax.z);
            return AirSpot.Find(new WorldVoxels(world), (x, z) => world.GetHeight(x, z), min, max, out stand);
        }

        internal static int Fallbacks, Defers;
        // Trial only (HB_FORCE_SPAWN=air|defer): never set by the shipped cfg.
        static readonly string Force = ForceMode();
        static string ForceMode()
        {
            var f = Environment.GetEnvironmentVariable("HB_FORCE_SPAWN");
            return f == "air" || f == "defer" ? f : null;
        }

        // Last resort (no POI context, exception, or no placeable outside cell). Never the humanoid and never
        // the interior point: a checked top of the spawn point's own column (Core.AirSpot.ColumnTop), then any
        // checked outside cell of the volume; if neither, SpawnIL.Defer: vanilla Spawn returns false, nothing
        // is created, the slot keeps its respawn-map entry and is tried again later (no lost/duplicate slot).
        static int Fallback(int original, SleeperVolume v, World world, string reason, ref Vector3 position)
        {
            if (!Bird())
            {
                Log.Error(Tag + "defer without bird class reason=" + reason + " original=" + original);
                Defers++;
                return SpawnIL.Defer;
            }
            try
            {
                if (Force == "defer") throw new InvalidOperationException("forced defer");
                int x = Mathf.FloorToInt(position.x), z = Mathf.FloorToInt(position.z);
                Cell c;
                var voxels = new WorldVoxels(world);
                if (AirSpot.ColumnTop(voxels, (cx, cz) => world.GetHeight(cx, cz), x, z, out c) || OutsideSpot(world, v, out c))
                {
                    position = Surface(c);
                    Fallbacks++;
                    Log.Warning(Tag + "fallback reason=" + reason + " original=" + original + " at=column-top " + c + " n=" + Fallbacks);
                    return bird.Id;
                }
            }
            catch (Exception e) { Log.Warning(Tag + "fallback position failed " + e.Message); }
            Defers++;
            if (v != null) deferPause[v] = Now() + DeferPause;
            if (Defers <= 3 || Defers % 100 == 0) Log.Warning(Tag + "defer spawn reason=" + reason + " original=" + original + " – no checked outside cell, slot kept n=" + Defers);
            return SpawnIL.Defer;
        }

        // Bird stands on the collider top inside the support cell (slabs, roof shapes).
        internal static Vector3 Surface(Cell c)
        {
            var top = new Vector3(c.X + .5f, c.Y + .9f, c.Z + .5f);
            RaycastHit hit;
            if (Physics.Raycast(top - Origin.position, Vector3.down, out hit, 1.8f, Physics.DefaultRaycastLayers,
                    QueryTriggerInteraction.Ignore))
                return hit.point + Origin.position + Vector3.up * .05f;
            return new Vector3(c.X + .5f, c.Y, c.Z + .5f);
        }

        // Conservative: a perch counts as visible unless world geometry hides it from every nearby player.
        internal static bool Visible(World world, Cell c)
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
                if (__1 == null) { Log.Warning(Tag + "added skip reason=no-entity"); return; }
                if (bird.Status != ClassRef.State.Valid) return; // general spawn not active yet
                PoiKey key;
                int volume;
                if (!Poi.Volume(__instance, out key, out volume)) { Log.Warning(Tag + "added skip reason=no-volume id=" + __1.entityId); return; }
                EntityClass ec;
                if (!EntityClass.list.TryGetValue(__1.entityClass, out ec)) { Log.Warning(Tag + "added skip reason=unknown-class id=" + __1.entityId); return; }
                if (ec.classname != typeof(EntityVulture))
                {
                    if (ec.bIsEnemyEntity)
                        Log.Warning(Tag + "violation humanoid id=" + __1.entityId + " class=" + ec.entityClassName + " poi=" + key);
                    return; // friendly/non-enemy: not ours
                }
                var poi = Poi.Registry.Find(key);
                var slot = poi != null ? poi.Slot(volume, __2) : default(SlotKey);
                if (poi == null || !poi.Slots.ContainsKey(slot))
                {
                    Log.Warning(Tag + "added skip reason=no-allocation id=" + __1.entityId + " poi=" + key + " volume=" + volume + " index=" + __2);
                    return;
                }
                int old;
                if (Poi.Registry.EntityOf(slot, out old) && old != __1.entityId)
                {
                    var prev = GameManager.Instance.World.GetEntity(old) as EntityAlive;
                    if (prev != null && !prev.IsDead())
                        Log.Warning(Tag + "violation duplicate slot=" + slot + " live=" + old + " new=" + __1.entityId);
                }
                Poi.Registry.Associate(__1.entityId, slot);
                Arrive.Added(__1, slot);
                Log.Out(Tag + "added id=" + __1.entityId + " slot=" + slot);
            }
            catch (Exception e) { Log.Warning(Tag + "added failed " + e); }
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
