using System;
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
        static readonly System.Collections.Generic.Dictionary<string, int> counts = new System.Collections.Generic.Dictionary<string, int>();

        static void Count(string key)
        {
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
            lines = 0;
            minuteStart = now;
        }

        internal static void Install(Harmony harmony)
        {
            var fire = AccessTools.Method(typeof(ProjectileMoveScript), "Fire");
            var hit = AccessTools.Method(typeof(ItemActionAttack), "Hit");
            if (fire == null || hit == null) throw new MissingMethodException("ProjectileMoveScript.Fire / ItemActionAttack.Hit");
            harmony.Patch(fire, postfix: new HarmonyMethod(typeof(AttackLog), nameof(Fired)));
            harmony.Patch(hit, prefix: new HarmonyMethod(typeof(AttackLog), nameof(Before)),
                postfix: new HarmonyMethod(typeof(AttackLog), nameof(After)));
            Log.Out(Tag + "ready");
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

        struct Seen { internal bool Bird, Block; internal Vector3i Pos; internal int Hp, Type, Target; internal string Item; }

        static void Before(WorldRayHitInfo hitInfo, int _attackerEntityId, ItemValue damagingItemValue, out Seen __state)
        {
            __state = default(Seen);
            try
            {
                var w = GameManager.Instance != null ? GameManager.Instance.World : null;
                if (w == null || hitInfo == null || !(w.GetEntity(_attackerEntityId) is EntityVulture)) return;
                __state.Bird = true;
                __state.Item = damagingItemValue != null && damagingItemValue.ItemClass != null ? damagingItemValue.ItemClass.Name : "hand";
                var target = ItemActionAttack.FindHitEntity(hitInfo) as EntityAlive;
                if (target != null) { __state.Target = target.entityId; __state.Hp = target.Health; return; }
                if (!GameUtils.IsBlockOrTerrain(hitInfo.tag)) return;
                __state.Block = true;
                __state.Pos = hitInfo.hit.blockPos;
                var bv = w.GetBlock(__state.Pos);
                __state.Type = bv.type;
                __state.Hp = bv.Block.MaxDamage - bv.damage;
            }
            catch (Exception) { __state.Bird = false; }
        }

        static void After(int _attackerEntityId, Seen __state)
        {
            try
            {
                if (!__state.Bird) return;
                Count("hit:" + __state.Item + ":" + (__state.Block ? "block" : __state.Target != 0 ? "entity" : "miss"));
                if (!Budget()) return;
                var w = GameManager.Instance.World;
                string what;
                if (__state.Block)
                {
                    var now = w.GetBlock(__state.Pos);
                    what = "block=" + Block.list[__state.Type].GetBlockName() + " at=" + __state.Pos + " hp=" + __state.Hp + "->" +
                           (now.type == __state.Type ? (now.Block.MaxDamage - now.damage).ToString() : now.Block.GetBlockName());
                }
                else if (__state.Target != 0)
                {
                    var t = w.GetEntity(__state.Target) as EntityAlive;
                    what = "entity=" + (t != null ? EntityClass.list[t.entityClass].entityClassName : "?") + " id=" + __state.Target +
                           " health=" + __state.Hp + "->" + (t != null ? t.Health.ToString() : "gone");
                }
                else what = "miss";
                Log.Out(Tag + "hit id=" + _attackerEntityId + " item=" + __state.Item + " " + what);
            }
            catch (Exception e) { Log.Warning(Tag + "hit log failed " + e.Message); }
        }
    }
}
