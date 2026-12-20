using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace HitchcocksBirds.General
{
    // Alpha step 4: evidence for bird attacks (installed with bloodmoon, own fail-closed patch group).
    //  shot: a bird fired a projectile (class of the projectile item);
    //  hit:  a bird's attack resolved (melee hand or projectile item) on a block (name, HP before -> after)
    //        or an entity (class, health before -> after).
    // Logging only: no behaviour change. At most LinesPerMinute detail lines, plus a per-minute summary
    // "[HB.ATK] minute shots=… hits=… (item:target counts)" that is never dropped.
    internal static class AttackLog
    {
        const string Tag = "[HB.ATK] ";
        const int LinesPerMinute = 40;
        static int lines;
        static float minuteStart = -1;
        static readonly Dictionary<string, int> counts = new Dictionary<string, int>();
        static readonly HashSet<string> firstDamage = new HashSet<string>();
        [ThreadStatic] static ProjectileMoveScript projectile;

        static void Count(string key)
        {
            Roll();
            int n;
            counts.TryGetValue(key, out n);
            counts[key] = n + 1;
        }

        static void Roll()
        {
            float now = Time.realtimeSinceStartup;
            if (minuteStart < 0) minuteStart = now;
            if (now - minuteStart < 60f) return;
            if (counts.Count > 0)
            {
                var sb = new System.Text.StringBuilder(Tag + "minute");
                var keys = new System.Collections.Generic.List<string>(counts.Keys);
                keys.Sort(StringComparer.Ordinal);
                foreach (var k in keys) sb.Append(' ').Append(k).Append('=').Append(counts[k]);
                Log.Out(sb.ToString());
            }
            counts.Clear();
            firstDamage.Clear();
            lines = 0;
            minuteStart = now;
        }

        internal static void Install(Harmony harmony)
        {
            var fire = AccessTools.Method(typeof(ProjectileMoveScript), "Fire");
            var hit = AccessTools.Method(typeof(ItemActionAttack), "Hit");
            var collision = AccessTools.Method(typeof(ProjectileMoveScript), "checkCollision");
            var explosion = AccessTools.Method(typeof(GameManager), "ExplosionClient");
            if (fire == null || hit == null || collision == null || explosion == null) throw new MissingMethodException("bird attack audit hooks");
            harmony.Patch(fire, postfix: new HarmonyMethod(typeof(AttackLog), nameof(Fired)));
            harmony.Patch(hit, prefix: new HarmonyMethod(typeof(AttackLog), nameof(Before)),
                postfix: new HarmonyMethod(typeof(AttackLog), nameof(After)));
            harmony.Patch(collision, prefix: new HarmonyMethod(typeof(AttackLog), nameof(CollisionStart)),
                finalizer: new HarmonyMethod(typeof(AttackLog), nameof(CollisionEnd)));
            harmony.Patch(explosion, prefix: new HarmonyMethod(typeof(AttackLog), nameof(BeforeExplosion)),
                postfix: new HarmonyMethod(typeof(AttackLog), nameof(AfterExplosion)));
            Log.Out(Tag + "ready projectile identity, direct hits and explosion block HP");
        }

        static bool Budget() { Roll(); return lines++ < LinesPerMinute; }

        static void Fired(ProjectileMoveScript __instance, Entity _firingEntity)
        {
            try
            {
                if (!(_firingEntity is EntityVulture)) return;
                var item = __instance.itemProjectile != null ? __instance.itemProjectile.Name : "?";
                Count("shot:" + item);
                if (!Budget()) return;
                Log.Out(Tag + "shot id=" + _firingEntity.entityId + " class=" + EntityClass.list[_firingEntity.entityClass].entityClassName +
                        " projectile=" + item + " at=" + _firingEntity.position.ToString("0"));
            }
            catch (Exception e) { Log.Warning(Tag + "shot log failed " + e.Message); }
        }

        // checkCollision passes the launcher as ItemActionAttack.Hit's damagingItemValue. Preserve the
        // actual ammo identity for the synchronous hit/explosion calls, including nested collisions.
        static void CollisionStart(ProjectileMoveScript __instance, out ProjectileMoveScript __state)
        {
            __state = projectile;
            projectile = __instance.firingEntity is EntityVulture ? __instance : null;
        }

        static Exception CollisionEnd(ProjectileMoveScript __state, Exception __exception)
        {
            projectile = __state;
            return __exception;
        }

        struct Seen
        {
            internal bool Bird, Block, Projectile;
            internal Vector3i Pos;
            internal int Hp, Type, Target;
            internal string Item;
        }

        static string Ammo(int attacker)
        {
            return projectile != null && projectile.ProjectileOwnerID == attacker && projectile.itemProjectile != null
                ? projectile.itemProjectile.Name : null;
        }

        static Seen BlockBefore(World w, Vector3i pos, string item, bool ranged)
        {
            var bv = w.GetBlock(pos);
            if (bv.ischild)
            {
                pos = new Vector3i(pos.x + bv.parentx, pos.y + bv.parenty, pos.z + bv.parentz);
                bv = w.GetBlock(pos);
            }
            return new Seen { Bird = true, Block = true, Projectile = ranged, Pos = pos, Type = bv.type,
                Hp = bv.Block.MaxDamage - bv.damage, Item = item };
        }

        static void BeforeExplosion(int __6, List<BlockChangeInfo> __7, out List<Seen> __state)
        {
            __state = null;
            try
            {
                var ammo = Ammo(__6);
                var w = GameManager.Instance != null ? GameManager.Instance.World : null;
                if (ammo == null || w == null || w.IsRemote() || __7 == null) return;
                __state = new List<Seen>();
                var seen = new HashSet<Vector3i>();
                foreach (var change in __7)
                {
                    Vector3i pos;
                    if (!change.blockValueRef.TryGetBlockPos(out pos) || w.GetBlock(pos).isair) continue;
                    var block = BlockBefore(w, pos, ammo, true);
                    if (seen.Add(block.Pos)) __state.Add(block);
                }
            }
            catch (Exception e) { Log.Warning(Tag + "explosion before failed " + e.Message); __state = null; }
        }

        static void AfterExplosion(int __6, List<Seen> __state)
        {
            if (__state == null) return;
            foreach (var block in __state) Report(__6, block, "explosion");
        }

        static void Before(WorldRayHitInfo hitInfo, int _attackerEntityId, ItemValue damagingItemValue, out Seen __state)
        {
            __state = default(Seen);
            try
            {
                var w = GameManager.Instance != null ? GameManager.Instance.World : null;
                if (w == null || w.IsRemote() || hitInfo == null) return;
                string ammo = Ammo(_attackerEntityId);
                if (ammo == null && !(w.GetEntity(_attackerEntityId) is EntityVulture)) return;
                __state.Bird = true;
                __state.Projectile = ammo != null;
                __state.Item = ammo ?? (damagingItemValue != null && damagingItemValue.ItemClass != null ? damagingItemValue.ItemClass.Name : "hand");
                var target = ItemActionAttack.FindHitEntity(hitInfo) as EntityAlive;
                if (target != null) { __state.Target = target.entityId; __state.Hp = target.Health; return; }
                if (!GameUtils.IsBlockOrTerrain(hitInfo.tag)) return;
                __state = BlockBefore(w, hitInfo.hit.blockPos, __state.Item, __state.Projectile);
            }
            catch (Exception) { __state.Bird = false; }
        }

        static void After(int _attackerEntityId, Seen __state) { Report(_attackerEntityId, __state, "hit"); }

        static void Report(int attacker, Seen state, string path)
        {
            try
            {
                if (!state.Bird) return;
                string targetKind = state.Block ? "block" : state.Target != 0 ? "entity" : "miss";
                Count(path + ":" + state.Item + ":" + targetKind);
                var w = GameManager.Instance.World;
                string what;
                bool damaged = false;
                if (state.Block)
                {
                    var now = w.GetBlock(state.Pos);
                    int hp = now.Block.MaxDamage - now.damage;
                    damaged = now.type != state.Type || hp < state.Hp;
                    what = "block=" + Block.list[state.Type].GetBlockName() + " at=" + state.Pos + " hp=" + state.Hp + "->" +
                           (now.type == state.Type ? hp.ToString() : now.Block.GetBlockName());
                }
                else if (state.Target != 0)
                {
                    var t = w.GetEntity(state.Target) as EntityAlive;
                    damaged = t != null && t.Health < state.Hp;
                    what = "entity=" + (t != null ? EntityClass.list[t.entityClass].entityClassName : "?") + " id=" + state.Target +
                           " health=" + state.Hp + "->" + (t != null ? t.Health.ToString() : "gone");
                }
                else what = "miss";
                string damageKey = "damage:" + state.Item + ":" + targetKind;
                if (damaged) Count(damageKey);
                // Always retain one real projectile HP delta per ammo/target/minute, even if shot details
                // used the normal log quota. Summary counts include every observed hit and damage event.
                bool first = damaged && state.Projectile && firstDamage.Add(damageKey);
                if (!Budget() && !first) return;
                var source = w.GetEntity(attacker);
                string cls = source != null ? EntityClass.list[source.entityClass].entityClassName : "?";
                Log.Out(Tag + path + " id=" + attacker + " class=" + cls + " item=" + state.Item + " ranged=" + state.Projectile +
                    " damaged=" + damaged + " " + what);
            }
            catch (Exception e) { Log.Warning(Tag + "hit log failed " + e.Message); }
        }
    }
}
