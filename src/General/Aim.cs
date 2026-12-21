using System;
using System.Text;
using HitchcocksBirds.Core;
using UnityEngine;

namespace HitchcocksBirds.General
{
    // Trial diagnostics only (HB_E1A=1): once per second the local player's eye/yaw/pitch and the chest
    // positions of live general-path birds and giants within 120 m, same format as E1d.6 so tools/gui/aim.py works.
    internal static class Aim
    {
        static readonly bool Enabled = Environment.GetEnvironmentVariable("HB_E1A") == "1";
        static double next;

        static string V(Vector3 v) { return v.ToString("0.0").Replace(" ", ""); }

        static bool Giant(EntityAlive a)
        {
            EntityClass ec;
            return a is EntityVulture && EntityClass.list.TryGetValue(a.entityClass, out ec) && Tiers.IsGiant(ec.entityClassName);
        }

        internal static void Update(World w, double now)
        {
            if (!Enabled || now < next) return;
            next = now + 1;
            var player = w.GetPrimaryPlayer();
            if (player == null) return;
            var line = new StringBuilder("[HB.E3] aim eye=");
            line.Append(V(player.getHeadPosition())).Append(" yaw=").Append(player.rotation.y.ToString("0.0"))
                .Append(" pitch=").Append(player.rotation.x.ToString("0.0")).Append(" birds=");
            foreach (var e in w.Entities.list)
            {
                var a = e as EntityAlive;
                SlotKey slot;
                if (a == null || a.IsDead() || (!Poi.Registry.SlotOf(a.entityId, out slot) && !Giant(a))) continue;
                if ((a.position - player.position).sqrMagnitude > 120f * 120f) continue;
                line.Append(a.entityId).Append('@').Append(V(a.getChestPosition())).Append(';');
            }
            Log.Out(line.ToString());
        }
    }
}
