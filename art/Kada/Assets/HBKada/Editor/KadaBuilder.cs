using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using HitchcocksBirds.Kada;

public static class KadaBuilder
{
    const string Dir = "Assets/HBKada/";
    [MenuItem("Hitchcocks Birds/Build Kada")]
    public static void Build()
    {
        const string model = Dir + "HB_Kada.fbx";
        var imp = (ModelImporter)AssetImporter.GetAtPath(model);
        imp.importBlendShapes = true;
        imp.importAnimation = false; // avoid a playback controller overwriting the held pose
        imp.SaveAndReimport();
        var go = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(model));
        const string prefab = Dir + "HB_Kada.prefab";
        try
        {
            go.name = "HB_Kada";
            var skin = go.GetComponentInChildren<SkinnedMeshRenderer>(true);
            if (!skin) throw new Exception("FBX needs a blend shape renderer");
            var pose = new KadaPose(go);
            pose.SetDraw(1); pose.Fired(); pose.Tick(4f / 30f); pose.Cancel();
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(Dir + "HB_Kada_BaseColor.png");
            if (!tex) throw new Exception("Missing texture");
            const string asset = Dir + "HB_Kada.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(asset);
            if (!mat)
            {
                var shader = Shader.Find("Standard");
                if (!shader) throw new Exception("Use a built-in pipeline project");
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, asset);
            }
            mat.mainTexture = tex;
            mat.SetFloat("_Glossiness", .32f);
            EditorUtility.SetDirty(mat);
            skin.sharedMaterial = mat;
            // Keep the extended pouch inside the culling volume for either FBX axis convention.
            var bounds = skin.localBounds;
            bounds.Expand(Vector3.one * (.92f / Mathf.Max(.0001f, Mathf.Abs(skin.transform.lossyScale.x))));
            skin.localBounds = bounds;
            if (!PrefabUtility.SaveAsPrefabAsset(go, prefab)) throw new Exception("Prefab save failed");
            AssetDatabase.SaveAssets();
        }
        finally { UnityEngine.Object.DestroyImmediate(go); }
        var target = EditorUserBuildSettings.activeBuildTarget;
        var folder = "Build/HBKada/" + target;
        Directory.CreateDirectory(folder);
        var paths = new System.Collections.Generic.List<string> { prefab };
        foreach (string clip in new[] { "Draw", "Snap", "Flight", "Bird_1", "Bird_2", "Bird_3",
            "Wood_1", "Wood_2", "Wood_3", "Metal_1", "Metal_2", "Metal_3", "KRRK" })
        {
            string path = Dir + "Audio/HB_" + clip + ".wav";
            if (!AssetDatabase.LoadAssetAtPath<AudioClip>(path)) throw new Exception("Missing " + path);
            paths.Add(path);
        }
        var spec = new AssetBundleBuild { assetBundleName = "hbkada.unity3d", assetNames = paths.ToArray() };
        if (!BuildPipeline.BuildAssetBundles(folder, new[] { spec }, BuildAssetBundleOptions.ChunkBasedCompression, target))
            throw new Exception("Bundle build failed");
        Debug.Log("Kada bundle ready: " + folder);
    }
}
