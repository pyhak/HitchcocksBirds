using System;
using System.Collections.Generic;
using HarmonyLib;
using HitchcocksBirds.Core;
using UnityEngine;

namespace HitchcocksBirds.General
{
    // E6.1/E6.2 (opt-in `flocks`): server-side wild flocks. One clock (AIDirector.Tick postfix, polled 1/s),
    // spawn behind a player outside POIs, shared route with local steering in EntityVulture.updateTasks;
    // a bird with a target is left to vanilla AI (reacts to the player); despawn only when not fighting and
    // not visible, after the time limit or with no player near. Not saved: unload/world change forgets.
    internal static class Flocks
    {
        const string Tag = "[HB.E6] ";
        const double Limit = 300, Poll = 1;
        const float FarRange = 160f;

        sealed class Wave { internal int Id; internal List<P3> Route; internal int Leg; internal double Start; internal List<int> Birds = new List<int>(); }

        static FlockScheduler scheduler;
        static IRng rng;
        static readonly Dictionary<int, Wave> member = new Dictionary<int, Wave>();
        static Wave wave;
        static double nextPoll;
        static int waves;
        static World bound;

        internal static bool Enabled { get { return Config.Current.NeedWaves; } }
        static bool Timed { get { return Config.Current.UseFlocks; } }
        static bool Scouts { get { return Config.Current.UseScouts; } }

        sealed class Scout { internal int Id; internal double Start; internal Vector3 Target; internal bool Called; }
        static readonly ScoutCall call = new ScoutCall();
        static Scout scout;
        internal static bool IsScout(int id) { return scout != null && scout.Id == id; }

        internal static void Install(Harmony harmony)
        {
            if (!Enabled) return;
            harmony.Patch(AccessTools.Method(typeof(AIDirector), "Tick"), postfix: new HarmonyMethod(typeof(Flocks), nameof(Tick)));
            harmony.Patch(AccessTools.Method(typeof(EntityVulture), "updateTasks"), prefix: new HarmonyMethod(typeof(Flocks), nameof(Tasks)));
            if (Scouts)
                harmony.Patch(AccessTools.Method(typeof(AIDirectorChunkEventComponent), "SpawnScouts"),
                    prefix: new HarmonyMethod(typeof(Flocks), nameof(SpawnScouts)));
            Log.Out(Tag + "ready size=" + Tuning.Default.FlockMin + ".." + Tuning.Default.FlockMax + " interval=" +
                    Tuning.Default.FlockIntervalMin + ".." + Tuning.Default.FlockIntervalMax + " cap=" + Tuning.Default.FlockEntityCap);
        }

        static P3 P(Vector3 v) { return new P3(v.x, v.y, v.z); }
        static Vector3 V(P3 p) { return new Vector3(p.X, p.Y, p.Z); }

        static void Bind(World w)
        {
            if (ReferenceEquals(bound, w)) return;
            bound = w;
            rng = new SeededRng(Environment.TickCount);
            scheduler = new FlockScheduler(rng, Tuning.Default);
            member.Clear();
            wave = null;
            scout = null;
        }

        // E6.6: the vanilla screamer's alert sound, once, on the scout bird at the start of the warning. Sound only:
        // its own try, so a sound failure can never reach SpawnScouts' catch (which would let the vanilla screamer
        // spawn). Ordinary birds never use it.
        const string ScoutSound = "zombiefemalescoutalert";

        static void ScoutCry(EntityAlive e)
        {
            try
            {
                // Reflection: the signature has a UnityEngine.AnimationEvent parameter (an assembly we do not reference).
                var play = AccessTools.Method(typeof(Entity), "PlayOneShot");
                if (play == null || play.GetParameters().Length != 6) throw new MissingMethodException("Entity.PlayOneShot(6)");
                play.Invoke(e, new object[] { ScoutSound, false, false, false, null, 1f });
                Log.Out(Tag + "scout cry id=" + e.entityId + " sound=" + ScoutSound + " at=" + e.position.ToString("0"));
            }
            catch (Exception x) { Log.Warning(Tag + "scout cry failed (spawn kept) " + x.Message); }
        }

        // Vanilla heat reached its threshold: one scout bird instead of the screamer horde.
        static bool SpawnScouts(Vector3 targetPos)
        {
            try
            {
                var w = GameManager.Instance.World;
                if (w == null || w.IsRemote()) return true;
                Bind(w);
                double now = Time.timeAsDouble;
                if (scout != null || !call.Allowed(now)) { Log.Out(Tag + "scout skipped busy-or-cooldown target=" + targetPos.ToString("0")); return false; }
                double a = rng.Next() * Math.PI * 2;
                var pos = targetPos + new Vector3((float)Math.Sin(a) * 40f, 0, (float)Math.Cos(a) * 40f);
                pos.y = w.GetHeight((int)pos.x, (int)pos.z) + Tuning.Default.FlockAltitude;
                var e = EntityFactory.CreateEntity(EntityClass.FromString("animalZombieVultureRadiated"), pos) as EntityAlive;
                if (e == null) return false;
                w.SpawnEntityInWorld(e);
                LootProfile.AssignFromGameStage(e, "ScoutGSList", NearestPlayer(w, targetPos));
                scout = new Scout { Id = e.entityId, Start = now, Target = targetPos };
                Log.Out(Tag + "scout id=" + e.entityId + " target=" + targetPos.ToString("0") + " warn=" + ScoutCall.WarnTime + "s");
                ScoutCry(e);
                return false;
            }
            catch (Exception e) { Log.Warning(Tag + "scout failed " + e); return true; }
        }

        static void ScoutTick(World w, double now)
        {
            if (scout == null) return;
            var e = w.GetEntity(scout.Id) as EntityAlive;
            var state = call.Step(now, scout.Start, e != null && !e.IsDead(), scout.Called);
            if (state == ScoutState.Killed) { Log.Out(Tag + "scout killed before call id=" + scout.Id); scout = null; return; }
            if (state == ScoutState.Called && !scout.Called)
            {
                scout.Called = true;
                int size;
                var wait = scheduler.Force(member.Count, out size);
                if (wait == FlockWait.Due && Blocked(w, size, "scout")) wait = FlockWait.Capped;
                if (wait == FlockWait.Due)
                {
                    scheduler.Started();
                    if (Spawn(w, size, now)) { call.Summoned(now); Log.Out(Tag + "scout called flock size=" + size); }
                    else scheduler.Failed(now);
                }
                else Log.Out(Tag + "scout call denied " + wait);
                return;
            }
            if (state == ScoutState.Expired && (e == null || !Visible(w, e.position)))
            {
                if (e != null && !e.IsDead() && e.GetAttackTarget() == null) w.RemoveEntity(scout.Id, EnumRemoveEntityReason.Despawned);
                scout = null;
            }
        }

        static void Tick()
        {
            try
            {
                var w = GameManager.Instance.World;
                if (w == null || w.IsRemote()) return;
                Bind(w);
                double now = Time.timeAsDouble;
                if (now < nextPoll) return;
                nextPoll = now + Poll;
                Cleanup(w, now);
                ScoutTick(w, now);
                if (!Timed) return;   // scouts alone: only scout-summoned waves
                int size;
                var state = scheduler.Poll(now, member.Count, out size);
                if (state == FlockWait.Capped) Log.Out(Tag + "capped live=" + member.Count);
                if (state != FlockWait.Due) return;
                if (Blocked(w, size, "timed")) { scheduler.Failed(now); return; }
                scheduler.Started();
                if (!Spawn(w, size, now)) scheduler.Failed(now);
            }
            catch (Exception e) { Log.Warning(Tag + "tick failed " + e); scheduler?.Failed(Time.timeAsDouble); }
        }

        static double blockLogged;

        // R4: Blood Moon, a live native wave, or the mod's own budget postpone a new custom wave.
        static bool Blocked(World w, int size, string kind)
        {
            var why = WaveGate.Check(Entry.BloodMoon(w), Sources.NativeAlive(w), member.Count, size, Tuning.Default);
            if (why == WaveBlock.None) return false;
            double now = Time.timeAsDouble;
            if (now - blockLogged >= 60) { blockLogged = now; Log.Out(Tag + kind + " wave postponed reason=" + why + " custom=" + member.Count); }
            return true;
        }

        static bool Spawn(World w, int size, double now)
        {
            // E8.1: a random living player, not the primary one (null on a dedicated server).
            var list = new List<Viewer>();
            foreach (var pl in w.Players.list) list.Add(new Viewer { Eye = P(pl.position), Alive = pl != null && !pl.IsDead() && !pl.IsSpectator });
            int pick = Viewers.Pick(list, rng);
            if (pick < 0) return false;
            var player = w.Players.list[pick];
            var d = GameManager.Instance.GetDynamicPrefabDecorator();
            var voxels = new WorldVoxels(w);
            Cell at;
            if (!FlockSpawn.Pick(rng, Tuning.Default, player.position.x, player.position.z, player.rotation.y,
                    (x, z) => w.GetHeight(x, z), (x, z) => d != null && d.GetPrefabFromWorldPosInsideWithOffset(x, z, 8) != null, voxels, out at))
            { Log.Out(Tag + "no spawn point"); return false; }
            int cls = EntityClass.FromString(Tiers.BaseBird);
            var nw = new Wave { Id = ++waves, Start = now, Route = FlockMotion.Route(new P3(at.X, at.Y, at.Z), P(player.position)) };
            for (int i = 0; i < size; i++)
            {
                var pos = new Vector3(at.X + (float)(rng.Next() * 6 - 3), at.Y + (float)(rng.Next() * 3), at.Z + (float)(rng.Next() * 6 - 3));
                var e = EntityFactory.CreateEntity(cls, pos) as EntityAlive;
                if (e == null) continue;
                w.SpawnEntityInWorld(e);
                LootProfile.AssignFromGameStage(e, "WanderingHorde", player);
                nw.Birds.Add(e.entityId);
                member[e.entityId] = nw;
            }
            wave = nw;
            Log.Out(Tag + "wave=" + nw.Id + " size=" + nw.Birds.Count + " at=" + at + " player=" + player.position.ToString("0") + " live=" + member.Count);
            return nw.Birds.Count > 0;
        }

        internal static bool Visible(World w, Vector3 p)
        {
            foreach (var pl in w.Players.list)
            {
                if (pl == null || pl.IsDead()) continue;
                var head = pl.getHeadPosition();
                if ((head - p).sqrMagnitude > 120f * 120f) continue;
                if (!Physics.Linecast(head - Origin.position, p - Origin.position, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return true;
            }
            return false;
        }

        static void Cleanup(World w, double now)
        {
            var gone = new List<int>();
            foreach (var pair in member)
            {
                var e = w.GetEntity(pair.Key) as EntityAlive;
                if (e == null || e.IsDead()) { gone.Add(pair.Key); continue; }
                float nearest = float.MaxValue;
                foreach (var pl in w.Players.list) if (pl != null && !pl.IsDead()) nearest = Mathf.Min(nearest, Vector3.Distance(pl.position, e.position));
                bool fighting = e.GetAttackTarget() != null || e.GetRevengeTarget() != null;
                if (!FlockMotion.CanDespawn(fighting, Visible(w, e.position), now - pair.Value.Start, Limit, nearest, FarRange)) continue;
                w.RemoveEntity(pair.Key, EnumRemoveEntityReason.Despawned);
                gone.Add(pair.Key);
            }
            foreach (var id in gone) { member[id].Birds.Remove(id); member.Remove(id); }
            if (wave != null && wave.Birds.Count == 0)
            {
                Log.Out(Tag + "wave=" + wave.Id + " ended after " + (now - wave.Start).ToString("0") + "s");
                wave = null;
                scheduler.Ended(now);
            }
        }

        static bool Tasks(EntityVulture __instance)
        {
            if (scout != null && __instance.entityId == scout.Id && !scout.Called && __instance.GetAttackTarget() == null)
            {
                // Warning: circle the heat source high and visibly.
                var sb = __instance;
                double t = Time.timeAsDouble * .4;
                var circle = scout.Target + new Vector3((float)Math.Sin(t) * 20f, Tuning.Default.FlockAltitude, (float)Math.Cos(t) * 20f);
                var move = Vector3.ClampMagnitude(circle - sb.position, Tuning.Default.ArrivalSpeed * Mathf.Min(Time.deltaTime, .1f));
                if (move.sqrMagnitude > 1e-4f) sb.SetRotation(new Vector3(0, Mathf.Atan2(move.x, move.z) * Mathf.Rad2Deg, 0));
                sb.motion = Vector3.zero;
                sb.SetPosition(sb.position + move);
                return false;
            }
            Wave wv;
            if (member.Count == 0 || !member.TryGetValue(__instance.entityId, out wv)) return true;
            var b = __instance;
            try
            {
                if (b.GetAttackTarget() != null || b.GetRevengeTarget() != null) return true;  // vanilla reacts
                var goal = wv.Route[Mathf.Min(wv.Leg, wv.Route.Count - 1)];
                var pos = P(b.position);
                if (wv.Leg < wv.Route.Count - 1 && new P3(pos.X, goal.Y, pos.Z).Dist(goal) < 12) wv.Leg++;
                var flock = new List<P3>();
                int me = 0;
                foreach (var id in wv.Birds)
                {
                    var e = b.world.GetEntity(id);
                    if (e == null) continue;
                    if (id == b.entityId) me = flock.Count;
                    flock.Add(P(e.position));
                }
                var v = FlockMotion.Steer(flock, me, goal, Tuning.Default.ArrivalSpeed);
                var step = V(v) * Mathf.Min(Time.deltaTime, .1f);
                var next = b.position + step;
                if (!FlightPath.Flyable(new WorldVoxels(b.world), new Cell(Mathf.FloorToInt(next.x), Mathf.FloorToInt(next.y), Mathf.FloorToInt(next.z))))
                    next = b.position + Vector3.up * step.magnitude;   // climb over obstacles
                if (step.sqrMagnitude > 1e-4f) b.SetRotation(new Vector3(0, Mathf.Atan2(step.x, step.z) * Mathf.Rad2Deg, 0));
                b.motion = Vector3.zero;
                b.SetPosition(next);
                return false;
            }
            catch (Exception e) { member.Remove(b.entityId); Log.Warning(Tag + "steer failed " + e); return true; }
        }

        static EntityPlayer NearestPlayer(World w, Vector3 at)
        {
            EntityPlayer best = null;
            float d = float.MaxValue;
            foreach (var p in w.Players.list)
            {
                if (p == null || p.IsDead()) continue;
                float x = (p.position - at).sqrMagnitude;
                if (x < d) { d = x; best = p; }
            }
            return best;
        }
    }
}
