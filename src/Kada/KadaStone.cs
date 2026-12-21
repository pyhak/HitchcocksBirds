using HitchcocksBirds.Core;
using UnityEngine;

namespace HitchcocksBirds.Kada
{
    // The flying stone or ball. Every peer simulates it (vanilla projectile); only the shooter's own client applies damage.
    // Vanilla impact sounds and their AI noise are off: blocks are heard locally, bird hits by the host's cue.
    public class KadaStone : ProjectileMoveScript
    {
        internal const string Item = "hbKadaStone", ShotKey = "hbShot";
        float scale;

        internal static Transform Create(ItemActionLauncher.ItemActionDataLauncher data, Vector3 offset)
        {
            var holder = data.invData.holdingEntity;
            var item = ItemClass.GetItemClass(Item);
            data.lastAttackStrainPercent = data.strainPercent;
            var value = new ItemValue(item.Id);
            var handle = item.CloneModel(value, null);
            var t = handle.Instance.transform;
            if (!data.projectileJointT && data.invData.model != null) data.projectileJointT = data.invData.model.FindInChilds("ProjectileJoint");
            var parent = data.projectileJointT ? data.projectileJointT : holder.emodel.GetRightHandTransform();
            t.SetParent(parent, false);
            t.localPosition = offset;
            t.localRotation = Quaternion.identity;
            t.localScale = Vector3.one * .65f;   // the vanilla rock mesh is about 4 cm; a pouch stone is about 2.5 cm
            Utils.SetLayerRecursively(t.gameObject, parent ? parent.gameObject.layer : 0);
            foreach (var c in t.GetComponentsInChildren<Collider>(true)) c.enabled = false;
            var s = t.gameObject.AddComponent<KadaStone>();
            s.itemProjectile = item;
            s.itemValueProjectile = value;
            s.itemValueLauncher = holder.inventory.holdingItemItemValue;
            s.itemActionProjectile = (ItemActionProjectile)item.Actions[0];
            s.ProjectileOwnerID = holder.entityId;
            s.actionData = data;
            s.assetHandle = handle;
            var action = data.invData.item.Actions[0] as ItemActionHbKada;
            if (action != null) KadaBall.Dress(t, action.Kada.Ammo[action.Kada.AmmoIndex(s.itemValueLauncher.SelectedAmmoTypeIndex)]);
            t.gameObject.SetActive(true);
            return t;
        }

        internal void Launched(KadaType type, int ammo, float drawn, int shot)
        {
            KadaBall.Dress(transform, type.Ammo[ammo]);   // a peer may not have seen the last ammo change
            scale = type.DamageScale(ammo, drawn);
            velocity *= type.SpeedScale(drawn);
            gravity *= type.Ammo[ammo].Gravity;
            velocity = KadaTrial.Aim(isOnIdealPos ? previousPosition : idealPosition, velocity, gravity);
            // The shot number travels to the host inside the vanilla damage package.
            itemValueLauncher = itemValueLauncher.Clone();
            itemValueLauncher.SetMetadata(ShotKey, shot);
            KadaAudio.Attach("HB_Flight", transform, .25f, 12);
        }

        public override void checkCollision()
        {
            var gm = GameManager.Instance;
            var world = gm != null ? gm.World : null;
            if (world == null) return;
            var at = isOnIdealPos ? transform.position + Origin.position : idealPosition;
            var dir = at - previousPosition;
            float length = dir.magnitude;
            if (length < .04f) return;
            var ray = new Ray(previousPosition, dir);
            previousPosition = at;
            var shooter = firingEntity as EntityAlive;
            int layer = -1;
            if (shooter && shooter.emodel) { layer = shooter.GetModelLayer(); shooter.SetModelLayer(2); }
            float back = radius + collisionStartBack;
            ray.origin -= ray.direction * back;
            bool any = Voxel.Raycast(world, ray, length + back, -538751005, hitMask, radius);
            collisionStartBack = .1f;
            if (layer >= 0) shooter.SetModelLayer(layer);
            var hit = Voxel.voxelRayHitInfo;
            if (!any) return;
            bool block = GameUtils.IsBlockOrTerrain(hit.tag);
            if (!block && !hit.tag.StartsWith("E_")) return;
            var pos = hit.hit.pos;
            var target = block ? null : ItemActionAttack.FindHitEntity(hit) as EntityAlive;
            string surface = block ? Surface(hit) : "organic";
            if (KadaTrial.On) Log.Out("[HB.KADA] trial impact tag=" + hit.tag + " at=" + pos.ToString("0.00") + " surface=" + surface + " time=" + stateTime.ToString("0.00") + (block ? " block=" + hit.hit.blockValue.Block.GetBlockName() : ""));
            if (shooter && !shooter.isEntityRemote) Damage(world, shooter, target, hit);
            if (!GameManager.IsDedicatedServer)
            {
                string fx = "impact_stone_on_" + surface;
                if (ParticleEffect.IsAvailable(fx))
                    gm.SpawnParticleEffectClient(new ParticleEffect(fx, pos, Quaternion.LookRotation(-dir), world.GetLightBrightness(World.worldToBlockPos(pos)), Color.white), ProjectileOwnerID, false, true);
                if (block) KadaAudio.Block(surface, pos);
                else if (!(target is EntityVulture)) KadaAudio.Bird(pos);
            }
            if (block) KadaHost.Landed(world, pos, surface);
            SetState(State.Dead);
        }

        static string Surface(WorldRayHitInfo hit)
        {
            var b = hit.fmcHit.blockValue.Block;
            var m = b != null ? b.GetMaterialForSide(hit.fmcHit.blockValue, hit.fmcHit.blockFace) : null;
            return m != null ? m.SurfaceCategory : null;
        }

        void Damage(World world, EntityAlive shooter, EntityAlive target, WorldRayHitInfo hit)
        {
            shooter.MinEventContext.Other = target;
            float block = itemActionProjectile.GetDamageBlock(itemValueLauncher, ItemActionAttack.GetBlockHit(world, hit), shooter);
            float entity = itemActionProjectile.GetDamageEntity(itemValueLauncher, shooter) * scale * ItemActionAttack.RangedDamagePercent;
            if (KadaTrial.Guest && target) { KadaTrial.GuestHit(world, target, hit, itemValueLauncher, (int)entity); return; }
            // Flags: 1 = refresh the toolbelt, 8 = no vanilla impact particle and sound. No dismember chance:
            // it would kill on a head hit outside the kada's own odds.
            ItemActionAttack.Hit(hit, ProjectileOwnerID, EnumDamageTypes.Piercing, block, entity, 1f, 1f, 0f, 0f,
                itemProjectile.MadeOfMaterial.SurfaceCategory, itemActionProjectile.GetDamageMultiplier(), getBuffActions(),
                new ItemActionAttack.AttackHitInfo { WeaponTypeTag = ItemActionAttack.RangedTag }, 1 | 8, 0, 0f, null, null,
                ItemActionAttack.EnumAttackMode.RealNoHarvesting, null, -1, itemValueLauncher, false, ItemActionAttack.RangedDamagePercent == 0f);
            if (!target) shooter.FireEvent(MinEventTypes.onSelfPrimaryActionMissEntity);
        }
    }
}
