using HitchcocksBirds.Core;
using UnityEngine;
using UnityEngine.Scripting;

namespace HitchcocksBirds.Kada
{
    // The slingshot. Drawing, cancelling, loading one stone, ammo use and networking stay vanilla (the bow's
    // Catapult action); this class fixes the draw time, tags the effects packages and drives model and sound.
    [Preserve]
    public class ItemActionHbKada : ItemActionCatapult
    {
        public class Data : ItemActionDataCatapult
        {
            internal int Shot;
            internal Data(ItemInventoryData inv, int index) : base(inv, index) { }
        }

        static int shots;

        public override ItemActionData CreateModifierData(ItemInventoryData _invData, int _indexInEntityOfAction)
        {
            return new Data(_invData, _indexInEntityOfAction);
        }

        public override void OnModificationsChanged(ItemActionData _data)
        {
            base.OnModificationsChanged(_data);
            ((Data)_data).m_MaxStrainTime = KadaShot.FullDrawSeconds;
        }

        // A crafted or starter kada is empty: the first stone also comes from the bag.
        public override int GetInitialMeta(ItemValue _itemValue) { return 0; }

        // One stone type: the reload key cancels the draw instead of opening the ammo wheel.
        public override bool HasRadial() { return false; }

        public override void StartHolding(ItemActionData _actionData)
        {
            if (KadaMod.Ready) base.StartHolding(_actionData);
        }

        public override void ExecuteAction(ItemActionData _actionData, bool _bReleased)
        {
            if (!KadaMod.Ready) return;
            var d = (Data)_actionData;
            if (!_bReleased)
            {
                // Still holding the button after a cancel must not start a new draw.
                var p = d.invData.holdingEntity as EntityPlayerLocal;
                if (d.m_bCanceled && p != null && !p.playerInput.Primary.WasPressed) return;
                d.m_bCanceled = false;
            }
            bool before = d.m_bActivated;
            base.ExecuteAction(_actionData, _bReleased);
            if (!before && d.m_bActivated)
                GameManager.Instance.ItemActionEffectsServer(d.invData.holdingEntity.entityId, d.invData.slotIdx, d.indexInEntityOfAction,
                    0, Vector3.zero, Vector3.zero, KadaWire.Encode(KadaMessage.Draw, 0, 0));
        }

        public override void OnHoldingUpdate(ItemActionData _actionData)
        {
            if (!KadaMod.Ready) return;
            base.OnHoldingUpdate(_actionData);
            var d = (Data)_actionData;
            if (!d.m_bActivated) return;
            var view = KadaView.Of(d);   // the model may be rebuilt in mid-draw (camera switch)
            if (view != null) view.Hold(Time.time - d.m_ActivateTime);
        }

        public override int getUserData(ItemActionData _actionData)
        {
            var d = (Data)_actionData;
            d.Shot = ++shots & 0xffff;
            return KadaWire.Encode(KadaMessage.Fire, Time.time - d.m_ActivateTime, d.Shot);
        }

        public override void ItemActionEffects(GameManager _gameManager, ItemActionData _actionData, int _firingState,
            Vector3 _startPos, Vector3 _direction, int _userData = 0)
        {
            if (!KadaMod.Ready || GameManager.Instance.IsPaused()) return;
            var d = (Data)_actionData;
            int shooter = d.invData.holdingEntity.entityId;
            var view = KadaView.Of(d);
            var kind = KadaWire.Kind(_userData);
            if (_firingState == 0)
            {
                base.ItemActionEffects(_gameManager, _actionData, _firingState, _startPos, _direction, _userData);
                if (kind == KadaMessage.Draw) { KadaHost.Draw(shooter); if (view != null) view.Draw(); }
                else { KadaHost.Cancel(shooter); if (view != null) view.Cancel(); }
                return;
            }
            float held = KadaWire.Held(_userData);
            // A peer that never saw the reload still shows (and the host still follows) the stone.
            if (d.projectileTs.Count == 0) d.projectileTs.Add(instantiateProjectile(d));
            var t = d.projectileTs[d.projectileTs.Count - 1];
            var stone = t != null ? t.GetComponent<KadaStone>() : null;
            KadaHost.Fire(shooter, KadaWire.Shot(_userData), held);
            base.ItemActionEffects(_gameManager, _actionData, _firingState, _startPos, _direction, _userData);
            if (stone != null) stone.Launched(KadaRules.Strain(held), KadaWire.Shot(_userData));
            KadaTrial.Poll();
            if (view != null) view.Fire();
        }
    }
}
