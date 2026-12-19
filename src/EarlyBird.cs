using System;
using HarmonyLib;
using UnityEngine;

namespace HitchcocksBirds
{
    internal static class EarlyBird
    {
        const string Tag = "[HB.E1c.1] ";
        static double next;
        static World current;
        static SleeperVolume choosing;
        static Vector3 perch;
        static int birdClass;
        // E1c.4: the one accepted early bird, kept until vanilla touch, reset or player leaves.
        static SleeperVolume kept;
        static World keptWorld;
        static int keptId = -1;
        static string lastPerch;

        internal static void Install()
        {
            if (Environment.GetEnvironmentVariable("HB_E1C") != "1" ||
                Environment.GetEnvironmentVariable("HB_E1B") != "1") return;
            var harmony = new Harmony("pyhak.hitchcocksbirds.early");
            harmony.Patch(AccessTools.Method(typeof(SleeperVolume), "Spawn", new[] {
                typeof(World), typeof(int), typeof(int), typeof(BlockSleeper) }),
                prefix: new HarmonyMethod(typeof(EarlyBird), nameof(AllowSpawn)));
            harmony.Patch(AccessTools.Method(typeof(SleeperVolume), "Tick", new[] { typeof(World) }),
                postfix: new HarmonyMethod(typeof(EarlyBird), nameof(Tick)));
            if (Flock.Enabled) Arrival.Install(harmony);
            Log.Out(Tag + "ready");
        }

        // Only the synchronous, explicitly requested selection may use this point.
        internal static bool TryChoice(SleeperVolume volume, out Vector3 point, out int id)
        {
            point = perch;
            id = birdClass;
            return ReferenceEquals(choosing, volume);
        }

        static bool AllowSpawn(SleeperVolume __instance, int __1, int __2, ref bool __result)
        {
            if (!ReferenceEquals(choosing, __instance)) return true;
            EntityClass selected;
            if (EntityClass.list.TryGetValue(__1, out selected) && selected.bIsEnemyEntity &&
                __2 >= 0 && __2 < __instance.spawnPointList.Count &&
                SingleSlot.Accept(__instance.numSpawned, __instance.respawnMap.Count,
                    __instance.pendingSpawnMap.Count, -1)) return true;
            __result = false;
            return false;
        }

        static void Tick(SleeperVolume __instance, World __0)
        {
            var v = __instance;
            var w = __0;
            if (ReferenceEquals(v, kept)) { Keep(v, w); return; }
            if (flockKept.ContainsKey(v)) { KeepFlock(v, w); return; }
            if (Flock.Enabled && FlockRestore(v, w)) return;
            if (w.IsRemote() || !ReferenceEquals(w, GameManager.Instance.World) ||
                v.isSpawned || v.isSpawning || v.wasCleared || v.numSpawned != 0 ||
                v.respawnMap.Count != 0 || v.pendingSpawnMap.Count != 0 || v.pendingSpawnOps.Count != 0 ||
                v.flags != 0 || v.minScript != null || v.TriggeredByIndices.Count != 0 ||
                v.playerTouchedToUpdate != null || v.playerTouchedTrigger != null) return;
            var p = v.prefabInstance;
            if (Diagnostics.Area(p) != 2 || p.LastQuestClass != null) return;
            var spec = p.prefab.SleeperVolumeList[2];
            var min = p.boundingBoxPosition + spec.startPos;
            if (!v.BoxMin.Equals(min) || !v.BoxMax.Equals(min + spec.size))
            {
                if (Flock.Enabled) FlockEarly(v, w, p);
                return;
            }
            if (
                v.groupId != 2 || v.groupName != "GroupGenericZombie" ||
                v.spawnCountMin != 1 || v.spawnCountMax != 1) return;
            if (!ReferenceEquals(current, w)) { current = w; next = 0; }
            double now = Time.realtimeSinceStartupAsDouble;
            if (now < next) return;
            next = now + .5;
            var player = w.GetPrimaryPlayer();
            if (player == null || player.IsDead() || player.IsSpectator || w.Players.Count != 1 ||
                !GameStats.GetBool(EnumGameStats.EnemySpawnMode)) return;
            var pos = player.position;
            float distance = Distance(p, pos);
            if (distance < 12 || distance > 80) return;
            if (SleeperVolume.TickSpawnCount >= SleeperVolume.cSpawnPerTickMax ||
                !AIDirector.CanSpawn(2.1f)) return;
            int id = EntityClass.FromString("animalZombieVulture");
            EntityClass bird;
            if (!EntityClass.list.TryGetValue(id, out bird) || bird.entityClassName != "animalZombieVulture" ||
                bird.classname != typeof(EntityVulture)) return;
            Vector3 point;
            string why;
            bool perched = SingleBird.Perch(w, p, min.y, out point, out why, true);
            bool hidden = perched && Hidden(w, player.getHeadPosition(), point);
            string state = why + (perched ? (hidden ? "" : " chosen:visible") : " none");
            if (state != lastPerch)
            {
                lastPerch = state;
                Log.Out(Tag + "perch floor=" + min.y + (perched ? " point=" + point : "") + " rejected=" + state.Trim());
            }
            if (!hidden) return;
            // Do not advance vanilla RNG merely to check a candidate spawn index.
            bool available = false;
            foreach (var spawn in v.spawnPointList)
                if (v.CheckSpawnPos(w, spawn.pos) && w.CanSleeperSpawnAtPos(spawn.pos.ToVector3(), true))
                { available = true; break; }
            if (!available) return;

            choosing = v;
            perch = point;
            birdClass = id;
            try
            {
                Log.Out(Tag + "request area=2 distance=" + distance + " pos=" + pos + " point=" + point);
                v.UpdatePlayerTouched(w, player);
                if (v.isSpawning && v.groupCountList != null && v.groupCountList.Count == 1 &&
                    v.groupCountList[0].count == 1)
                    v.UpdateSpawn(w);
                if (v.numSpawned == 1 && v.respawnMap.Count == 1)
                {
                    v.ticksUntilDespawn = SleeperVolume.cDespawnDelay;
                    foreach (var entry in v.respawnMap) keptId = entry.Key;
                    kept = v;
                    keptWorld = w;
                    Log.Out(Tag + "accepted area=2 gs=" + v.gameStage + " count=" + v.numSpawned +
                        " pending=" + v.pendingSpawnMap.Count);
                }
                else if (v.respawnMap.Count == 0 && v.pendingSpawnMap.Count == 0 && v.pendingSpawnOps.Count == 0)
                {
                    // Vanilla can finish an unsuccessful empty selection. Restore only a pristine,
                    // unpopulated volume. No live or pending entity can be cancelled by this path.
                    v.Reset();
                    Log.Out(Tag + "empty selection area=2");
                    next = now + 5;
                }
            }
            finally { choosing = null; }
        }

        // E1d.3: the other volumes of the house. Same pristine-volume, distance and director checks
        // as area 2; perches come from Flock and must be hidden from the player when chosen.
        static readonly System.Collections.Generic.Dictionary<SleeperVolume, double> flockNext =
            new System.Collections.Generic.Dictionary<SleeperVolume, double>();
        static readonly System.Collections.Generic.Dictionary<SleeperVolume, World> flockKept =
            new System.Collections.Generic.Dictionary<SleeperVolume, World>();
        static World flockWorld;

        static void FlockEarly(SleeperVolume v, World w, PrefabInstance p)
        {
            if (!ReferenceEquals(flockWorld, w)) { flockWorld = w; flockNext.Clear(); flockKept.Clear(); }
            if (v.spawnCountMin < 1 || v.spawnCountMin != v.spawnCountMax || v.spawnPointList.Count == 0) return;
            double now = Time.realtimeSinceStartupAsDouble, due;
            if (flockNext.TryGetValue(v, out due) && now < due) return;
            flockNext[v] = now + .5;
            var player = w.GetPrimaryPlayer();
            if (player == null || player.IsDead() || player.IsSpectator || w.Players.Count != 1 ||
                !GameStats.GetBool(EnumGameStats.EnemySpawnMode)) return;
            float distance = Distance(p, player.position);
            if (distance < 12 || distance > 80) return;
            if (SleeperVolume.TickSpawnCount >= SleeperVolume.cSpawnPerTickMax || !AIDirector.CanSpawn(2.1f)) return;
            var head = player.getHeadPosition();
            int hidden = Flock.HiddenFree(w, p, head, v.spawnCountMax);
            if (hidden < v.spawnCountMax) return;
            bool available = false;
            foreach (var spawn in v.spawnPointList)
                if (v.CheckSpawnPos(w, spawn.pos) && w.CanSleeperSpawnAtPos(spawn.pos.ToVector3(), true))
                { available = true; break; }
            if (!available) return;
            int volume = p.sleeperVolumes.IndexOf(v);
            Flock.BeginEarly(v);
            Log.Out("[HB.E1d.3] request volume=" + volume + " count=" + v.spawnCountMax +
                " distance=" + distance.ToString("0.0") + " hiddenFree=" + hidden);
            v.UpdatePlayerTouched(w, player);
            for (int i = 0; i < 4 && v.isSpawning; i++) v.UpdateSpawn(w);
            if (v.respawnMap.Count > 0)
            {
                v.ticksUntilDespawn = SleeperVolume.cDespawnDelay;
                flockKept[v] = w;
                Log.Out("[HB.E1d.3] accepted volume=" + volume + " gs=" + v.gameStage + " num=" + v.numSpawned +
                    " mapped=" + v.respawnMap.Count + " pending=" + v.pendingSpawnMap.Count + " spawning=" + v.isSpawning);
            }
            else if (v.pendingSpawnMap.Count == 0 && v.pendingSpawnOps.Count == 0 && !v.isSpawning)
            {
                v.Reset();
                Flock.EndEarly(v);
                Log.Out("[HB.E1d.3] empty volume=" + volume);
                flockNext[v] = now + 5;
            }
        }

        // E1d.9: after a load (or a vanilla despawn while the player was away) a volume keeps its
        // respawnMap but no entities. Respawn it through the same request path as FlockEarly when the
        // player is 12-80 blocks away, so the birds are back on their (saved) perches before the
        // player reaches the house. Quest volumes and cleared volumes stay vanilla.
        static bool FlockRestore(SleeperVolume v, World w)
        {
            if (w.IsRemote() || !ReferenceEquals(w, GameManager.Instance.World) ||
                v.isSpawned || v.isSpawning || v.wasCleared || v.respawnMap.Count == 0 ||
                v.pendingSpawnMap.Count != 0 || v.pendingSpawnOps.Count != 0 ||
                v.playerTouchedToUpdate != null || v.playerTouchedTrigger != null) return false;
            var p = v.prefabInstance;
            if (p == null || p.LastQuestClass != null || Diagnostics.Area(p) != 2) return false;
            if (!ReferenceEquals(flockWorld, w)) { flockWorld = w; flockNext.Clear(); flockKept.Clear(); }
            double now = Time.realtimeSinceStartupAsDouble, due;
            if (flockNext.TryGetValue(v, out due) && now < due) return true;
            flockNext[v] = now + .5;
            var player = w.GetPrimaryPlayer();
            if (player == null || player.IsDead() || player.IsSpectator || w.Players.Count != 1 ||
                !GameStats.GetBool(EnumGameStats.EnemySpawnMode)) return true;
            float distance = Distance(p, player.position);
            if (distance < 12 || distance > 80) return true;
            if (SleeperVolume.TickSpawnCount >= SleeperVolume.cSpawnPerTickMax || !AIDirector.CanSpawn(2.1f)) return true;
            if (!Flock.Ready(w, p)) return true;
            int volume = p.sleeperVolumes.IndexOf(v);
            Log.Out("[HB.E1d.9] restore volume=" + volume + " mapped=" + v.respawnMap.Count +
                " saved=" + Flock.HasSaved(v) + " distance=" + distance.ToString("0.0"));
            v.UpdatePlayerTouched(w, player);
            for (int i = 0; i < 4 && v.isSpawning; i++) v.UpdateSpawn(w);
            if (v.isSpawned || v.isSpawning || v.pendingSpawnMap.Count > 0)
            {
                v.ticksUntilDespawn = SleeperVolume.cDespawnDelay;
                flockKept[v] = w;
            }
            else flockNext[v] = now + 5;
            Log.Out("[HB.E1d.9] restored volume=" + volume + " spawned=" + v.isSpawned + " num=" + v.numSpawned +
                " pending=" + v.pendingSpawnMap.Count);
            return true;
        }

        static void KeepFlock(SleeperVolume v, World w)
        {
            string stop = null;
            var player = w.GetPrimaryPlayer();
            if (!ReferenceEquals(w, flockKept[v]) || w.IsRemote() || !ReferenceEquals(w, GameManager.Instance.World))
                stop = "world";
            else if (v.playerTouchedToUpdate != null || v.playerTouchedTrigger != null)
                stop = "touch";
            else if (v.wasCleared || v.respawnMap.Count == 0 || v.prefabInstance == null ||
                v.prefabInstance.LastQuestClass != null)
                stop = "map";
            else if (player == null || player.IsDead() || player.IsSpectator || w.Players.Count != 1)
                stop = "player";
            else if (Distance(v.prefabInstance, player.position) > 80)
                stop = "distance";
            else
            {
                bool alive = false;
                foreach (var entry in v.respawnMap)
                {
                    var e = w.GetEntity(entry.Key);
                    if (e != null && !e.IsDead()) { alive = true; break; }
                }
                // Async creation: entities may still be pending right after acceptance.
                if (!alive && v.pendingSpawnMap.Count == 0) stop = "bird";
            }
            if (stop == null)
            {
                v.ticksUntilDespawn = SleeperVolume.cDespawnDelay;
                return;
            }
            Log.Out("[HB.E1d.3] keep end volume=" + v.prefabInstance.sleeperVolumes.IndexOf(v) + " reason=" + stop +
                " timer=" + v.ticksUntilDespawn);
            flockKept.Remove(v);
            Flock.EndEarly(v);
        }

        static float Distance(PrefabInstance p, Vector3 pos)
        {
            var b = p.boundingBoxPosition;
            var s = p.boundingBoxSize;
            float dx = pos.x - Mathf.Clamp(pos.x, b.x, b.x + s.x);
            float dz = pos.z - Mathf.Clamp(pos.z, b.z, b.z + s.z);
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        // Before any vanilla touch the early volume only has the 900-tick despawn timer, so an
        // untouched bird vanished ~45 s after spawning (E1c.3: ID 176 and ID 177). While one living
        // local player stays within 80 blocks, hold the timer at its start value. Any other state
        // hands the volume back to vanilla for good: the timer then runs out as before.
        static void Keep(SleeperVolume v, World w)
        {
            string stop = null;
            var player = w.GetPrimaryPlayer();
            Entity bird = null;
            if (!ReferenceEquals(w, keptWorld) || w.IsRemote() || !ReferenceEquals(w, GameManager.Instance.World))
                stop = "world";
            else if (v.playerTouchedToUpdate != null || v.playerTouchedTrigger != null)
                stop = "touch";
            else if (v.wasCleared || v.respawnMap.Count != 1 || !v.respawnMap.ContainsKey(keptId) ||
                v.prefabInstance == null || v.prefabInstance.LastQuestClass != null)
                stop = "map";
            else if ((bird = w.GetEntity(keptId)) == null || !(bird is EntityVulture) || bird.IsDead())
                stop = "bird";
            else if (player == null || player.IsDead() || player.IsSpectator || w.Players.Count != 1)
                stop = "player";
            else if (Distance(v.prefabInstance, player.position) > 80)
                stop = "distance";
            if (stop == null)
            {
                v.ticksUntilDespawn = SleeperVolume.cDespawnDelay;
                return;
            }
            Log.Out(Tag + "keep end id=" + keptId + " reason=" + stop + " timer=" + v.ticksUntilDespawn);
            kept = null;
            keptWorld = null;
            keptId = -1;
        }

        // E1d.4: positive proof of sight. Loaded colliders and a clear line to the perch (a hit
        // within 1 block of the perch counts as clear: roof edge under the bird).
        internal static bool Visible(World w, Vector3 head, Vector3 point)
        {
            int steps = Mathf.CeilToInt(Vector3.Distance(head, point) / 8);
            for (int i = 0; i <= steps; i++)
                if (!w.IsChunkAreaCollidersLoaded(Vector3.Lerp(head, point, (float)i / Mathf.Max(1, steps))))
                    return false;
            var end = point + Vector3.up * .5f;
            RaycastHit hit;
            if (!Physics.Linecast(head - Origin.position, end - Origin.position, out hit,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return true;
            return Vector3.Distance(hit.point + Origin.position, end) < 1f;
        }

        internal static bool Hidden(World w, Vector3 head, Vector3 point)
        {
            int steps = Mathf.CeilToInt(Vector3.Distance(head, point) / 8);
            for (int i = 0; i <= steps; i++)
                if (!w.IsChunkAreaCollidersLoaded(Vector3.Lerp(head, point, (float)i / Mathf.Max(1, steps))))
                    return false;
            // Require stationary world geometry to occlude the centre and the sides of the bird.
            var side = Vector3.Cross(Vector3.up, (point - head).normalized) * .6f;
            for (int i = -1; i <= 1; i++)
            {
                var end = point + Vector3.up * .8f + side * i;
                RaycastHit hit;
                if (!Physics.Linecast(head - Origin.position, end - Origin.position, out hit,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ||
                    hit.collider == null || hit.rigidbody != null ||
                    hit.collider.GetComponentInParent<Entity>() != null) return false;
            }
            return true;
        }
    }
}
