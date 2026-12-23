using HitchcocksBirds.Core;
using UnityEngine;

namespace HitchcocksBirds.Kada
{
    // Our model on the held, dropped or previewed item. The vanilla bow prefab underneath supplies only the
    // attachment and animator base; its renderers never draw.
    public class KadaView : MonoBehaviour
    {
        KadaPose pose;
        KadaType type;
        KadaModel model;
        int draw, release;
        Transform pouch;
        AudioSource sound;
        SkinnedMeshRenderer skin;
        float held = -1;

        internal static KadaView Of(ItemActionHbKada.Data d)
        {
            var m = d.invData.model;
            return m != null ? m.GetComponentInChildren<KadaView>(true) : null;
        }

        internal static void Build(GameObject item, KadaType type)
        {
            if (item.GetComponentInChildren<KadaView>(true) != null) return;
            var model = KadaModel.Of(type);
            // Hidden, never destroyed: Destroy works at the end of the frame, but a dropped item (EntityItem.createMesh)
            // lists its renderers in this frame and sets "enabled" on every one of them from then on.
            foreach (var g in item.GetComponentsInChildren<LODGroup>(true)) g.enabled = false;
            foreach (var r in item.GetComponentsInChildren<Renderer>(true)) r.forceRenderingOff = true;
            var old = item.transform.FindInChilds("ProjectileJoint");
            if (old != null) old.name = "BowJoint";
            var box = item.GetComponent<BoxCollider>();
            if (box != null) { box.center = new Vector3(0, .055f, 0); box.size = new Vector3(.13f, .24f, .06f); }

            var go = new GameObject("HB_Kada");
            go.layer = item.layer;
            go.transform.SetParent(item.transform, false);
            var skin = go.AddComponent<SkinnedMeshRenderer>();
            skin.sharedMesh = model.Mesh;
            skin.sharedMaterial = model.Material;
            skin.localBounds = model.Bounds;
            skin.updateWhenOffscreen = false;
            var joint = new GameObject("ProjectileJoint").transform;
            joint.gameObject.layer = item.layer;
            joint.SetParent(go.transform, false);
            var v = go.AddComponent<KadaView>();
            v.type = type;
            v.model = model;
            v.draw = KadaPose.Find(model.Mesh, "Draw");
            v.release = KadaPose.Find(model.Mesh, "Release");
            v.skin = skin;
            v.pouch = joint;
            v.pose = new KadaPose(go);
            v.Follow();
        }

        internal void Draw()
        {
            held = 0;
            pose.SetDraw(0);
            Quiet();
            sound = KadaAudio.Attach("HB_Draw", transform, .35f, 8);
        }

        internal void Hold(float seconds) { held = seconds; }

        internal void Fire()
        {
            if (held < 0) pose.SetDraw(1);
            held = -1;
            pose.Fired();
            Quiet();
            KadaAudio.Snap(transform.position + Origin.position);
        }

        // Also arrives right after a shot: the release swing must then run on.
        internal void Cancel()
        {
            if (held < 0) return;
            held = -1;
            pose.Cancel();
            Quiet();
        }

        void Quiet() { if (sound != null) Destroy(sound); sound = null; }

        void OnDisable() { if (pose != null) Cancel(); Lower(); }

        void LateUpdate()
        {
            if (pose == null) return;
            if (held >= 0) { held += Time.deltaTime; pose.SetDraw(type.Strain(held)); }
            else pose.Tick(Time.deltaTime);
            Follow();
            Raise();
        }

        // The vanilla bow rests below the screen; a slingshot is short, so the arm rests higher in first person.
        internal static Vector3 Lift = new Vector3(-.07f, .17f, 0);
        vp_FPWeapon arm;

        void Raise()
        {
            KadaTrial.Poll();
            var me = gameObject.layer == 10 ? GetComponentInParent<EntityPlayerLocal>() : null;
            if (me == null || !me.bFirstPersonView) { Lower(); return; }
            arm = me.m_vp_FPWeapon;
            if (arm == null || arm.m_PositionSpring == null) return;
            bool rest = held < 0 && !me.AimingGun;
            arm.m_PositionSpring.RestState = arm.PositionOffset - arm.PositionPivot + (rest ? Lift : Vector3.zero);
        }

        void Lower()
        {
            if (arm != null && arm.m_PositionSpring != null) arm.m_PositionSpring.RestState = arm.PositionOffset - arm.PositionPivot;
            arm = null;
        }

        // The loaded stone sits in the pouch, which moves by blend shape only.
        void Follow()
        {
            pouch.localPosition = model.Pouch + model.DrawShift * (skin.GetBlendShapeWeight(draw) / 100f)
                + model.ReleaseShift * (skin.GetBlendShapeWeight(release) / 100f);
        }
    }
}
