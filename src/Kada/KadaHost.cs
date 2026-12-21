using System;
using HarmonyLib;
using HitchcocksBirds.Core;
using HitchcocksBirds.General;
using UnityEngine;

namespace HitchcocksBirds.Kada
{
    // Host side: which stone was fully drawn, the one headshot roll, and who hears what. Damage itself stays the
    // vanilla event; a won roll only raises its strength, so XP, loot, quest credit and killer are vanilla too.
    internal static class KadaHost
    {
        const string Tag = "[HB.KADA] ";
        static readonly KadaLedger ledger = new KadaLedger();
        static readonly System.Random random = new System.Random();
        static int silent = -1;

        sealed class Hit { internal KadaShot Shot; internal int Shooter, Before, Strength; internal bool Head, Asleep, Upgraded, Silent; }

        static bool Host { get { return SingletonMonoBehaviour<ConnectionManager>.Instance.IsServer; } }

        internal static void Install(Harmony h)
        {
            h.Patch(AccessTools.Method(typeof(EntityAlive), "damageEntityLocal"),
                prefix: new HarmonyMethod(typeof(KadaHost), nameof(BeforeLocal)), postfix: new HarmonyMethod(typeof(KadaHost), nameof(AfterLocal)));
            h.Patch(AccessTools.Method(typeof(EntityAlive), "ProcessDamageResponse"),
                prefix: new HarmonyMethod(typeof(KadaHost), nameof(BeforeRemote)), postfix: new HarmonyMethod(typeof(KadaHost), nameof(AfterRemote)));
            h.Patch(AccessTools.Method(typeof(EntityAlive), "GetSoundDeath"), prefix: new HarmonyMethod(typeof(KadaHost), nameof(DeathSound)));
            h.Patch(AccessTools.Method(typeof(World), "RemoveEntity", new[] { typeof(int), typeof(EnumRemoveEntityReason) }),
                postfix: new HarmonyMethod(typeof(KadaHost), nameof(Removed)));
            h.Patch(AccessTools.Method(typeof(World), "UnloadWorld"), prefix: new HarmonyMethod(typeof(KadaHost), nameof(Clear)));
        }

        internal static void Draw(int shooter) { if (Host) { ledger.Draw(shooter, Time.timeAsDouble); if (KadaTrial.On) Log.Out(Tag + "draw shooter=" + shooter); } }
        internal static void Cancel(int shooter) { if (Host) { ledger.Cancel(shooter); if (KadaTrial.On) Log.Out(Tag + "released or cancelled shooter=" + shooter); } }

        internal static void Fire(int shooter, int shot, float claimed)
        {
            if (!Host) return;
            float held = ledger.Fire(shooter, shot, claimed, Time.timeAsDouble);
            Log.Out(Tag + "fired shooter=" + shooter + " shot=" + shot + " held=" + held.ToString("0.00") + " claimed=" + claimed.ToString("0.00"));
        }

        static void Removed(int __0) { ledger.Forget(__0); }
        static void Clear() { ledger.Clear(); silent = Alarm.Hush = -1; }
        static bool DeathSound(EntityAlive __instance, ref string __result)
        {
            if (silent != __instance.entityId) return true;
            __result = null;
            return false;
        }

        static int ShotOf(DamageSource s)
        {
            int shot;
            var item = s != null ? s.AttackingItem : null;
            return item != null && item.ItemClass != null && item.ItemClass.Name == KadaMod.Item && item.TryGetMetadata(KadaStone.ShotKey, out shot) ? shot : -1;
        }

        // Returns false when this stone already hit something (a repeated damage package).
        static bool Resolve(EntityAlive e, DamageSource source, int strength, out Hit hit)
        {
            hit = null;
            int id = ShotOf(source);
            if (id < 0 || !(e is EntityVulture) || !Host || e.IsDead()) return true;
            bool duplicate;
            int shooter = source.getEntityId();
            var shot = ledger.Take(shooter, id, Time.timeAsDouble, out duplicate);
            if (duplicate) { Log.Out(Tag + "duplicate hit ignored shooter=" + shooter + " shot=" + id); return false; }
            if (shot == null) return true;
            string bird = EntityClass.list[e.entityClass].entityClassName;
            // The body part comes from the collider the stone struck; the point must be near the host's bird.
            float reach = 4 + 2 * e.transform.localScale.x;
            bool head = (source.GetEntityDamageBodyPart(e) & EnumBodyPartHit.Head) != 0
                && (source.getHitTransformPosition() - e.position).sqrMagnitude <= reach * reach;
            hit = new Hit { Shot = shot, Shooter = shooter, Before = e.Health, Strength = strength, Head = head, Asleep = e.IsSleeping };
            hit.Upgraded = shot.Impact(bird, Flocks.IsScout(e.entityId), hit.Asleep, head, random);
            if (head && (hit.Upgraded || strength >= e.Health))
            {
                // A lethal headshot is silent: no death cry, no waking of the sleeper volume or neighbours.
                hit.Silent = true;
                silent = Alarm.Hush = e.entityId;
                e.IsSleeperPassive = false;
            }
            return true;
        }

        static void Finish(EntityAlive e, DamageSource source, Hit hit)
        {
            if (hit == null) return;
            silent = Alarm.Hush = -1;
            bool killed = e.IsDead();
            if (hit.Silent && killed) e.bPlayHurtSound = false;
            var cue = hit.Shot.TakeImpactCue(killed);
            Log.Out(Tag + "hit bird=" + e.entityId + " class=" + EntityClass.list[e.entityClass].entityClassName + " part=" + source.getHitTransformName() +
                " head=" + hit.Head + " asleep=" + hit.Asleep + " lethal=" + hit.Upgraded + " damage=" + hit.Strength + " hp=" + hit.Before + "->" + e.Health + " killed=" + killed + " cue=" + cue + " shooter=" + hit.Shooter);
            KadaCues.Send(cue, source.getHitTransformPosition(), hit.Shooter);
        }

        // Damage dealt on the host itself (host player).
        static void BeforeLocal(EntityAlive __instance, DamageSource __0, ref int __1, out Hit __state)
        {
            __state = null;
            try
            {
                if (!Resolve(__instance, __0, __1, out __state)) __1 = 0;
                else if (__state != null && __state.Upgraded) __1 = Math.Max(__1, __instance.Health);
            }
            catch (Exception x) { Log.Warning(Tag + "local hit " + x); }
        }

        static void AfterLocal(EntityAlive __instance, DamageSource __0, Hit __state)
        {
            try { Finish(__instance, __0, __state); }
            catch (Exception x) { Log.Warning(Tag + "local hit end " + x); }
        }

        // Damage package from a guest. The host's version is what the host applies and relays.
        static bool BeforeRemote(EntityAlive __instance, ref DamageResponse __0, out Hit __state)
        {
            __state = null;
            try
            {
                if (!Resolve(__instance, __0.Source, __0.Strength, out __state)) return false;
                if (__state != null && __state.Upgraded)
                {
                    __0.Strength = Math.Max(__0.Strength, __instance.Health);
                    __0.Fatal = true;
                    __0.PainHit = false;
                    __0.Stun = EnumEntityStunType.None;
                }
            }
            catch (Exception x) { Log.Warning(Tag + "guest hit " + x); }
            return true;
        }

        static void AfterRemote(EntityAlive __instance, DamageResponse __0, Hit __state)
        {
            try
            {
                Finish(__instance, __0.Source, __state);
                // Vanilla does not echo damage to its sender; the shooter's client only knows its own weaker hit.
                if (__state != null && __state.Upgraded)
                    SingletonMonoBehaviour<ConnectionManager>.Instance.SendPackage(
                        NetPackageManager.GetPackage<NetPackageDamageEntity>().Setup(__instance.entityId, __0), false, __state.Shooter);
            }
            catch (Exception x) { Log.Warning(Tag + "guest hit end " + x); }
        }

        // K6: a stone landing on a block draws the birds right there to the sound, not to the shooter.
        internal static void Landed(World world, Vector3 pos, string surface)
        {
            float r = KadaRules.LureRadius(surface);
            if (!Host || r <= 0) return;
            var list = world.Entities.list;
            for (int i = 0; i < list.Count; i++)
            {
                var v = list[i] as EntityVulture;
                if (v == null || v.IsDead() || (v.position - pos).sqrMagnitude > r * r) continue;
                if (v.GetAttackTarget() != null || v.currentTarget != null) continue;
                bool slept = v.IsSleeping;
                Alarm.Hush = v.entityId;
                v.IsSleeperPassive = false;
                v.ConditionalTriggerSleeperWakeUp();
                Alarm.Hush = -1;
                v.StartHome(pos + Vector3.up * .5f);
                v.homeSeekDelay = int.MaxValue;   // keep the impact point instead of steering home
                Log.Out(Tag + "lured bird=" + v.entityId + " surface=" + surface + " slept=" + slept);
            }
        }
    }
}
