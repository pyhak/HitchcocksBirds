using System;
using HarmonyLib;
using UnityEngine;

namespace HitchcocksBirds
{
    // One observation per fresh trial process. Never writes world or entity state.
    internal static class HoldTest
    {
        const string Tag = "[HB.E1c.3] ";
        internal static readonly bool Enabled =
            Environment.GetEnvironmentVariable("HB_HOLD_TEST") == "1" &&
            Environment.GetEnvironmentVariable("HB_E1C") == "1" &&
            Environment.GetEnvironmentVariable("HB_E1B") == "1";
        static bool done;
        static World world;
        static SleeperVolume volume;
        static PrefabInstance prefab;
        static EntityAlive bird;
        static EntityPlayerLocal player;
        static int id, index, generation, frame, ticks;
        static double started, wallStart, lastActive, lastWall, lastTick, nextSample;
        static bool running;

        internal static void Install()
        {
            if (!Enabled) return;
            var harmony = new Harmony("pyhak.hitchcocksbirds.hold");
            harmony.Patch(AccessTools.Method(typeof(GameManager), "Pause", new[] { typeof(bool) }),
                prefix: new HarmonyMethod(typeof(HoldTest), nameof(Pause)));
            harmony.Patch(AccessTools.Method(typeof(EntityPlayerLocal), "BeforePlayerRespawn",
                new[] { typeof(RespawnType) }), prefix: new HarmonyMethod(typeof(HoldTest), nameof(Respawn)));
            Log.Out(Tag + "ready durationMs=60000 distance=80");
        }

        static void Pause(bool __0)
        {
            if (__0 && volume != null) Interrupt("pause");
        }

        static void Respawn(EntityPlayerLocal __instance)
        {
            if (volume != null) Interrupt("player-respawn");
        }

        internal static void Selected(SleeperVolume v, int spawnIndex, bool accepted, bool touched)
        {
            if (!Enabled || done || !accepted) return;
            Vector3 point;
            int birdClass;
            if (!EarlyBird.TryChoice(v, out point, out birdClass))
            {
                if (ReferenceEquals(v, volume)) Interrupt("new-selection");
                return;
            }
            if (volume != null) { Interrupt("new-selection"); return; }
            volume = v;
            prefab = v.prefabInstance;
            world = GameManager.Instance.World;
            index = spawnIndex;
            if (touched || v.respawnMap.Count != 1 || v.pendingSpawnMap.Count != 1)
            { Interrupt("selection"); return; }
            foreach (var entry in v.respawnMap)
            {
                if (entry.Value.spawnPointIndex != index || !v.pendingSpawnMap.Contains(entry.Key))
                { Interrupt("selection"); return; }
                id = entry.Key;
            }
            Log.Out(Tag + "event=selected" + Identity());
        }

        internal static void Added(SleeperVolume v, EntityAlive entity, int spawnIndex)
        {
            if (!Enabled || done || !ReferenceEquals(v, volume)) return;
            if (bird != null || entity == null || entity.entityId != id || spawnIndex != index ||
                !(entity is EntityVulture) || EntityClass.GetEntityClassName(entity.entityClass) != "animalZombieVulture" ||
                !entity.IsSleeper || !ReferenceEquals(world.GetEntity(id), entity))
            { Interrupt("identity"); return; }
            bird = entity;
            // Bind the primary player before starting the first frame observation.
            player = world.GetPrimaryPlayer();
            lastWall = Time.realtimeSinceStartupAsDouble;
        }

        internal static void Touch(SleeperVolume v)
        {
            if (Enabled && ReferenceEquals(v, volume)) Interrupt("touch");
        }

        internal static void Death(SleeperVolume v, EntityAlive entity)
        {
            if (Enabled && ReferenceEquals(v, volume) && entity != null && entity.entityId == id)
                Interrupt("bird-death");
        }

        internal static void Reset(SleeperVolume v)
        {
            if (!Enabled || done) return;
            if (ReferenceEquals(v, volume)) Interrupt("reset");
            else if (IsTestVolume(v)) generation++;
        }

        static bool IsTestVolume(SleeperVolume v)
        {
            var p = v.prefabInstance;
            if (Diagnostics.Area(p) != 2) return false;
            var spec = p.prefab.SleeperVolumeList[2];
            var min = p.boundingBoxPosition + spec.startPos;
            return v.BoxMin.Equals(min) && v.BoxMax.Equals(min + spec.size) && v.groupId == 2;
        }

        internal static void Ticked(SleeperVolume v, World w)
        {
            if (Enabled && running && !done && ReferenceEquals(v, volume) && ReferenceEquals(w, world))
            {
                ticks++;
                lastTick = Time.realtimeSinceStartupAsDouble;
            }
        }

        internal static void Frame(EntityPlayerLocal local)
        {
            if (!Enabled || done || volume == null || bird == null && !running) return;
            try
            {
                Observe(local);
            }
            catch (Exception)
            {
                Interrupt("observation");
            }
        }

        static void Observe(EntityPlayerLocal local)
        {
            var manager = GameManager.Instance;
            if (manager == null || !ReferenceEquals(manager.World, world) || world.IsRemote() ||
                !ReferenceEquals(local.world, world) || !ReferenceEquals(local, player) ||
                !ReferenceEquals(world.GetPrimaryPlayer(), player) || world.Players.Count != 1 ||
                GamePrefs.GetBool(EnumGamePrefs.ServerEnabled))
            { Interrupt("world-player"); return; }
            if (local.IsDead() || local.IsSpectator)
            { Interrupt("player-dead-or-spectator"); return; }
            if (manager.IsPaused() || Time.timeScale != 1 || local.bPlayingSpawnIn)
            { Interrupt("pause-or-loading"); return; }
            if (!ReferenceEquals(volume.prefabInstance, prefab) || !prefab.sleeperVolumes.Contains(volume) ||
                !IsTestVolume(volume) || prefab.LastQuestClass != null)
            { Interrupt("volume"); return; }
            var b = prefab.boundingBoxPosition;
            var s = prefab.boundingBoxSize;
            var pos = local.position;
            float dx = pos.x - Mathf.Clamp(pos.x, b.x, b.x + s.x);
            float dz = pos.z - Mathf.Clamp(pos.z, b.z, b.z + s.z);
            if (!(dx * dx + dz * dz <= 80 * 80))
            { Interrupt("distance"); return; }
            if (volume.playerTouchedToUpdate != null || volume.playerTouchedTrigger != null)
            { Interrupt("touch"); return; }
            if (volume.respawnMap.Count != 1 || !volume.respawnMap.ContainsKey(id) ||
                volume.respawnMap[id].spawnPointIndex != index || volume.numSpawned != 1 || volume.wasCleared)
            { Interrupt("map"); return; }
            double now = Time.realtimeSinceStartupAsDouble;
            double active = Time.timeAsDouble;
            var found = world.GetEntity(id);
            if ((bird != null && bird.IsDead()) ||
                (found != null && (!ReferenceEquals(found, bird) || !bird.IsSleeper)))
            { Interrupt("identity-or-death"); return; }
            if (!running)
            {
                if (found == null || now - lastWall > .5)
                { Interrupt("begin-gap"); return; }
                running = true;
                started = active;
                wallStart = now;
                lastTick = now;
                ticks = 0;
                nextSample = 1;
                LogSample("begin", 0, 0, true);
            }
            else
            {
                // A SleeperVolume.Tick pause alone is not a game pause: frame, game and wall time
                // continuity plus the world, player, identity and proximity checks above still apply.
                // Tick age stays a logged diagnostic (E1c.3: ~0.5 s tick stall right after spawn).
                double elapsed = now - lastWall, step = active - lastActive;
                double drift = (active - started) - (now - wallStart);
                int frameDelta = Time.frameCount - frame;
                string cond = "";
                if (frameDelta != 1) cond += ",frame";
                // Measurement runs on game time. A load hitch (E1c.4: 568 ms wall, 333 ms capped game
                // step after the vulture spawned) only makes game time lag; pause and loading are
                // caught by the hooks and IsPaused/timeScale checks above, a long freeze by wall > 2 s.
                if (elapsed <= 0 || elapsed > 2) cond += ",wall";
                if (step <= 0) cond += ",active";
                // One frame may book game time differently from LateUpdate wall time (E1c.4: 119 vs
                // 19 ms right after spawn). Pause or stall still shows as cumulative drift below.
                if (step > .5) cond += ",step";
                if (drift > .5 || drift < -5) cond += ",drift";
                if (cond.Length > 0)
                {
                    Interrupt("clock-gap", " cond=" + cond.Substring(1) + " frameDelta=" + frameDelta +
                        " wallMs=" + Ms(elapsed) + " activeMs=" + Ms(step) + " tickAgeMs=" + Ms(now - lastTick) +
                        " driftMs=" + Ms(drift) + " measuredMs=" + Ms(lastActive - started));
                    return;
                }
                double duration = active - started;
                bool present = found != null;
                if (!present || duration >= 60 || duration >= nextSample)
                {
                    LogSample("sample", (long)(duration * 1000), (long)((now - wallStart) * 1000), present);
                    nextSample = duration + 1;
                }
                if (!present || duration >= 60) done = true;
            }
            frame = Time.frameCount;
            lastActive = active;
            lastWall = now;
        }

        static string Identity()
        {
            return " instance=" + (prefab == null ? -1 : prefab.id) + " area=2 reset=" + generation +
                " id=" + id + " index=" + index;
        }

        static void LogSample(string kind, long active, long wall, bool present)
        {
            Log.Out(Tag + "event=" + kind + Identity() + " activeMs=" + active + " wallMs=" + wall +
                " frame=" + Time.frameCount + " ticks=" + ticks + " present=" + (present ? 1 : 0) +
                " timer=" + volume.ticksUntilDespawn + " pending=" + volume.pendingSpawnMap.Count);
        }

        static long Ms(double seconds)
        {
            return (long)Math.Round(seconds * 1000);
        }

        static void Interrupt(string reason, string detail = "")
        {
            if (done) return;
            done = true;
            Log.Out(Tag + "event=interrupt" + Identity() + " reason=" + reason + detail);
        }
    }
}
