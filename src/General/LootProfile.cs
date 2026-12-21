using System;
using System.Collections.Generic;
using System.IO;
using HarmonyLib;
using HitchcocksBirds.Core;
using UnityEngine;

namespace HitchcocksBirds.General
{
    // E5.5: a converted bird drops (or does not drop) the vanilla loot bag of the enemy it replaced.
    // Vanilla rolls once at death (EntityAlive.dropItemOnDeath: lootDropProb through the killer's
    // LootDropProb effects, times LootContainer.LootBagChance) and Entity.DropBagServer (server only)
    // picks the bag class from EntityClass.lootDrops of the dying entity's class. Here only the inputs
    // change: the base probability and the bag table of the original class. No extra roll is added.
    // Host only: the profile map lives in the host's save folder (HitchcocksBirds-loot.txt).
    internal static class LootProfile
    {
        const string Tag = "[HB.E5.5] ";
        const double WriteInterval = 5.0;
        static readonly LootExpect expect = new LootExpect();
        static readonly Dictionary<int, string> profiles = new Dictionary<int, string>();
        static readonly object gate = new object();
        static string loadedScope;
        static bool dirty;
        static double lastWrite;
        static EntityClass dropClass;
        static readonly System.Reflection.FieldInfo dropsField = AccessTools.Field(typeof(EntityClass), "lootDrops");
        static EntityClass lentTo;
        static object lentSaved;
        static int logged;
        // Trial only (tools/trial.sh --loot-force): forced roll to see the bag class; never in a package.
        static readonly bool Force = Environment.GetEnvironmentVariable("HB_LOOT_FORCE") == "1";

        internal static void Install(Harmony harmony)
        {
            harmony.Patch(AccessTools.Method(typeof(EntityAlive), "dropItemOnDeath"),
                prefix: new HarmonyMethod(typeof(LootProfile), nameof(Dying)),
                finalizer: new HarmonyMethod(typeof(LootProfile), nameof(Died)));
            // The bird class has no bag table (lootDrops == null makes DropBagServer return), so the
            // original class's table is lent to it for the duration of this one vanilla call.
            harmony.Patch(AccessTools.Method(typeof(Entity), "DropBagServer"),
                prefix: new HarmonyMethod(typeof(LootProfile), nameof(Lend)),
                finalizer: new HarmonyMethod(typeof(LootProfile), nameof(Return)));
            harmony.Patch(AccessTools.Method(typeof(World), "SpawnEntityInWorld"),
                postfix: new HarmonyMethod(typeof(LootProfile), nameof(Added)));
            Log.Out(Tag + "ready");
        }

        static bool Host()
        {
            var w = GameManager.Instance != null ? GameManager.Instance.World : null;
            return w != null && !w.IsRemote();
        }

        // Called where a native enemy class is replaced by a bird class (before the entity exists).
        // A despawned bird is gone for good (a reset volume spawns new IDs with new profiles). Unloaded
        // birds keep their saved profile; dead ones were removed in Dying.
        internal static void Forget(int id, EnumRemoveEntityReason reason)
        {
            if (reason != EnumRemoveEntityReason.Despawned || !Host()) return;
            lock (gate) if (profiles.Remove(id)) dirty = true;
        }

        internal static void Expect(int birdClass, string original)
        {
            if (!Host()) return;
            lock (gate) expect.Add(birdClass, original, Time.realtimeSinceStartupAsDouble);
        }

        // Mod flocks and scouts have no 1:1 original: use vanilla's own gamestage spawner list
        // (WanderingHorde / ScoutGSList) to pick a representative class for the loot profile only.
        internal static void AssignFromGameStage(EntityAlive bird, string spawner, EntityPlayer player)
        {
            try
            {
                if (bird == null || !Host()) return;
                var def = GameStageDefinition.GetGameStage(spawner);
                if (def == null) return;
                int gs = player != null ? player.gameStage : 1;
                var stage = def.GetStage(gs);
                if (stage == null || stage.Count == 0) return;
                var group = stage.GetSpawnGroup(0);
                int last = 0;
                int cls = EntityGroups.GetRandomFromGroup(group.groupName, ref last, bird.rand);
                EntityClass ec;
                if (cls == 0 || !EntityClass.list.TryGetValue(cls, out ec)) return;
                Assign(bird.entityId, ec.entityClassName, spawner + ":" + group.groupName);
            }
            catch (Exception e) { Log.Warning(Tag + "gamestage profile failed " + e.Message); }
        }

        static void Assign(int id, string original, string why)
        {
            EnsureLoaded();
            lock (gate) { profiles[id] = original; dirty = true; }
            if (logged++ < 20) Log.Out(Tag + "profile id=" + id + " original=" + original + " via=" + why);
        }

        static void Added(Entity _entity)
        {
            try
            {
                var bag = _entity as EntityLootContainer;
                if (lentTo != null && bag != null && dropClass != null)
                {
                    string bagClass = EntityClass.list[bag.entityClass].entityClassName;
                    // Bird bag: same vanilla loot plus at most one antibiotic (see BirdBags).
                    string list = BirdBags.ListFor(bagClass);
                    if (list != null && string.IsNullOrEmpty(bag.OverrideLootList) && LootContainer.GetLootContainer(list, false) != null)
                        bag.OverrideLootList = list;
                    Log.Out(Tag + "bag original=" + dropClass.entityClassName + " bag=" + bagClass + " list=" + bag.GetLootList() +
                        " id=" + bag.entityId + " at=" + bag.position.ToString("0.0"));
                }
                var bird = _entity as EntityVulture;
                if (bird == null || !Host() || Census.FromSave(bird.entityId)) return;
                string original;
                lock (gate) original = expect.Take(bird.entityClass, Time.realtimeSinceStartupAsDouble);
                if (original != null) Assign(bird.entityId, original, "convert");
            }
            catch (Exception e) { Log.Warning(Tag + "assign failed " + e.Message); }
        }

        static void Dying(EntityAlive __instance)
        {
            dropClass = null;
            try
            {
                if (!(__instance is EntityVulture) || !Host()) return;
                EnsureLoaded();
                string original;
                lock (gate)
                {
                    if (!profiles.TryGetValue(__instance.entityId, out original)) return;
                    profiles.Remove(__instance.entityId);
                    dirty = true;
                }
                EntityClass oc;
                if (!EntityClass.list.TryGetValue(EntityClass.FromString(original), out oc))
                {
                    Log.Warning(Tag + "death id=" + __instance.entityId + " original=" + original + " missing – vulture profile kept");
                    return;
                }
                float prob = 0;
                oc.Properties.ParseFloat(EntityClass.PropLootDropProb, ref prob);
                if (oc.lootDrops == null || oc.lootDrops.Count == 0) prob = 0;
                __instance.lootDropProb = Force && prob > 0 ? 1000f : prob;
                dropClass = prob > 0 ? oc : null;
                Log.Out(Tag + "death id=" + __instance.entityId + " original=" + original + " baseProb=" + prob + (Force ? " forced=True" : ""));
            }
            catch (Exception e) { dropClass = null; Log.Warning(Tag + "death failed " + e.Message); }
        }

        static Exception Died(Exception __exception)
        {
            dropClass = null;
            return __exception;
        }

        static void Lend(Entity __instance)
        {
            lentTo = null;
            var oc = dropClass;
            EntityClass bird;
            if (oc == null || !(__instance is EntityVulture) || !EntityClass.list.TryGetValue(__instance.entityClass, out bird) ||
                ReferenceEquals(bird, oc)) return;
            lentSaved = dropsField.GetValue(bird);
            dropsField.SetValue(bird, dropsField.GetValue(oc));
            lentTo = bird;
        }

        static Exception Return(Exception __exception)
        {
            if (lentTo != null) { dropsField.SetValue(lentTo, lentSaved); lentTo = null; lentSaved = null; }
            return __exception;
        }

        // --- per-save file (host) ---

        static string PathFor()
        {
            try
            {
                var dir = GameIO.GetSaveGameDir();
                return string.IsNullOrEmpty(dir) || !Directory.Exists(dir) ? null : Path.Combine(dir, LootFile.FileName);
            }
            catch (Exception) { return null; }
        }

        static void EnsureLoaded()
        {
            var scope = Poi.WorldScope();
            lock (gate)
            {
                if (scope == loadedScope) return;
                loadedScope = scope;
                profiles.Clear();
                dirty = false;
            }
            var path = PathFor();
            if (path == null || !File.Exists(path)) { Log.Out(Tag + "load none"); return; }
            try
            {
                var map = LootFile.Parse(File.ReadAllLines(path));
                lock (gate) foreach (var p in map) profiles[p.Key] = p.Value;
                Log.Out(Tag + "load profiles=" + map.Count);
            }
            catch (Exception e) { Log.Warning(Tag + "load failed " + e.Message); }
        }

        internal static void Tick(double now)
        {
            if (dirty && now - lastWrite >= WriteInterval) Flush(now);
        }

        static void Flush(double now)
        {
            if (!dirty || loadedScope == null) return;   // loadedScope is only set on the host
            var path = PathFor();
            if (path == null) return;
            try
            {
                List<string> lines;
                lock (gate) { lines = LootFile.Write(profiles); dirty = false; }
                var tmp = path + ".tmp";
                File.WriteAllLines(tmp, lines.ToArray());
                if (File.Exists(path)) File.Replace(tmp, path, null); else File.Move(tmp, path);
                lastWrite = now;
            }
            catch (Exception e) { Log.Warning(Tag + "write failed " + e.Message); lastWrite = now; }
        }

        internal static void Unload(double now)
        {
            Flush(now);
            lock (gate) { profiles.Clear(); expect.Clear(); loadedScope = null; dirty = false; }
        }
    }
}
