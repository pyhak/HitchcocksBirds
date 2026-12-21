using HitchcocksBirds.Core;
using UnityEngine;

namespace HitchcocksBirds.Kada
{
    // Look of the loaded and flying ball: the vanilla rock for a stone, a plain metal sphere for the others.
    internal static class KadaBall
    {
        const string Name = "hbBall";
        static Mesh sphere;
        static Material iron, steel;

        internal static void Dress(Transform stone, KadaAmmo ammo)
        {
            if (GameManager.IsDedicatedServer) return;
            var ball = stone.Find(Name);
            bool metal = ammo != KadaAmmo.Stone;
            if (!metal && ball == null) return;
            foreach (var r in stone.GetComponentsInChildren<Renderer>(true)) r.enabled = r.name == Name ? metal : !metal;
            if (!metal) return;
            if (ball == null)
            {
                var go = new GameObject(Name) { layer = stone.gameObject.layer };
                ball = go.transform;
                ball.SetParent(stone, false);
                go.AddComponent<MeshFilter>().sharedMesh = Sphere();
                go.AddComponent<MeshRenderer>();
            }
            bool bright = ammo == KadaAmmo.Steel;
            ball.localScale = Vector3.one * ((bright ? .02f : .023f) / stone.localScale.x);
            ball.GetComponent<MeshRenderer>().sharedMaterial = bright
                ? steel ?? (steel = Metal("HB_Steel", new Color(.72f, .75f, .8f), .55f, .8f))
                : iron ?? (iron = Metal("HB_Iron", new Color(.2f, .19f, .19f), .16f, .35f));
        }

        static Mesh Sphere()
        {
            if (sphere != null) return sphere;
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            sphere = go.GetComponent<MeshFilter>().sharedMesh;
            Object.DestroyImmediate(go);
            return sphere;
        }

        static Material Metal(string name, Color color, float specular, float gloss)
        {
            var m = KadaModel.Plain(name, Texture2D.whiteTexture);
            m.color = color;
            m.SetColor("_SpecColor", new Color(specular, specular, specular));
            m.SetFloat("_Glossiness", gloss);
            return m;
        }
    }
}
