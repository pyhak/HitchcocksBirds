using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace HitchcocksBirds.General
{
    // Alpha (WORK.md 20.12.2026, wandering zombies): logging only, no behaviour change.
    //  - every non-bird enemy added to the world: "[HB.SRC] enemy new|save class=… route=… source=… at=…"
    //    route = the vanilla creation route on the stack (same call sites as Sources), or "async:<spawnerSource>"
    //    for chunk-async creation (biome spawns and entities loaded from the save); save = id seen in Chunk.OnLoad;
    //  - a per-minute count line "[HB.SRC] minute new:Biome:zombieJoe=2 …" that is never dropped;
    //  - one in-game tooltip per world with the active profile, so a tester sees which cfg runs.
    internal sealed class Census : MonoBehaviour
    {
        const string Tag = "[HB.SRC] ";
        const int LinesPerMinute = 30;

        static readonly KeyValuePair<string, string>[] Routes =
        {
            new KeyValuePair<string, string>("SpawnManagerBiomes:SpawnUpdate", "Biome"),
            new KeyValuePair<string, string>("EntitySpawner:SpawnManually", "Territorial"),
            new KeyValuePair<string, string>("AIWanderingHordeSpawner:UpdateSpawn", "WanderingHorde"),
            new KeyValuePair<string, string>("AIHordeSpawner:Tick", "ScoutHorde"),
            new KeyValuePair<string, string>("AIDirectorBloodMoonParty:SpawnZombie", "BloodMoon"),
            new KeyValuePair<string, string>("QuestActionSpawnEnemy:SpawnQuestEntity", "QuestEvent"),
            new KeyValuePair<string, string>("QuestActionSpawnGSEnemy:SpawnQuestEntity", "QuestEvent"),
            new KeyValuePair<string, string>("ActionBaseSpawn:SpawnEntity", "GameEvent"),
            new KeyValuePair<string, string>("BlockSpawnEntity:UpdateTick", "SpawnBlock"),
            new KeyValuePair<string, string>("SleeperVolume:AddEnemyToWorld", "PoiSleeper"),
            new KeyValuePair<string, string>("Prefab:CopyEntitiesIntoWorld", "PrefabEntities"),
            new KeyValuePair<string, string>("ConsoleCmdSpawnEntity:Execute", "Debug"),
            new KeyValuePair<string, string>("ConsoleCmdSpawnEntityAt:Execute", "Debug"),
            new KeyValuePair<string, string>("XUiC_SpawnMenu:Spawn", "Debug"),
            new KeyValuePair<string, string>("Chunk:OnLoad", "Save"),
        };
        static readonly Dictionary<MethodBase, string> routeOf = new Dictionary<MethodBase, string>();

        [ThreadStatic] static Stack<string> scope;
        static readonly HashSet<int> savedIds = new HashSet<int>();
        static readonly object savedLock = new object();
        static readonly Dictionary<string, int> counts = new Dictionary<string, int>();
        static int lines;
        static float minuteStart = -1;
        static string shownFor;
        static float spawnedAt = -1;

        internal static void Install(Harmony harmony)
        {
            int n = 0;
            foreach (var r in Routes)
            {
                var m = AccessTools.Method(r.Key);
                if (m == null) { Log.Warning(Tag + "route method missing " + r.Key); continue; }
                routeOf[m] = r.Value;
                harmony.Patch(m, prefix: new HarmonyMethod(typeof(Census), nameof(Enter)),
                    finalizer: new HarmonyMethod(typeof(Census), nameof(Leave)));
                n++;
            }
            var async = AccessTools.Method(typeof(Chunk), "SpawnEntityAsync");
            if (async == null) throw new MissingMethodException("Chunk.SpawnEntityAsync");
            harmony.Patch(async, prefix: new HarmonyMethod(typeof(Census), nameof(Async)));
            harmony.Patch(AccessTools.Method(typeof(World), "SpawnEntityInWorld"),
                postfix: new HarmonyMethod(typeof(Census), nameof(Added)));
            var go = new GameObject("HB.Census");
            DontDestroyOnLoad(go);
            go.AddComponent<Census>();
            Log.Out(Tag + "ready routes=" + n);
        }

        static void Enter(MethodBase __originalMethod)
        {
            string r;
            if (!routeOf.TryGetValue(__originalMethod, out r)) r = "?";
            (scope ?? (scope = new Stack<string>())).Push(r);
        }

        static Exception Leave(Exception __exception)
        {
            if (scope != null && scope.Count > 0) scope.Pop();
            return __exception;
        }

        // Not consumed: Nature reads it in its own postfix of the same call.
        internal static bool FromSave(int id) { lock (savedLock) return savedIds.Contains(id); }

        internal static void ClearWorld() { lock (savedLock) savedIds.Clear(); }

        static string Route() { return scope != null && scope.Count > 0 ? scope.Peek() : null; }

        static void Async(EntityCreationData _ecd)
        {
            try
            {
                if (_ecd == null || Route() != "Save") return;
                lock (savedLock) savedIds.Add(_ecd.id);
            }
            catch (Exception) { }
        }

        static void Added(Entity _entity)
        {
            try
            {
                var e = _entity as EntityAlive;
                if (e == null || e is EntityVulture || e is EntityPlayer || !(e is EntityEnemy)) return;
                bool saved;
                lock (savedLock) saved = savedIds.Contains(e.entityId);
                var route = Route() ?? "async:" + e.GetSpawnerSource();
                var cls = EntityClass.list.ContainsKey(e.entityClass) ? EntityClass.list[e.entityClass].entityClassName : "?";
                Count((saved ? "save:" : "new:") + route + ":" + cls);
                if (!Budget()) return;
                var p = e.position;
                Log.Out(Tag + "enemy " + (saved ? "save" : "new") + " id=" + e.entityId + " class=" + cls +
                        " humanoid=" + (e is EntityZombie && cls.StartsWith("zombie", StringComparison.Ordinal)) +
                        " route=" + route + " source=" + e.GetSpawnerSource() +
                        " at=(" + Mathf.RoundToInt(p.x) + "," + Mathf.RoundToInt(p.y) + "," + Mathf.RoundToInt(p.z) + ")");
            }
            catch (Exception ex) { Log.Warning(Tag + "census failed " + ex.Message); }
        }

        static void Count(string key)
        {
            int n;
            counts.TryGetValue(key, out n);
            counts[key] = n + 1;
        }

        static bool Budget() { return lines++ < LinesPerMinute; }

        void Update()
        {
            float now = Time.realtimeSinceStartup;
            if (minuteStart < 0) minuteStart = now;
            if (now - minuteStart >= 60f)
            {
                if (counts.Count > 0)
                {
                    var keys = new List<string>(counts.Keys);
                    keys.Sort(StringComparer.Ordinal);
                    var sb = new System.Text.StringBuilder(Tag + "minute");
                    foreach (var k in keys) sb.Append(' ').Append(k).Append('=').Append(counts[k]);
                    Log.Out(sb.ToString());
                }
                counts.Clear();
                lines = 0;
                minuteStart = now;
            }
            ShowProfile();
        }

        void ShowProfile()
        {
            var gm = GameManager.Instance;
            var w = gm != null ? gm.World : null;
            var p = w != null ? w.GetPrimaryPlayer() : null;
            if (p == null || !p.Spawned) { spawnedAt = -1; return; }
            // 20 s after spawn: vanilla's own first tooltips (e.g. the starter note) would replace ours.
            if (spawnedAt < 0) spawnedAt = Time.realtimeSinceStartup;
            if (Time.realtimeSinceStartup - spawnedAt < 20f) return;
            var key = gm.GetDynamicPrefabDecorator() != null ? w.Seed + ":" + GamePrefs.GetString(EnumGamePrefs.GameName) : null;
            if (key == null || key == shownFor) return;
            shownFor = key;
            var s = Config.Current;
            var text = "Hitchcock's Birds: profile " + s.Profile + " (" + s.Summary().Split(new[] { "modules=" }, StringSplitOptions.None)[1].Split(' ')[0] + ")";
            try { GameManager.ShowTooltip(p, text, false, false, 12f); }
            catch (Exception e) { Log.Warning(Tag + "tooltip failed " + e.Message); }
            Log.Out(Tag + "shown " + text);
        }
    }
}
