using System;
using UnityEngine;

namespace HitchcocksBirds.Kada
{
    // One instance per held model. Feed from the item's native draw and firing events.
    // No item consumption, hit detection, or RPCs are performed by the view.
    public sealed class KadaPose
    {
        readonly SkinnedMeshRenderer skin;
        readonly int draw, release;
        float charge, elapsed = -1;
        public float Charge { get { return charge; } }
        public const float FullDrawSeconds = 1.2f;
        public KadaPose(GameObject model)
        {
            skin = model.GetComponentInChildren<SkinnedMeshRenderer>(true);
            if (!skin || !skin.sharedMesh) throw new ArgumentException("Missing kada renderer");
            draw = Find(skin.sharedMesh, "Draw");
            release = Find(skin.sharedMesh, "Release");
            Cancel();
        }
        public static int Find(Mesh m, string key)
        {
            for (int i = 0; i < m.blendShapeCount; ++i)
            {
                string name = m.GetBlendShapeName(i);
                if (name == key || name.EndsWith("." + key, StringComparison.Ordinal)) return i;
            }
            throw new ArgumentException("Missing shape " + key);
        }
        void Pose(float d, float r)
        {
            skin.SetBlendShapeWeight(draw, d * 100f);
            skin.SetBlendShapeWeight(release, r * 100f);
        }
        public void SetDraw(float normalized)
        {
            elapsed = -1; charge = Mathf.Clamp01(normalized); Pose(charge, 0);
        }
        public void Cancel() { SetDraw(0); }
        public void Fired() { if (elapsed < 0 && charge > 0) elapsed = 0; }
        static readonly float[] TimeKeys = {0, 4, 8, 12, 17, 22};
        static readonly float[] DrawKeys = {1, 0, .08f, 0, .025f, 0};
        static readonly float[] SnapKeys = {0, 1, 0, .26f, 0, 0};
        public void Tick(float seconds)
        {
            if (elapsed < 0 || !skin) return;
            elapsed += Mathf.Max(0, seconds);
            float f = elapsed * 30;
            for (int i = 1; i < TimeKeys.Length; ++i)
            {
                if (f >= TimeKeys[i]) continue;
                float t = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(TimeKeys[i-1], TimeKeys[i], f));
                Pose(charge * Mathf.Lerp(DrawKeys[i-1], DrawKeys[i], t),
                     charge * Mathf.Lerp(SnapKeys[i-1], SnapKeys[i], t));
                return;
            }
            Cancel();
        }
    }
}
