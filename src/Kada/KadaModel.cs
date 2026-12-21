using System;
using System.IO;
using UnityEngine;

namespace HitchcocksBirds.Kada
{
    // The approved HB_Kada model, converted from the FBX at build time by tools/kada.py (no Unity Editor or
    // AssetBundle, so the same files work on Linux and Windows).
    internal static class KadaModel
    {
        internal static Mesh Mesh;
        internal static Material Material;
        internal static Bounds Bounds;
        internal static Vector3 Pouch, DrawShift, ReleaseShift;

        static Vector3 V(BinaryReader r) { return new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle()); }

        internal static bool Load()
        {
            if (Mesh != null && Material != null) return true;
            using (var r = new BinaryReader(File.OpenRead(KadaMod.File("HB_Kada.mesh"))))
            {
                if (r.ReadInt32() != 0x314b4248) throw new InvalidDataException("HB_Kada.mesh");
                int n = r.ReadInt32(), indices = r.ReadInt32();
                Pouch = V(r); DrawShift = V(r); ReleaseShift = V(r);
                var pos = new Vector3[n]; var nor = new Vector3[n]; var uv = new Vector2[n];
                for (int i = 0; i < n; i++) { pos[i] = V(r); nor[i] = V(r); uv[i] = new Vector2(r.ReadSingle(), r.ReadSingle()); }
                var tri = new int[indices];
                for (int i = 0; i < indices; i++) tri[i] = r.ReadUInt16();
                var m = new Mesh { name = "HB_Kada" };
                m.vertices = pos; m.normals = nor; m.uv = uv; m.triangles = tri;
                m.RecalculateTangents();
                m.RecalculateBounds();
                var b = m.bounds;
                foreach (var shape in new[] { "Draw", "Release" })
                {
                    var d = new Vector3[n];
                    int k = r.ReadInt32();
                    while (k-- > 0) { int i = r.ReadUInt16(); d[i] = V(r); b.Encapsulate(pos[i] + d[i]); }
                    m.AddBlendShapeFrame(shape, 100, d, null, null);
                }
                Bounds = b;
                Mesh = m;
            }
            var tex = new Texture2D(2, 2, TextureFormat.RGB24, true);
            if (!ImageConversion.LoadImage(tex, File.ReadAllBytes(KadaMod.File("HB_Kada.png")))) throw new InvalidDataException("HB_Kada.png");
            tex.Compress(true);
            tex.Apply(false, true);
            // The vanilla small stone's opaque Standard material: a shader variant that is certainly in the game.
            var rock = DataLoader.LoadAsset<GameObject>("@:Other/Items/Crafting/rock_smallPrefab.prefab").GetComponentInChildren<MeshRenderer>(true).sharedMaterial;
            Material = new Material(rock) { name = "HB_Kada", mainTexture = tex };
            Material.mainTextureScale = Vector2.one;
            Material.mainTextureOffset = Vector2.zero;
            Material.color = Color.white;
            Material.SetFloat("_BumpScale", 0);
            Material.SetColor("_EmissionColor", Color.black);
            Material.SetColor("_SpecColor", new Color(.05f, .05f, .05f));
            Material.SetFloat("_Glossiness", .32f);
            Log.Out("[HB.KADA] model verts=" + Mesh.vertexCount + " shapes=" + Mesh.blendShapeCount + " size=" + Mesh.bounds.size.ToString("0.000") +
                " texture=" + tex.width + " shader=" + Material.shader.name);
            return true;
        }
    }
}
