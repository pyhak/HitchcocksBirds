using System;
using System.Collections.Generic;
using HitchcocksBirds.Core;
using UnityEngine;

namespace HitchcocksBirds.General
{
    // E4.4 (opt-in HB_ENTRY=1, general path): a bird of ours whose player target stays out of sight
    // (sheltered) picks a reachable glass opening (GlassEntry), flies to the outside cell, hits the glass
    // through the normal block damage pipeline (Block.DamageBlock, bird as damaging entity), checks the
    // opening, flies through and hands back to vanilla AI. Roof entry and Blood Moon also target placed blocks. Aborts on
    // lost target, damage taken during the approach, blocked/changed opening, timeout.
    internal static class Entry
    {
        const string Tag = "[HB.E4.4] ";
        internal static bool Enabled { get { return (Config.Current.UseEntry || Config.Current.UseBloodMoon) && Arrive.Installed; } }
        const float VanillaVultureHealth = 30f;   // animalZombieVulture HealthMax (b16 entityclasses.xml)

        internal static bool BloodMoon(World w)
        {
            var d = w.aiDirector;
            return d != null && d.BloodMoonComponent != null && d.BloodMoonComponent.BloodMoonActive;
        }
        enum Phase { Watch, Approach, Break }

        sealed class State
        {
            internal Phase Phase;
            internal double HiddenSince = -1, Started, NextHit, RetryAt;
            internal EntryPlan Plan;
            internal int Hits, TargetId;
        }

        static readonly Dictionary<int, State> states = new Dictionary<int, State>();

        static Vector3 Mid(Cell c) { return new Vector3(c.X + .5f, c.Y + .1f, c.Z + .5f); }
        static Cell CellOf(Vector3 v) { return new Cell(Mathf.FloorToInt(v.x), Mathf.FloorToInt(v.y), Mathf.FloorToInt(v.z)); }

        internal static bool Sees(EntityAlive b, EntityAlive target)
        {
            var from = b.getChestPosition() - Origin.position;
            var to = target.getHeadPosition() - Origin.position;
            RaycastHit hit;
            if (!Physics.Linecast(from, to, out hit, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return true;
            return (hit.point - to).sqrMagnitude < 1f;
        }

        internal static void Forget(int id) { states.Remove(id); }

        // An entry (approach or break) is under way: the bird is still working on its target.
        internal static bool Busy(int id)
        {
            State s;
            return states.TryGetValue(id, out s) && s.Phase != Phase.Watch;
        }

        static void Abort(EntityAlive b, State s, string reason, double now)
        {
            s.Phase = Phase.Watch;
            s.HiddenSince = -1;
            s.RetryAt = now + 10;
            Log.Out(Tag + "abort id=" + b.entityId + " reason=" + reason);
        }

        const float LeaveRange = 40f;
        static double afterCheck;

        // R3 wave end: a Blood Moon bird keeps vanilla behaviour (it may still fight) but is despawned once no
        // player sees it and the nearest living player is LeaveRange away. Checked at most once a second per world.
        static bool AfterWave(EntityAlive b, double now)
        {
            states.Remove(b.entityId);
            if (now < afterCheck) return true;
            afterCheck = now + 0.05;
            float nearest = float.MaxValue;
            foreach (var pl in b.world.Players.list) if (pl != null && !pl.IsDead()) nearest = Mathf.Min(nearest, Vector3.Distance(pl.position, b.position));
            if (nearest < LeaveRange || Flocks.Visible(b.world, b.position)) return true;
            Sources.BloodMoonBirds.Remove(b.entityId);
            b.world.RemoveEntity(b.entityId, EnumRemoveEntityReason.Despawned);
            Log.Out(Tag + "wave over, despawned id=" + b.entityId + " nearest=" + nearest.ToString("0") + " left=" + Sources.BloodMoonBirds.Count);
            return false;
        }

        // false: this tick is ours (skip vanilla updateTasks).
        internal static bool Tick(EntityAlive b)
        {
            if (!Enabled) return true;
            SlotKey slot;
            bool slotted = Poi.Registry.SlotOf(b.entityId, out slot);
            bool raider = !slotted && Sources.BloodMoonBirds.Contains(b.entityId);
            if (b.IsDead() || b.IsSleeping || (!slotted && !raider)) { states.Remove(b.entityId); Sources.BloodMoonBirds.Remove(b.entityId); return true; }
            SlotKey? owner = slotted ? slot : (SlotKey?)null;
            double now = Time.timeAsDouble;
            if (raider && !BloodMoon(b.world)) return AfterWave(b, now);
            // The one-cell approach and window transit are only safe for normal birds.
            if (raider && Tiers.IsGiant(EntityClass.list[b.entityClass].entityClassName)) return true;
            State s;
            if (!states.TryGetValue(b.entityId, out s)) states[b.entityId] = s = new State();
            var target = b.GetAttackTarget() as EntityPlayer;
            if (raider && (target == null || target.IsDead())) target = BloodMoonRaid.Target(b);
            if (target == null || target.IsDead())
            {
                if (s.Phase != Phase.Watch) Abort(b, s, "target-lost", now);
                return true;
            }
            if (s.Phase != Phase.Watch && s.TargetId != target.entityId)
            {
                Abort(b, s, "target-changed", now);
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
                        // R5: what is in the opening now (air or a broken/opened block), never a whole wall.
                        var gap = s.Plan.Glass[0];
                        var now0 = b.world.GetBlock(new Vector3i(gap.X, gap.Y, gap.Z));
                        Log.Out(Tag + "through id=" + b.entityId + " glass=" + gap + " now=" + now0.Block.GetBlockName() +
                                " hits=" + s.Hits);
                        states.Remove(b.entityId);
                        Arrive.Begin(b, owner, new List<Cell> { s.Plan.Outside, s.Plan.Glass[0], s.Plan.Inside }, "entry-through",
                            bird => Log.Out(Tag + "inside id=" + bird.entityId));
                        return false;
                    }
                    if (now >= s.NextHit)
                    {
                        s.NextHit = now + 1;
                        foreach (var g in s.Plan.Glass)
                        {
                            var kind = voxels.Get(g.X, g.Y, g.Z);
                            if (kind != Vox.Glass && !(s.Plan.Structural && kind == Vox.Solid)) continue;
                            var pos = new Vector3i(g.X, g.Y, g.Z);
                            var bv = b.world.GetBlock(pos);
                            // Stage scaling for structures: vanilla-derived tier health ratio of the bird.
                            int damage = s.Plan.Structural
                                ? Mathf.RoundToInt(Tuning.Default.GlassDamage * Mathf.Max(1f, b.GetMaxHealth() / VanillaVultureHealth))
                                : Tuning.Default.GlassDamage;
                            int before = bv.Block.MaxDamage - bv.damage;
                            bv.Block.DamageBlock(b.world, pos, bv, damage, b.entityId, new ItemActionAttack.AttackHitInfo(), false, false);
                            var after = b.world.GetBlock(pos);
                            s.Hits++;
                            Log.Out(Tag + "hit id=" + b.entityId + " at=" + g + " block=" + bv.Block.GetBlockName() + " hp=" + before + "->" +
                                    (after.type == bv.type ? (after.Block.MaxDamage - after.damage).ToString() : after.Block.GetBlockName()) +
                                    " dmg=" + damage);
                            break;
                        }
                    }
                    return false;
            }
            if (now < s.RetryAt) return true;
            if (Sees(b, target)) { s.HiddenSince = -1; return true; }
            if (s.HiddenSince < 0) { s.HiddenSince = now; return true; }
            if (now - s.HiddenSince < Tuning.Default.EntryDelay) return true;
            EntryPlan plan = default(EntryPlan);
            var from = CellOf(b.position + Vector3.up * .2f);
            bool found = Config.Current.UseEntry && GlassEntry.Plan(voxels, from, CellOf(target.position), out plan);
            bool siege = Config.Current.UseBloodMoon && BloodMoon(b.world);
            bool overhead = Config.Current.UseEntry && Tuning.Default.RoofEntry && slotted &&
                from.Y >= target.position.y + 2 && Mathf.Abs(b.position.x - target.position.x) <= 5 &&
                Mathf.Abs(b.position.z - target.position.z) <= 5;
            if (!found && (siege || overhead))
                found = GlassEntry.Structure(voxels, c =>
                {
                    var bv = b.world.GetBlock(new Vector3i(c.X, c.Y, c.Z));
                    return bv.Block == null ? 0 : bv.Block.MaxDamage - bv.damage;
                }, from, CellOf(target.position), out plan, roofOnly: !siege);
            if (!found)
            {
                s.RetryAt = now + 10;
                Log.Out(Tag + "none id=" + b.entityId + " target=" + target.entityId);
                return true;
            }
            s.Plan = plan;
            s.TargetId = target.entityId;
            s.Phase = Phase.Approach;
            Log.Out(Tag + "plan id=" + b.entityId + (plan.Structural ? " structure=" : " glass=") + plan.Glass[0] + " blocks=" + plan.Glass.Count + " outside=" + plan.Outside);
            Arrive.Begin(b, owner, plan.Approach, "entry", bird =>
            {
                s.Phase = Phase.Break;
                s.Started = Time.timeAsDouble;
                s.NextHit = s.Started;
            });
            return false;
        }
    }
}
