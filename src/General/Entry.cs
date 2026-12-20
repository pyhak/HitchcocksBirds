using System;
using System.Collections.Generic;
using HitchcocksBirds.Core;
using UnityEngine;

namespace HitchcocksBirds.General
{
    // E4.4 (opt-in HB_ENTRY=1, general path): a bird of ours whose player target stays out of sight
    // (sheltered) picks a reachable glass opening (GlassEntry), flies to the outside cell, hits the glass
    // through the normal block damage pipeline (Block.DamageBlock, bird as damaging entity), checks the
    // opening, flies through and hands back to vanilla AI. Never damages non-glass blocks. Aborts on
    // lost target, damage taken during the approach, blocked/changed opening, timeout.
    internal static class Entry
    {
        const string Tag = "[HB.E4.4] ";
        internal static readonly bool Enabled = Environment.GetEnvironmentVariable("HB_ENTRY") == "1";
        enum Phase { Watch, Approach, Break }

        sealed class State
        {
            internal Phase Phase;
            internal double HiddenSince = -1, Started, NextHit, RetryAt;
            internal EntryPlan Plan;
        }

        static readonly Dictionary<int, State> states = new Dictionary<int, State>();

        static Vector3 Mid(Cell c) { return new Vector3(c.X + .5f, c.Y + .1f, c.Z + .5f); }
        static Cell CellOf(Vector3 v) { return new Cell(Mathf.FloorToInt(v.x), Mathf.FloorToInt(v.y), Mathf.FloorToInt(v.z)); }

        static bool Sees(EntityAlive b, EntityAlive target)
        {
            var from = b.getChestPosition() - Origin.position;
            var to = target.getHeadPosition() - Origin.position;
            RaycastHit hit;
            if (!Physics.Linecast(from, to, out hit, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return true;
            return (hit.point - to).sqrMagnitude < 1f;
        }

        static void Abort(EntityAlive b, State s, string reason, double now)
        {
            s.Phase = Phase.Watch;
            s.HiddenSince = -1;
            s.RetryAt = now + 10;
            Log.Out(Tag + "abort id=" + b.entityId + " reason=" + reason);
        }

        // false: this tick is ours (skip vanilla updateTasks).
        internal static bool Tick(EntityAlive b)
        {
            if (!Enabled) return true;
            SlotKey slot;
            if (b.IsDead() || b.IsSleeping || !Poi.Registry.SlotOf(b.entityId, out slot)) { states.Remove(b.entityId); return true; }
            double now = Time.timeAsDouble;
            State s;
            if (!states.TryGetValue(b.entityId, out s)) states[b.entityId] = s = new State();
            var target = b.GetAttackTarget() as EntityPlayer;
            if (target == null || target.IsDead())
            {
                if (s.Phase != Phase.Watch) Abort(b, s, "target-lost", now);
                return true;
            }
            var voxels = new WorldVoxels(b.world);
            switch (s.Phase)
            {
                case Phase.Approach:
                    Abort(b, s, "approach-ended", now);   // flight ended without reaching the window
                    return true;
                case Phase.Break:
                    if (now - s.Started > Tuning.Default.EntryTimeout) { Abort(b, s, "timeout", now); return true; }
                    b.motion = Vector3.zero;
                    b.SetPosition(Mid(s.Plan.Outside));
                    if (!GlassEntry.GlassLeft(voxels, s.Plan))
                    {
                        if (!GlassEntry.Open(voxels, s.Plan)) { Abort(b, s, "opening-blocked", now); return true; }
                        Log.Out(Tag + "through id=" + b.entityId + " glass=" + s.Plan.Glass[0]);
                        states.Remove(b.entityId);
                        Arrive.Begin(b, slot, new List<Cell> { s.Plan.Outside, s.Plan.Glass[0], s.Plan.Inside }, "entry-through",
                            bird => Log.Out(Tag + "inside id=" + bird.entityId));
                        return false;
                    }
                    if (now >= s.NextHit)
                    {
                        s.NextHit = now + 1;
                        foreach (var g in s.Plan.Glass)
                        {
                            if (voxels.Get(g.X, g.Y, g.Z) != Vox.Glass) continue;
                            var pos = new Vector3i(g.X, g.Y, g.Z);
                            var bv = b.world.GetBlock(pos);
                            bv.Block.DamageBlock(b.world, pos, bv, Tuning.Default.GlassDamage, b.entityId, new ItemActionAttack.AttackHitInfo(), false, false);
                            break;
                        }
                    }
                    return false;
            }
            if (now < s.RetryAt) return true;
            if (Sees(b, target)) { s.HiddenSince = -1; return true; }
            if (s.HiddenSince < 0) { s.HiddenSince = now; return true; }
            if (now - s.HiddenSince < Tuning.Default.EntryDelay) return true;
            EntryPlan plan;
            if (!GlassEntry.Plan(voxels, CellOf(b.position + Vector3.up * .2f), CellOf(target.position), out plan))
            {
                s.RetryAt = now + 10;
                Log.Out(Tag + "none id=" + b.entityId + " target=" + target.entityId);
                return true;
            }
            s.Plan = plan;
            s.Phase = Phase.Approach;
            Log.Out(Tag + "plan id=" + b.entityId + " glass=" + plan.Glass[0] + " panes=" + plan.Glass.Count + " outside=" + plan.Outside);
            Arrive.Begin(b, slot, plan.Approach, "entry", bird =>
            {
                s.Phase = Phase.Break;
                s.Started = Time.timeAsDouble;
                s.NextHit = s.Started;
            });
            return false;
        }
    }
}
