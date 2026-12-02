using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

/// <summary>
/// Shared editor helpers for the procedural low-poly character generators: mesh assets updated in
/// place, parts, 16 px point-filtered textures, materials made once (hand tuning wins), looping or
/// one-shot transform clips sampled from a pose function. Used by CasterModelGenerator.
/// (ReaperModelGenerator + BloaterModelGenerator keep their own older copies.)
/// </summary>
public static class CharacterGenUtil
{
    public const string LitShaderName = "Universal Render Pipeline/Simple Lit";

    public static Vector2 V(float r, float y) => new(r, y);

    public static void EnsureFolder(string folder)
    {
        string parent = Path.GetDirectoryName(folder).Replace('\\', '/');
        if (!AssetDatabase.IsValidFolder(folder))
            AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
    }

    // ---------- Meshes ----------

    public static Mesh ToMesh(LowPolyMesh m)
    {
        var mesh = new Mesh();
        m.ToMesh(mesh);
        return mesh;
    }

    /// <summary>Saves or updates a mesh asset. Mesh API copy, not CopySerialized (stale GPU buffer until reload).</summary>
    public static Mesh SaveMesh(string folder, string name, Mesh built)
    {
        string path = $"{folder}/{name}.asset";
        var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (mesh == null)
        {
            built.name = name;
            AssetDatabase.CreateAsset(built, path);
            return built;
        }
        mesh.Clear();
        mesh.indexFormat = built.indexFormat;
        mesh.SetVertices(built.vertices);
        mesh.SetNormals(built.normals);
        mesh.SetTangents(built.tangents);
        var uv = new List<Vector2>();
        built.GetUVs(0, uv);
        mesh.SetUVs(0, uv);
        mesh.subMeshCount = built.subMeshCount;
        for (int i = 0; i < built.subMeshCount; i++)
            mesh.SetTriangles(built.GetTriangles(i), i);
        mesh.RecalculateBounds();
        mesh.name = name;
        Object.DestroyImmediate(built);
        EditorUtility.SetDirty(mesh);
        return mesh;
    }

    /// <summary>Finds or creates a mesh part under <paramref name="parent"/> and sets its rest transform.</summary>
    public static Transform Part(string name, Transform parent, Vector3 pos, Vector3 rot, Mesh mesh, params Material[] mats)
    {
        Transform existing = parent.Find(name);
        var go = existing != null ? existing.gameObject : new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localEulerAngles = rot;
        go.transform.localScale = Vector3.one;
        go.GetComponent<MeshFilter>().sharedMesh = mesh;
        go.GetComponent<MeshRenderer>().sharedMaterials = mats;
        return go.transform;
    }

    // ---------- Textures ----------

    public delegate Color PixelFn(int x, int y, System.Random rng);

    /// <summary>16 px PNG, point filtered, rewritten on every build (stable seed from the name).</summary>
    public static Texture2D Tex(string folder, string name, PixelFn fn)
    {
        const int size = 16;
        string path = $"{folder}/{name}.png";
        int seed = 17;
        foreach (char ch in name)
            seed = seed * 31 + ch;
        var rng = new System.Random(seed);
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
            tex.SetPixel(x, y, fn(x, y, rng));
        tex.Apply();
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(path);
        var imp = (TextureImporter)AssetImporter.GetAtPath(path);
        imp.filterMode = FilterMode.Point;
        imp.mipmapEnabled = false;
        imp.wrapMode = TextureWrapMode.Repeat;
        imp.textureCompression = TextureImporterCompression.Uncompressed;
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    public static float Pick(System.Random r, params float[] v) => v[r.Next(v.Length)];

    // ---------- Materials (made once) ----------

    /// <summary>URP Simple Lit with a pixel texture, white base (hit flash tints _BaseColor).</summary>
    public static Material LitOnce(string folder, string name, Texture2D tex, float smoothness = 0f)
    {
        string path = $"{folder}/{name}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m != null)
            return m;
        m = new Material(Shader.Find(LitShaderName)) { name = name };
        AssetDatabase.CreateAsset(m, path);
        m.SetTexture("_BaseMap", tex);
        m.SetColor("_BaseColor", Color.white);
        m.SetColor("_SpecColor", smoothness > 0f ? new Color(0.25f, 0.25f, 0.25f) : Color.black);
        m.SetFloat("_Smoothness", smoothness);
        EditorUtility.SetDirty(m);
        return m;
    }

    /// <summary>
    /// Black base + HDR emission through <paramref name="tex"/> (flames, embers). The _EMISSION keyword goes
    /// through the LocalKeyword API with RealtimeEmissive GI: EnableKeyword(string) on a code-made material is
    /// dropped by Unity 6 and the part renders black.
    /// </summary>
    public static Material EmissiveOnce(string folder, string name, Texture2D tex, Color emission)
    {
        string path = $"{folder}/{name}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(Shader.Find(LitShaderName)) { name = name };
            AssetDatabase.CreateAsset(m, path);
            m.SetColor("_BaseColor", Color.black);
            m.SetColor("_SpecColor", Color.black);
            m.SetFloat("_Smoothness", 0f);
            m.SetTexture("_EmissionMap", tex);
            m.SetColor("_EmissionColor", emission);
        }
        var keyword = new UnityEngine.Rendering.LocalKeyword(m.shader, "_EMISSION");
        if (!m.IsKeywordEnabled(keyword))
        {
            m.SetKeyword(keyword, true);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            EditorUtility.SetDirty(m);
        }
        return m;
    }

    public static Material UnlitOnce(string folder, string name, Color color)
    {
        string path = $"{folder}/{name}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m != null)
            return m;
        m = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { name = name };
        AssetDatabase.CreateAsset(m, path);
        m.SetColor("_BaseColor", color);
        EditorUtility.SetDirty(m);
        return m;
    }

    // ---------- Clips ----------

    /// <summary>Collects one sample of transform values; anything not written is not animated.</summary>
    public sealed class ClipSampler
    {
        internal readonly Dictionary<string, Keyframe[]> Keys = new();
        internal int Samples;
        internal int Index;
        internal float Time;

        public void Pos(string path, Vector3 v) => Vec(path, "m_LocalPosition", v);
        public void Rot(string path, Vector3 v) => Vec(path, "localEulerAnglesRaw", v);
        public void Scale(string path, Vector3 v) => Vec(path, "m_LocalScale", v);

        private void Vec(string path, string prop, Vector3 v)
        {
            Key(path, prop + ".x", v.x);
            Key(path, prop + ".y", v.y);
            Key(path, prop + ".z", v.z);
        }

        private void Key(string path, string prop, float v)
        {
            string k = path + "|" + prop;
            if (!Keys.TryGetValue(k, out var arr))
                Keys[k] = arr = new Keyframe[Samples + 1];
            arr[Index] = new Keyframe(Time, v);
        }
    }

    /// <summary>
    /// Samples <paramref name="fn"/>(u, sampler) at u = 0..1 (samples + 1 keys) into a clip asset, updated in place.
    /// Loop clips: u = 1 must equal u = 0 (use 2 pi u for phases).
    /// </summary>
    public static AnimationClip SaveClip(string folder, string name, float length, int samples, bool loop,
                                         Action<float, ClipSampler> fn)
    {
        string path = $"{folder}/{name}.anim";
        var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        if (clip == null)
        {
            clip = new AnimationClip { name = name };
            AssetDatabase.CreateAsset(clip, path);
        }
        clip.ClearCurves();
        clip.frameRate = 30f;

        var sampler = new ClipSampler { Samples = samples };
        for (int i = 0; i <= samples; i++)
        {
            sampler.Index = i;
            sampler.Time = length * i / samples;
            fn((float)i / samples, sampler);
        }

        foreach (var kv in sampler.Keys)
        {
            var parts = kv.Key.Split('|');
            var curve = new AnimationCurve(kv.Value);
            if (loop)
            {
                curve.preWrapMode = WrapMode.Loop;
                curve.postWrapMode = WrapMode.Loop;
            }
            for (int i = 0; i < curve.length; i++)
            {
                AnimationUtility.SetKeyLeftTangentMode(curve, i, AnimationUtility.TangentMode.ClampedAuto);
                AnimationUtility.SetKeyRightTangentMode(curve, i, AnimationUtility.TangentMode.ClampedAuto);
            }
            AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(parts[0], typeof(Transform), parts[1]), curve);
        }

        var settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = loop;
        AnimationUtility.SetAnimationClipSettings(clip, settings);
        EditorUtility.SetDirty(clip);
        return clip;
    }
}
