using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace HitchcocksBirds
{
    public sealed class Diagnostics : IModApi
    {
        const string Prefix = "[HB.E1a] ";
        static readonly Type Volume = typeof(SleeperVolume);
        static readonly Type Alive = typeof(EntityAlive);
        static readonly Type Player = typeof(EntityPlayer);
        static readonly Type W = typeof(World);
        static readonly Type Int = typeof(int);
        static readonly Type Vec = typeof(Vector3);
        static readonly HashSet<string> Failed = new HashSet<string>();
        static readonly Dictionary<SleeperVolume, string> TouchState = new Dictionary<SleeperVolume, string>();
        static readonly Dictionary<EntityAlive, Bird> Tracked = new Dictionary<EntityAlive, Bird>();
        static readonly Dictionary<int, string> Views = new Dictionary<int, string>();
        static readonly List<EntityAlive> Removed = new List<EntityAlive>();
        static World world;
        static int nextFrame;
        static int hooks;
        static Harmony harmony;

        internal const string OldId = "HitchcocksBirdsDiagnostics";

        public void InitMod(Mod mod)
        {
            // The pre-alpha folder used the ID HitchcocksBirdsDiagnostics. Both loaded = two sets of patches on
            // the same methods: refuse to start and say which folder to delete.
            if (ModManager.ModLoaded(OldId))
            {
                Log.Error("[HB] old copy " + OldId + " is also installed – Hitchcock's Birds stays off. Delete Mods/" + OldId + " and restart.");
                return;
            }
            General.Config.Load(mod != null ? mod.Path : null);
            General.Perf.Start(Environment.GetEnvironmentVariable("HB_PERF") == "1");
            if (General.Config.Current.Enabled) General.Poi.Install(new Harmony("pyhak.hitchcocksbirds.general"));
            if (General.Config.Current.Enabled) Kada.KadaMod.Install(mod != null ? mod.Path : null);
            if (Environment.GetEnvironmentVariable("HB_E1A") != "1")
            {
                Log.Out(Prefix + "disabled");
                return;
            }
            harmony = new Harmony("pyhak.hitchcocksbirds.e1a");
            Hook(typeof(EntityPlayerLocal), "LateUpdate", "View");
            Hook(Volume, "Touch", "Touched", W, Player, typeof(bool), typeof(SleeperVolume.ETriggerType));
            Hook(Volume, "UpdatePlayerTouched", "Stage", W, Player);
            Hook(Volume, "Spawn", "Spawned", W, Int, Int, typeof(BlockSleeper));
            Hook(Volume, "AddEnemyToWorld", "Added", W, Alive, Int, Vec, Vec, Int);
            Hook(Volume, "EntityDied", "Death", Alive);
            Hook(Volume, "ClearedUpdate", "Clear", W);
            Hook(Volume, "Reset", "ResetArea");
            Hook(Alive, "SetSleeperActive", "State");
            Hook(Alive, "ConditionalTriggerSleeperWakeUp", "State");
            Hook(Alive, "SetAttackTarget", "State", Alive, Int);
            Hook(Alive, "OnUpdateLive", "State");
            Log.Out(Prefix + "ready hooks=" + hooks + "/12");
            if (hooks == 12)
            {
                SingleBird.Install();
                RecoveryDiagnostics.Install();
                QuestTrial.Install();
                HoldTest.Install();
                FlockKeep.Install();
            }
        }

        static void Hook(Type owner, string name, string observer, params Type[] args)
        {
            try
            {
                var method = owner.GetMethod(name, BindingFlags.Instance | BindingFlags.Public |
                    BindingFlags.DeclaredOnly, null, args, null);
                if (method == null || method.IsGenericMethod || method.ReturnType != (name == "Spawn" ? typeof(bool) : typeof(void)))
                    throw new MissingMethodException();
                var parameters = method.GetParameters();
                for (int i = 0; i < args.Length; i++)
                    if (parameters[i].ParameterType != args[i]) throw new MissingMethodException();
                var callback = typeof(Diagnostics).GetMethod(observer, BindingFlags.Static | BindingFlags.NonPublic);
                var before = observer == "Added" ? new HarmonyMethod(typeof(Diagnostics).GetMethod(
                    "Adding", BindingFlags.Static | BindingFlags.NonPublic)) : null;
                harmony.Patch(method, prefix: before, postfix: new HarmonyMethod(callback));
                hooks++;
            }
            catch (Exception ex) { Skip(name, ex); }
        }

        static void Skip(string name, Exception ex)
        {
            if (Failed.Add(name)) Log.Out(Prefix + "skip=" + name + " reason=" + ex.GetType().Name);
        }

        static void Emit(string side, string data)
        {
            Log.Out(Prefix + "frame=" + Time.frameCount + " ms=" +
                (long)(Time.realtimeSinceStartupAsDouble * 1000) + " side=" + side + " " + data);
        }

        static string XYZ(Vector3 v)
        {
            return string.Format(CultureInfo.InvariantCulture, "{0:F2},{1:F2},{2:F2}", v.x, v.y, v.z);
        }

        // Pregen06k01. Other copies of the same prefab are deliberately excluded.
        internal static int Area(PrefabInstance p)
        {
            if (p == null || p.prefab == null || GamePrefs.GetString(EnumGamePrefs.GameWorld) != "Pregen06k01") return -1;
            var b = p.boundingBoxPosition;
            if (b.x == 228 && b.z == -892 && p.rotation == 0 && p.prefab.PrefabName == "house_burnt_01") return 2;
            if (b.x == -2317 && b.z == 2264 && p.rotation == 1 && p.prefab.PrefabName == "skyscraper_04") return 19;
            return -1;
        }

        static string Label(PrefabInstance p, int i)
        {
            return "poi=" + p.prefab.PrefabName + " instance=" + p.id + " area=" + i;
        }

        static string Match(SleeperVolume v)
        {
            if (GameManager.Instance == null || GameManager.Instance.World == null || GameManager.Instance.World.IsRemote()) return null;
            Bind(GameManager.Instance.World);
            var p = v.prefabInstance;
            int first = Area(p);
            if (first < 0) return null;
            var list = p.prefab.SleeperVolumeList;
            for (int i = first; i >= (first == 2 ? 1 : 19); i--)
            {
                var spec = list[i];
                var min = p.boundingBoxPosition + spec.startPos;
                if (!v.BoxMin.Equals(min) || !v.BoxMax.Equals(min + spec.size)) continue;
                string group = i == 19 ? "animalZombieVulture" : "GroupGenericZombie";
                if (v.groupId == (i == 19 ? 0 : 2) && v.groupName == group && spec.groupId == v.groupId)
                    return Label(p, i) + " group=" + group + "/" + v.groupId + " min=" + min + " max=" + v.BoxMax;
                Skip("group-" + i, new InvalidOperationException());
            }
            return null;
        }

        sealed class Surface
        {
            public Vector3 Point;
            public Collider Collider;
            public uint Block;
            public int Serial;
            public double Next;
            public bool Stable;
        }

        static readonly Dictionary<int, Surface> Surfaces = new Dictionary<int, Surface>();
        static int serial;

        static void Bind(World current)
        {
            if (ReferenceEquals(world, current)) return;
            world = current;
            Views.Clear();
            Surfaces.Clear();
            TouchState.Clear();
            Tracked.Clear();
            nextFrame = 0;
        }

        static void View(EntityPlayerLocal __instance)
        {
            try
            {
                var player = __instance;
                HoldTest.Frame(player);
                PerchSurvey.Frame(player);
                Flock.Watch();
                if (player.world == null || GameManager.Instance == null ||
                    !ReferenceEquals(player.world, GameManager.Instance.World)) return;
                Bind(player.world);
                if (Time.frameCount < nextFrame) return;
                nextFrame = Time.frameCount + 4;
                Sample(player, 228, -892, 42);
                RecoveryDiagnostics.Sample(player);
                Sample(player, -2317, 2264, 60);
                Removed.Clear();
                foreach (var pair in Tracked)
                {
                    var e = pair.Key;
                    if (e == null || !ReferenceEquals(world.GetEntity(e.entityId), e))
                    {
                        Emit("server", pair.Value.Label + " event=missing");
                        Removed.Add(e);
                    }
                    else Observe(e, pair.Value);
                }
                foreach (var e in Removed) Tracked.Remove(e);
                Removed.Clear();
            }
            catch (Exception ex) { Skip("view", ex); }
        }

        static void Sample(EntityPlayerLocal player, int x, int z, int size)
        {
            var pos = player.position;
            if (pos.x < x - 100 || pos.x > x + size + 100 ||
                pos.z < z - 100 || pos.z > z + size + 100)
            {
                Views.Remove(x);
                Surfaces.Remove(x);
                return;
            }
            var p = GameManager.Instance.GetDynamicPrefabDecorator().GetPrefabFromWorldPos(x, z);
            int i = Area(p);
            if (i < 0) { Surfaces.Remove(x); Views.Remove(x); Skip("instance-" + x, new InvalidOperationException()); return; }
            var b = p.boundingBoxPosition;
            var s = p.boundingBoxSize;
            float dx = pos.x - Mathf.Clamp(pos.x, b.x, b.x + s.x);
            float dz = pos.z - Mathf.Clamp(pos.z, b.z, b.z + s.z);
            float distance = Mathf.Sqrt(dx * dx + dz * dz);
            var spec = p.prefab.SleeperVolumeList[i];
            var min = b + spec.startPos;
            var max = min + spec.size;
            bool inside = pos.x >= min.x && pos.x < max.x && pos.z >= min.z &&
                pos.z < max.z && pos.y + .8f >= min.y && pos.y + .8f < max.y;
            Surface sample;
            if (!Surfaces.TryGetValue(x, out sample)) Surfaces[x] = sample = new Surface();
            double now = Time.realtimeSinceStartupAsDouble;
            if (now < sample.Next) return;
            if (now - sample.Next > 1) sample.Collider = null;
            sample.Next = now + .25;
            var top = new Vector3((min.x + max.x) * .5f, b.y + s.y + 2, (min.z + max.z) * .5f);
            string quality = Probe(sample, top, s.y + 2);
            string ray = "unknown";
            if (sample.Stable)
            {
                var head = player.getHeadPosition();
                bool ready = true;
                int steps = Mathf.Max(1, Mathf.CeilToInt(Vector3.Distance(head, sample.Point) / 8));
                for (int j = 0; j <= steps; j++)
                    if (!world.IsChunkAreaCollidersLoaded(Vector3.Lerp(head, sample.Point, (float)j / steps)))
                    { ready = false; break; }
                if (ready)
                    ray = Physics.Linecast(head - Origin.position, sample.Point - Origin.position,
                        Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ? "blocked" : "open";
            }
            string state = Mathf.CeilToInt(distance / 5) + ":" + inside + ":" + ray + ":" + quality + ":" + sample.Serial;
            string old;
            if (Views.TryGetValue(x, out old) && old == state) return;
            Views[x] = state;
            Emit("client", Label(p, i) + " event=view dXZ=" + distance.ToString("F2", CultureInfo.InvariantCulture)
                + " inside=" + inside + " ray=" + ray + " surface=" + quality +
                " probe=" + sample.Serial + " point=" + (sample.Stable ? XYZ(sample.Point) : "unknown") + " pos=" + XYZ(pos));
        }

        // A moving or unsupported first hit invalidates this sample, never see through it.
        static string Probe(Surface sample, Vector3 top, float depth)
        {
            sample.Stable = false;
            RaycastHit hit;
            if (world.IsChunkAreaCollidersLoaded(top) &&
                Physics.Raycast(top - Origin.position, Vector3.down, out hit, depth,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) &&
                hit.normal.y >= .7f && hit.collider != null && hit.collider.enabled &&
                hit.rigidbody == null && hit.collider.GetComponentInParent<Entity>() == null)
            {
                var contact = hit.point + Origin.position;
                var cell = contact - Vector3.up * .05f;
                var block = world.GetBlock(Mathf.FloorToInt(cell.x), Mathf.FloorToInt(cell.y), Mathf.FloorToInt(cell.z));
                var point = contact + Vector3.up * .25f;
                if (!block.isair && !Physics.CheckSphere(point - Origin.position, .1f,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                {
                    if (sample.Collider == hit.collider && sample.Block == block.rawData &&
                        (sample.Point - point).sqrMagnitude <= .0004f)
                    {
                        sample.Stable = true;
                        return "stable";
                    }
                    bool changed = sample.Serial != 0;
                    sample.Serial = ++serial;
                    sample.Point = point;
                    sample.Collider = hit.collider;
                    sample.Block = block.rawData;
                    return changed ? "changed" : "candidate";
                }
            }
            sample.Collider = null;
            sample.Serial = 0;
            return "unknown";
        }

        static void Touched(SleeperVolume __instance, EntityPlayer __1, bool __2)
        {
            try
            {
                var v = __instance;
                HoldTest.Touch(v);
                if (Area(v.prefabInstance) < 0) return;
                string state = __2 ? "activate" : "update";
                string last;
                if (TouchState.TryGetValue(v, out last) && last == state) return;
                var label = Match(v);
                if (label == null) return;
                TouchState[v] = state;
                Emit("server", label + " event=touch mode=" + state +
                    (__1 == null ? " player=none" : " player=" + __1.entityId + " pos=" + XYZ(__1.position)));
            }
            catch (Exception ex) { Skip("touch", ex); }
        }

        static void Stage(SleeperVolume __instance)
        {
            try
            {
                var v = __instance;
                var label = Match(v);
                if (label != null && v.isSpawning)
                    Emit("server", label + " event=stage gs=" + v.gameStage + " count=" + v.numSpawned);
            }
            catch (Exception ex) { Skip("stage", ex); }
        }

        static void Spawned(SleeperVolume __instance, int __1, int __2, bool __result)
        {
            try
            {
                var v = __instance;
                var label = Match(v);
                if (label == null) return;
                HoldTest.Selected(v, __2, __result, TouchState.ContainsKey(v));
                string ids = "";
                foreach (var id in v.pendingSpawnMap)
                    if (v.respawnMap.ContainsKey(id) && v.respawnMap[id].spawnPointIndex == __2)
                        ids += id + ",";
                Emit("server", label + " event=spawn index=" + __2 + " classId=" + __1 +
                    " accepted=" + __result + " pending=" + ids);
            }
            catch (Exception ex) { Skip("spawn", ex); }
        }

        sealed class Bird
        {
            public SleeperVolume Owner;
            public string Label;
            public string Last;
            public bool Adding;
        }

        static string Identity(SleeperVolume v, EntityAlive e, int index, string label)
        {
            int id = e.entityId;
            bool found = v.respawnMap.ContainsKey(id);
            int mapped = found ? v.respawnMap[id].spawnPointIndex : -1;
            return label + " index=" + index + " id=" + id +
                " class=" + EntityClass.list[e.entityClass].entityClassName +
                " mapIndex=" + (found ? mapped.ToString() : "unknown") +
                " map=" + (!found ? "missing" : mapped == index ? "match" : "mismatch");
        }

        static void Adding(SleeperVolume __instance, EntityAlive __1, int __2, Vector3 __3)
        {
            try
            {
                var label = Match(__instance);
                if (label == null || __1 == null || __1.isEntityRemote) return;
                var item = new Bird { Owner = __instance, Adding = true,
                    Label = Identity(__instance, __1, __2, label) + " requested=" + XYZ(__3) };
                Tracked[__1] = item;
                Observe(__1, item, "initial earlier=unknown");
            }
            catch (Exception ex) { Skip("adding", ex); }
        }

        static void Added(SleeperVolume __instance, EntityAlive __1, int __2, Vector3 __3)
        {
            try
            {
                Flock.Added(__instance, __1, __2);
                var label = Match(__instance);
                if (label == null || __1 == null || __1.isEntityRemote) return;
                Bird item;
                if (!Tracked.TryGetValue(__1, out item) || !ReferenceEquals(item.Owner, __instance))
                    Tracked[__1] = item = new Bird { Owner = __instance, Adding = true };
                item.Label = Identity(__instance, __1, __2, label) + " requested=" + XYZ(__3);
                Observe(__1, item, item.Last == null ? "added earlier=unknown" : "added");
                item.Adding = false;
                HoldTest.Added(__instance, __1, __2);
            }
            catch (Exception ex) { Skip("add", ex); }
        }

        static void State(EntityAlive __instance)
        {
            try
            {
                Bird item;
                if (Tracked.Count != 0 && Tracked.TryGetValue(__instance, out item)) Observe(__instance, item);
            }
            catch (Exception ex) { Skip("state", ex); }
        }

        static void Observe(EntityAlive e, Bird item, string milestone = null)
        {
            if (e == null) return;
            var vulture = e as EntityVulture;
            var target = e.attackTarget;
            var flight = vulture == null ? null : vulture.currentTarget;
            string state = " sleeper=" + e.IsSleeper + " passive=" + e.IsSleeperPassive +
                " sleeping=" + e.IsSleeping + " target=" + (target == null ? -1 : target.entityId) +
                " flightTarget=" + (flight == null ? -1 : flight.entityId);
            if (milestone == null && item.Last == state) return;
            string change = item.Last == null ? "unknown" : item.Last == state ? "no" : "yes";
            Emit("server", item.Label + " event=" + (milestone ?? "state") +
                " phase=" + (item.Adding ? "add" : "live") + " changed=" + change +
                state + " pos=" + XYZ(e.position));
            item.Last = state;
        }

        static void Death(SleeperVolume __instance, EntityAlive __0)
        {
            try
            {
                HoldTest.Death(__instance, __0);
                Bird item;
                if (Tracked.TryGetValue(__0, out item) && ReferenceEquals(item.Owner, __instance))
                {
                    Emit("server", item.Label + " event=death mapped=" + __instance.respawnMap.ContainsKey(__0.entityId)
                        + " pos=" + XYZ(__0.position) + " sleeper=" + __0.IsSleeper);
                    Tracked.Remove(__0);
                }
            }
            catch (Exception ex) { Skip("death", ex); }
        }

        static void Clear(SleeperVolume __instance)
        {
            try
            {
                if (!__instance.wasCleared) return;
                var label = Match(__instance);
                if (label != null) Emit("server", label + " event=cleared");
            }
            catch (Exception ex) { Skip("clear", ex); }
        }

        static void ResetArea(SleeperVolume __instance)
        {
            try
            {
                HoldTest.Reset(__instance);
                var label = Match(__instance);
                if (label == null) return;
                TouchState.Remove(__instance);
                Surfaces.Remove(__instance.prefabInstance.boundingBoxPosition.x);
                Views.Remove(__instance.prefabInstance.boundingBoxPosition.x);
                foreach (var e in new List<EntityAlive>(Tracked.Keys))
                    if (ReferenceEquals(Tracked[e].Owner, __instance)) Tracked.Remove(e);
                Emit("server", label + " event=reset");
            }
            catch (Exception ex) { Skip("reset", ex); }
        }
    }
}
