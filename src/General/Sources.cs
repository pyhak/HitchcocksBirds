using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using HitchcocksBirds.Core;

namespace HitchcocksBirds.General
{
    // E5.3 (opt-in HB_SOURCES=1, general path): apply Core.SourceMatrix per vanilla route before creation.
    //  - route scope: prefix/finalizer on each route method (E5.1 call sites) pushes/pops the route;
    //  - Convert: prefix on EntityFactory.CreateEntity(int _et, ...) swaps the class to the tier bird;
    //  - Suppress (biome undead): postfix on EntityGroups.GetRandomFromGroup returns 0, vanilla's own
    //    "none" path (SpawnUpdate then calls DecMaxCount and spawns nothing).
    // POI sleepers stay with Spawner (perches); debug/other routes are never in scope.
    internal static class Sources
    {
        const string Tag = "[HB.E5.3] ";
        internal static bool Enabled { get { return Config.Current.NeedRoutes; } }

        // E7.1: Blood Moon may be enabled alone; every other route needs `sources`.
        static bool RouteOn(SpawnRoute r) { return r == SpawnRoute.BloodMoon ? Config.Current.UseBloodMoon : Config.Current.UseSources; }
        struct RouteFrame { internal SpawnRoute Route; internal AIDirectorBloodMoonParty Party; }
        [ThreadStatic] static Stack<RouteFrame> scope;
        static readonly Dictionary<string, int> counts = new Dictionary<string, int>();
        static double nextSummary;

        static readonly KeyValuePair<string, SpawnRoute>[] Routes =
        {
            new KeyValuePair<string, SpawnRoute>("SpawnManagerBiomes:SpawnUpdate", SpawnRoute.Biome),
            new KeyValuePair<string, SpawnRoute>("EntitySpawner:SpawnManually", SpawnRoute.Territorial),
            new KeyValuePair<string, SpawnRoute>("AIWanderingHordeSpawner:UpdateSpawn", SpawnRoute.WanderingHorde),
            new KeyValuePair<string, SpawnRoute>("AIHordeSpawner:Tick", SpawnRoute.ScoutHorde),
            new KeyValuePair<string, SpawnRoute>("AIDirectorBloodMoonParty:SpawnZombie", SpawnRoute.BloodMoon),
            new KeyValuePair<string, SpawnRoute>("QuestActionSpawnEnemy:SpawnQuestEntity", SpawnRoute.QuestEvent),
            new KeyValuePair<string, SpawnRoute>("QuestActionSpawnGSEnemy:SpawnQuestEntity", SpawnRoute.QuestEvent),
            new KeyValuePair<string, SpawnRoute>("ActionBaseSpawn:SpawnEntity", SpawnRoute.GameEvent),
            new KeyValuePair<string, SpawnRoute>("BlockSpawnEntity:UpdateTick", SpawnRoute.SpawnBlock),
        };

        internal static void Install(Harmony harmony)
        {
            if (!Enabled) return;
            foreach (var r in Routes)
            {
                var m = AccessTools.Method(r.Key);
                if (m == null) throw new MissingMethodException(r.Key);
                var enter = new HarmonyMethod(typeof(Sources).GetMethod("Enter" + r.Value, BindingFlags.Static | BindingFlags.NonPublic));
                harmony.Patch(m, prefix: enter, finalizer: new HarmonyMethod(typeof(Sources), nameof(Leave)));
            }
            int creators = 0;
            foreach (var m in typeof(EntityFactory).GetMethods(BindingFlags.Static | BindingFlags.Public))
            {
                var p = m.GetParameters();
                if (m.Name != "CreateEntity" || p.Length == 0 || p[0].ParameterType != typeof(int) || p[0].Name != "_et") continue;
                harmony.Patch(m, prefix: new HarmonyMethod(typeof(Sources), nameof(Creating)));
                creators++;
            }
            if (creators == 0) throw new MissingMethodException("EntityFactory.CreateEntity(int _et, ...)");
            foreach (var m in typeof(EntityFactory).GetMethods(BindingFlags.Static | BindingFlags.Public))
            {
                var p = m.GetParameters();
                if (m.Name == "CreateEntity" && p.Length > 0 && p[0].ParameterType == typeof(int) && p[0].Name == "_et")
                    harmony.Patch(m, postfix: new HarmonyMethod(typeof(Sources), nameof(Created)));
            }
            harmony.Patch(AccessTools.Method(typeof(EntityGroups), "GetRandomFromGroup"),
                postfix: new HarmonyMethod(typeof(Sources), nameof(Picked)));
            Log.Out(Tag + "ready routes=" + Routes.Length + " creators=" + creators);
            if (Config.Current.UseSources) Nature.Install(harmony);
        }

        static void Push(SpawnRoute r, AIDirectorBloodMoonParty party = null)
        {
            (scope ?? (scope = new Stack<RouteFrame>())).Push(new RouteFrame { Route = r, Party = party });
        }
        static void EnterBiome() { Push(SpawnRoute.Biome); }
        static void EnterTerritorial() { Push(SpawnRoute.Territorial); }
        static void EnterWanderingHorde() { Push(SpawnRoute.WanderingHorde); }
        static void EnterScoutHorde() { Push(SpawnRoute.ScoutHorde); }
        static void EnterBloodMoon(AIDirectorBloodMoonParty __instance) { Push(SpawnRoute.BloodMoon, __instance); }
        static void EnterQuestEvent() { Push(SpawnRoute.QuestEvent); }
        static void EnterGameEvent() { Push(SpawnRoute.GameEvent); }
        static void EnterSpawnBlock() { Push(SpawnRoute.SpawnBlock); }

        static Exception Leave(Exception __exception)
        {
            if (scope != null && scope.Count > 0) scope.Pop();
            return __exception;
        }

        static bool Current(out SpawnRoute route)
        {
            route = SpawnRoute.Other;
            if (scope == null || scope.Count == 0) return false;
            route = scope.Peek().Route;
            return true;
        }

        internal static ClassInfo Info(EntityClass ec)
        {
            var t = ec.classname;
            bool vulture = t == typeof(EntityVulture);
            bool undead = vulture || typeof(EntityZombie).IsAssignableFrom(t) ||
                          ec.entityClassName.StartsWith("animalZombie", StringComparison.Ordinal) ||
                          ec.entityClassName.StartsWith("zombie", StringComparison.Ordinal);
            bool npc = typeof(EntityNPC).IsAssignableFrom(t) || typeof(EntityPlayer).IsAssignableFrom(t);
            return new ClassInfo { Enemy = ec.bIsEnemyEntity, Undead = undead, Vulture = vulture, Npc = npc };
        }

        // byBird: Blood Moon composition per bird class (summary only).
        static void Count(SpawnRoute route, SpawnAction action, string from, string to, bool byBird = false)
        {
            string key = route + " " + action + (byBird ? " " + to : "");
            int n;
            counts.TryGetValue(key, out n);
            counts[key] = ++n;
            if (n <= 5 && !byBird) Log.Out(Tag + key.ToLowerInvariant() + " class=" + from + (to != null ? " bird=" + to : ""));
            double now = UnityEngine.Time.realtimeSinceStartupAsDouble;
            if (now < nextSummary) return;
            nextSummary = now + 60;
            var parts = new List<string>();
            foreach (var pair in counts) parts.Add(pair.Key.Replace(' ', ':') + "=" + pair.Value);
            Log.Out(Tag + "summary " + string.Join(" ", parts.ToArray()));
        }

        static void Creating(ref int _et)
        {
            try
            {
                SpawnRoute route;
                EntityClass ec;
                if (!Current(out route) || !RouteOn(route) || !EntityClass.list.TryGetValue(_et, out ec)) return;
                var action = SourceMatrix.Decide(route, Info(ec));
                if (action != SpawnAction.Convert) return;
                var name = Tiers.Choose(null, ec.entityClassName, Spawner.IsBird);
                if (name == null) { Log.Warning(Tag + "no bird class for " + ec.entityClassName); return; }
                if (route == SpawnRoute.BloodMoon)
                {
                    try { name = BloodMoonRaid.Select(scope.Peek().Party, name); }
                    catch (Exception ex) { Log.Warning(Tag + "giant skipped: " + ex.Message); }
                }
                _et = EntityClass.FromString(name);
                LootProfile.Expect(_et, ec.entityClassName);
                Count(route, action, ec.entityClassName, name);
                if (route == SpawnRoute.BloodMoon) Count(route, action, ec.entityClassName, name, true);
            }
            catch (Exception e) { Log.Warning(Tag + "convert failed " + e); }
        }

        // Remember quest and wave birds selected by the native routes, including original vultures.
        internal static readonly HashSet<int> QuestBirds = new HashSet<int>();
        internal static readonly HashSet<int> BloodMoonBirds = new HashSet<int>();
        // R4: converted native wandering/scout horde birds (a custom wave waits while any is alive).
        internal static readonly HashSet<int> NativeWaveBirds = new HashSet<int>();

        internal static int NativeAlive(World w)
        {
            NativeWaveBirds.RemoveWhere(id => { var e = w.GetEntity(id) as EntityAlive; return e == null || e.IsDead(); });
            return NativeWaveBirds.Count;
        }

        static void Created(Entity __result)
        {
            SpawnRoute route;
            if (!(__result is EntityVulture) || !Current(out route) || !RouteOn(route)) return;
            if (route == SpawnRoute.QuestEvent) QuestBirds.Add(__result.entityId);
            if (route == SpawnRoute.BloodMoon)
            {
                BloodMoonBirds.Add(__result.entityId);
                BloodMoonRaid.Created(scope.Peek().Party, __result);
            }
            if (route == SpawnRoute.WanderingHorde || route == SpawnRoute.ScoutHorde) NativeWaveBirds.Add(__result.entityId);
        }

        // Biome spawns create asynchronously (Chunk.SpawnEntityAsync), outside the route scope, so the class is
        // swapped where SpawnManagerBiomes picks it. E6.5: Convert -> a bird class (placed by Nature when added);
        // Suppress -> vanilla's own "none" (0).
        static void Picked(ref int __result)
        {
            try
            {
                SpawnRoute route;
                EntityClass ec;
                if (__result == 0 || !Current(out route) || route != SpawnRoute.Biome || !RouteOn(route) ||
                    !EntityClass.list.TryGetValue(__result, out ec)) return;
                var action = SourceMatrix.Decide(route, Info(ec));
                if (action == SpawnAction.Suppress)
                {
                    Count(route, action, ec.entityClassName, null);
                    __result = 0;
                    return;
                }
                if (action != SpawnAction.Convert) return;
                var name = Tiers.Choose(null, ec.entityClassName, Spawner.IsBird);
                if (name == null) { Count(route, SpawnAction.Suppress, ec.entityClassName, null); __result = 0; return; }
                __result = EntityClass.FromString(name);
                LootProfile.Expect(__result, ec.entityClassName);
                Count(route, action, ec.entityClassName, name);
            }
            catch (Exception e) { Log.Warning(Tag + "biome pick failed " + e); }
        }
    }
}
