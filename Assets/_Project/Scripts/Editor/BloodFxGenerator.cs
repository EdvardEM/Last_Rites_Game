using System.IO;
using UnityEditor;
using UnityEngine;
using static ProceduralNoise;

/// <summary>
/// Builds the blood scythe slash: droplet + splat textures, materials (Survivors/BloodSlash,
/// Survivors/BloodParticle), the shared droplet emitter prefab (Prefabs/VFX/BloodTrail.prefab:
/// gravity droplets, plane collision just above the floor, splat sub-emitter) and wires the
/// ScytheSlash prefab (blood material + BloodSlashTrail). Menu: Tools/Survivors/Build Blood FX.
/// </summary>
public static class BloodFxGenerator
{
    private const string TexFolder = "Assets/_Project/VFX/Textures";
    private const string MatFolder = "Assets/_Project/Materials";
    public const string EmitterPath = "Assets/_Project/Prefabs/VFX/BloodTrail.prefab";
    private const string SlashPrefabPath = "Assets/_Project/Prefabs/Weapons/ScytheSlash.prefab";

    [MenuItem("Tools/Survivors/Build Blood FX")]
    public static void Build()
    {
        var drop = BakeTexture("T_BloodDrop", 32, DropPixel);
        var splat = BakeTexture("T_BloodSplat", 64, SplatPixel);

        var dropMat = ParticleMat("M_BloodDrop", drop, 1.15f);
        var splatMat = ParticleMat("M_BloodSplat", splat, 0.75f);
        var slashMat = LoadOrCreate(MatFolder + "/M_BloodSlash.mat", "Assets/_Project/Shaders/BloodSlash.shader");
        slashMat.SetTexture("_NoiseTex", AssetDatabase.LoadAssetAtPath<Texture2D>(FogNoiseGenerator.NoisePath));
        slashMat.SetColor("_BloodMid", new Color(0.62f, 0.02f, 0.04f, 1f));
        slashMat.SetFloat("_Ragged", 0.45f);
        EditorUtility.SetDirty(slashMat);

        var emitter = BuildEmitter(dropMat, splatMat);
        WireSlash(slashMat, emitter);
        AssetDatabase.SaveAssets();
        Debug.Log("Blood FX built.");
    }

    private static BloodTrailEmitter BuildEmitter(Material dropMat, Material splatMat)
    {
        var root = new GameObject("BloodTrail");
        try
        {
            var ps = root.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.duration = 1f;
            main.loop = true;
            main.playOnAwake = true;
            main.startSpeed = 0f;
            main.startLifetime = 0.8f;
            main.startSize = 0.1f;
            main.gravityModifier = 1.6f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 1500;
            var emission = ps.emission;
            emission.rateOverTime = 0f;
            var shape = ps.shape;
            shape.enabled = false;

            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.55f));

            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(0.55f, 0.5f, 0.5f), 1f) },
                      new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.75f), new GradientAlphaKey(0f, 1f) });
            col.color = g;

            // Splat plane just above the floor (particle-internal collision, not the physics engine).
            var plane = new GameObject("SplatPlane").transform;
            plane.SetParent(root.transform, false);
            plane.localPosition = new Vector3(0f, 0.02f, 0f);
            var coll = ps.collision;
            coll.enabled = true;
            coll.type = ParticleSystemCollisionType.Planes;
            coll.SetPlane(0, plane);
            coll.bounce = 0f;
            coll.lifetimeLoss = 1f;
            coll.radiusScale = 0.2f;

            var r = root.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Stretch;
            r.velocityScale = 0.05f;
            r.lengthScale = 1.3f;
            r.sharedMaterial = dropMat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;

            // Splats.
            var splatGo = new GameObject("Splats");
            splatGo.transform.SetParent(root.transform, false);
            var sp = splatGo.AddComponent<ParticleSystem>();
            var sm = sp.main;
            sm.duration = 0.1f;
            sm.loop = false;
            sm.playOnAwake = false;
            sm.startSpeed = 0f;
            sm.startLifetime = new ParticleSystem.MinMaxCurve(1.6f, 2.4f);
            sm.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.22f);
            sm.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            sm.simulationSpace = ParticleSystemSimulationSpace.World;
            sm.maxParticles = 800;
            var se = sp.emission;
            se.rateOverTime = 0f;
            se.SetBursts(new[] { new ParticleSystem.Burst(0f, 1) });
            var ss = sp.shape;
            ss.enabled = false;
            var ssize = sp.sizeOverLifetime;
            ssize.enabled = true;
            ssize.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.55f, 0.25f, 1f));
            var scol = sp.colorOverLifetime;
            scol.enabled = true;
            var sg = new Gradient();
            sg.SetKeys(new[] { new GradientColorKey(new Color(0.7f, 0.62f, 0.62f), 0f), new GradientColorKey(new Color(0.35f, 0.3f, 0.3f), 1f) },
                       new[] { new GradientAlphaKey(0.8f, 0f), new GradientAlphaKey(0.7f, 0.55f), new GradientAlphaKey(0f, 1f) });
            scol.color = sg;
            var sr = splatGo.GetComponent<ParticleSystemRenderer>();
            sr.renderMode = ParticleSystemRenderMode.HorizontalBillboard;
            sr.sharedMaterial = splatMat;
            sr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            sr.receiveShadows = false;
            sr.sortingFudge = 10f; // draw under the falling droplets

            var subs = ps.subEmitters;
            subs.enabled = true;
            subs.AddSubEmitter(sp, ParticleSystemSubEmitterType.Collision, ParticleSystemSubEmitterProperties.InheritColor);

            var em = root.AddComponent<BloodTrailEmitter>();
            var so = new SerializedObject(em);
            so.FindProperty("droplets").objectReferenceValue = ps;
            so.ApplyModifiedPropertiesWithoutUndo();

            if (!AssetDatabase.IsValidFolder("Assets/_Project/Prefabs/VFX"))
                AssetDatabase.CreateFolder("Assets/_Project/Prefabs", "VFX");
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, EmitterPath);
            return prefab.GetComponent<BloodTrailEmitter>();
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    private static void WireSlash(Material slashMat, BloodTrailEmitter emitter)
    {
        var root = PrefabUtility.LoadPrefabContents(SlashPrefabPath);
        try
        {
            var visual = root.transform.Find("Visual");
            if (visual != null)
            {
                var r = visual.GetComponent<MeshRenderer>();
                r.sharedMaterial = slashMat;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            var trail = root.GetComponent<BloodSlashTrail>();
            if (trail == null)
                trail = root.AddComponent<BloodSlashTrail>();
            var so = new SerializedObject(trail);
            so.FindProperty("emitterPrefab").objectReferenceValue = emitter;
            so.FindProperty("sizeRange").vector2Value = new Vector2(0.03f, 0.075f);
            so.FindProperty("brightBlood").colorValue = new Color(0.6f, 0.02f, 0.04f, 1f);
            so.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, SlashPrefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private static Material LoadOrCreate(string path, string shaderPath)
    {
        var shader = AssetDatabase.LoadAssetAtPath<Shader>(shaderPath);
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(shader);
            AssetDatabase.CreateAsset(m, path);
        }
        m.shader = shader;
        return m;
    }

    private static Material ParticleMat(string name, Texture2D tex, float brightness)
    {
        var m = LoadOrCreate($"{MatFolder}/{name}.mat", "Assets/_Project/Shaders/BloodParticle.shader");
        m.SetTexture("_MainTex", tex);
        m.SetFloat("_Brightness", brightness);
        EditorUtility.SetDirty(m);
        return m;
    }

    private delegate Color PixelFn(float u, float v);

    private static Texture2D BakeTexture(string name, int size, PixelFn fn)
    {
        string path = $"{TexFolder}/{name}.png";
        Directory.CreateDirectory(TexFolder);
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
            tex.SetPixel(x, y, fn((x + 0.5f) / size * 2f - 1f, (y + 0.5f) / size * 2f - 1f));
        tex.Apply();
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(path);
        var imp = (TextureImporter)AssetImporter.GetAtPath(path);
        imp.alphaIsTransparency = true;
        imp.mipmapEnabled = true;
        imp.wrapMode = TextureWrapMode.Clamp;
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    /// <summary>Glossy droplet: sphere shading, dark rim, small highlight. u, v in -1..1.</summary>
    private static Color DropPixel(float u, float v)
    {
        float r = Mathf.Sqrt(u * u + v * v);
        float a = 1f - Smooth(0.75f, 1f, r);
        float z = Mathf.Sqrt(Mathf.Max(0f, 1f - r * r));
        var n = new Vector3(u, v, z);
        float lambert = Mathf.Max(0f, Vector3.Dot(n, new Vector3(-0.4f, 0.5f, 0.77f).normalized));
        float spec = Mathf.Pow(Mathf.Max(0f, Vector3.Dot(n, new Vector3(-0.35f, 0.45f, 0.82f).normalized)), 40f);
        float shade = Mathf.Clamp01(0.35f + 0.55f * lambert + spec * 0.9f);
        return new Color(shade, shade, shade, a);
    }

    /// <summary>Irregular splat with satellite drops. u, v in -1..1.</summary>
    private static Color SplatPixel(float u, float v)
    {
        float r = Mathf.Sqrt(u * u + v * v);
        float ang = Mathf.Atan2(v, u) / (Mathf.PI * 2f) + 0.5f;
        float wobble = Fbm(ang, 0.5f, 6, 3, 901);
        float edge = 0.48f + 0.32f * wobble;
        float a = 1f - Smooth(edge - 0.05f, edge + 0.03f, r);
        // Satellite droplets.
        for (int i = 0; i < 5; i++)
        {
            float sa = Hash(i, 3, 907) * Mathf.PI * 2f, sr = 0.68f + Hash(i, 5, 911) * 0.22f, rad = 0.05f + Hash(i, 7, 919) * 0.06f;
            float d = Vector2.Distance(new Vector2(u, v), new Vector2(Mathf.Cos(sa), Mathf.Sin(sa)) * sr);
            a = Mathf.Max(a, 1f - Smooth(rad - 0.02f, rad + 0.01f, d));
        }
        float shade = Mathf.Lerp(0.55f, 0.8f, Smooth(0f, 0.6f, r)); // darker pooled centre, lighter rim
        return new Color(shade, shade, shade, a);
    }
}
