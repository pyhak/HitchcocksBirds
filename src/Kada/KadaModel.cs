using System;
using System.Collections.Generic;
using System.IO;
using HitchcocksBirds.Core;
using UnityEngine;

namespace HitchcocksBirds.Kada
{
    // The approved models, one per slingshot, converted from the FBX at build time by tools/kada.py (no Unity Editor or
    // AssetBundle, so the same files work on Linux and Windows).
    internal sealed class KadaModel
    {
        internal Mesh Mesh;
        internal Material Material;
        internal Bounds Bounds;
        internal Vector3 Pouch, DrawShift, ReleaseShift;

        static readonly Dictionary<string, KadaModel> models = new Dictionary<string, KadaModel>();

        internal static KadaModel Of(KadaType type)
        {
            KadaModel m;
            if (!models.TryGetValue(type.Model, out m) || m.Mesh == null || m.Material == null) models[type.Model] = m = new KadaModel(type.Model);
            return m;
        }

        static Vector3 V(BinaryReader r) { return new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle()); }

        KadaModel(string name)
        {
            using (var r = new BinaryReader(File.OpenRead(KadaMod.File(name + ".mesh"))))
            {
                if (r.ReadInt32() != 0x314b4248) throw new InvalidDataException(name + ".mesh");
                int n = r.ReadInt32(), indices = r.ReadInt32();
                Pouch = V(r); DrawShift = V(r); ReleaseShift = V(r);
                var pos = new Vector3[n]; var nor = new Vector3[n]; var uv = new Vector2[n];
                for (int i = 0; i < n; i++) { pos[i] = V(r); nor[i] = V(r); uv[i] = new Vector2(r.ReadSingle(), r.ReadSingle()); }
                var tri = new int[indices];
                for (int i = 0; i < indices; i++) tri[i] = r.ReadUInt16();
                var m = new Mesh { name = name };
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
            if (!ImageConversion.LoadImage(tex, File.ReadAllBytes(KadaMod.File(name + ".png")))) throw new InvalidDataException(name + ".png");
            tex.Compress(true);
            tex.Apply(false, true);
            Material = Plain(name, tex);
            Material.SetColor("_SpecColor", new Color(.05f, .05f, .05f));
            Material.SetFloat("_Glossiness", .32f);
            Log.Out("[HB.KADA] model " + name + " verts=" + Mesh.vertexCount + " shapes=" + Mesh.blendShapeCount + " size=" + Mesh.bounds.size.ToString("0.000") +
                " texture=" + tex.width + " shader=" + Material.shader.name);
        }

        // The vanilla small stone's opaque Standard material: a shader variant that is certainly in the game.
        internal static Material Plain(string name, Texture texture)
        {
            var rock = DataLoader.LoadAsset<GameObject>("@:Other/Items/Crafting/rock_smallPrefab.prefab").GetComponentInChildren<MeshRenderer>(true).sharedMaterial;
            var m = new Material(rock) { name = name, mainTexture = texture };
            m.mainTextureScale = Vector2.one;
            m.mainTextureOffset = Vector2.zero;
            m.color = Color.white;
            m.SetFloat("_BumpScale", 0);
            m.SetColor("_EmissionColor", Color.black);
            return m;
        }
    }
}
