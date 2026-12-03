using System.IO;
using UnityEditor;
using UnityEngine;
using static ProceduralNoise;

/// <summary>
/// Builds the Blood Chalice orb look: floor smear texture + material, the shared floor smear
/// emitter prefab (Prefabs/VFX/BloodSmear.prefab), orb materials (Survivors/BloodOrb core,
/// Survivors/BloodOrbShell sloshing sheet, glowing orbiting droplets) and rewires
/// Prefabs/Weapons/BloodOrb.prefab in place: Visual -> Core (rolls) + Shell (spins) + Orbiters
/// (particles), plus <see cref="BloodOrbRoller"/> on the root. The Projectile component and its
/// hit radius are never touched (WeaponData references it). Materials are made once and never
/// overwritten. Needs the blood droplet emitter from Tools/Survivors/Build Blood FX.
/// Menu: Tools/Survivors/Build Blood Orb.
/// </summary>
public static class BloodOrbGenerator
{
    private const string TexFolder = "Assets/_Project/VFX/Textures";
    private const string MatFolder = "Assets/_Project/Materials";
    private const string SmearPrefabPath = "Assets/_Project/Prefabs/VFX/BloodSmear.prefab";
    private const string OrbPrefabPath = "Assets/_Project/Prefabs/Weapons/BloodOrb.prefab";
    private const float ShellScale = 1.14f;

    [MenuItem("Tools/Survivors/Build Blood Orb")]
    public static void Build()
    {
        var smearTex = BakeTexture("T_BloodSmear", 128, SmearPixel);
        var smearMat = LoadOrCreate("M_BloodSmear", "Assets/_Project/Shaders/BloodParticle.shader", out bool newSmear);
        if (newSmear)
        {
            smearMat.SetTexture("_MainTex", smearTex);
            smearMat.SetFloat("_Brightness", 1.1f);
            smearMat.renderQueue = 2950; // under other transparents (droplets, shell)
        }

        var coreMat = LoadOrCreate("M_BloodOrbCore", "Assets/_Project/Shaders/BloodOrb.shader", out _);
        var shellMat = LoadOrCreate("M_BloodOrbShell", "Assets/_Project/Shaders/BloodOrbShell.shader", out _);
        var sparkMat = LoadOrCreate("M_BloodOrbSpark", "Assets/_Project/Shaders/BloodParticle.shader", out bool newSpark);
        if (newSpark)
        {
            sparkMat.SetTexture("_MainTex", AssetDatabase.LoadAssetAtPath<Texture2D>(TexFolder + "/T_BloodDrop.png"));
            sparkMat.SetFloat("_Brightness", 3.2f); // HDR: Bloom makes the orbiting drops glow
        }
        foreach (var m in new[] { smearMat, coreMat, shellMat, sparkMat })
            EditorUtility.SetDirty(m);

        var smear = BuildSmearEmitter(smearMat);
        var droplets = AssetDatabase.LoadAssetAtPath<BloodTrailEmitter>(BloodFxGenerator.EmitterPath);
        if (droplets == null)
            Debug.LogWarning("Blood droplet emitter missing: run Tools/Survivors/Build Blood FX first.");
        WireOrb(coreMat, shellMat, sparkMat, smear, droplets);
        AssetDatabase.SaveAssets();
        Debug.Log("Blood Orb built.");
    }

    private static BloodSmearEmitter BuildSmearEmitter(Material mat)
    {
        var root = new GameObject("BloodSmear");
        try
        {
            var ps = root.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.duration = 1f;
            main.loop = true;
            main.playOnAwake = true;
            main.startSpeed = 0f;
            main.startLifetime = 4f;
            main.startSize = 1f;
            main.gravityModifier = 0f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 3000;
            var emission = ps.emission;
            emission.rateOverTime = 0f;
            var shape = ps.shape;
            shape.enabled = false;

            // Blood spreads a little as it settles.
            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.85f, 0.35f, 1.05f));

            // Fresh wet red -> dark dried blood, then fades out.
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(0.75f, 0.7f, 0.7f), 0.3f),
                              new GradientColorKey(new Color(0.45f, 0.4f, 0.4f), 1f) },
                      new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.9f, 0.6f), new GradientAlphaKey(0f, 1f) });
            col.color = g;

            var r = root.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.HorizontalBillboard;
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.sortingFudge = 20f; // under droplets + splats

            var em = root.AddComponent<BloodSmearEmitter>();
            var so = new SerializedObject(em);
            so.FindProperty("stamps").objectReferenceValue = ps;
            so.ApplyModifiedPropertiesWithoutUndo();

            if (!AssetDatabase.IsValidFolder("Assets/_Project/Prefabs/VFX"))
                AssetDatabase.CreateFolder("Assets/_Project/Prefabs", "VFX");
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, SmearPrefabPath);
            return prefab.GetComponent<BloodSmearEmitter>();
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    private static void WireOrb(Material coreMat, Material shellMat, Material sparkMat, BloodSmearEmitter smear,
                                BloodTrailEmitter droplets)
    {
        var root = PrefabUtility.LoadPrefabContents(OrbPrefabPath);
        try
        {
            var visual = root.transform.Find("Visual");
            if (visual == null)
            {
                visual = new GameObject("Visual").transform;
                visual.SetParent(root.transform, false);
                visual.localScale = Vector3.one * 0.9f;
            }
            visual.gameObject.layer = root.layer;

            // The old Visual held the sphere renderer itself: take its mesh, move rendering to children.
            Mesh sphere = null;
            if (visual.TryGetComponent(out MeshFilter oldFilter))
            {
                sphere = oldFilter.sharedMesh;
                Object.DestroyImmediate(visual.GetComponent<MeshRenderer>());
                Object.DestroyImmediate(oldFilter);
            }
            var core = Child(visual, "Core");
            if (sphere == null && core.TryGetComponent(out MeshFilter coreFilter))
                sphere = coreFilter.sharedMesh;
            if (sphere == null)
                sphere = Resources.GetBuiltinResource<Mesh>("New-Sphere.fbx");

            MeshPart(core, sphere, coreMat);
            core.localScale = Vector3.one;
            var shell = Child(visual, "Shell");
            MeshPart(shell, sphere, shellMat);
            shell.localScale = Vector3.one * ShellScale;

            var orbiters = Child(visual, "Orbiters");
            BuildOrbiters(orbiters.gameObject, sparkMat);

            var roller = root.GetComponent<BloodOrbRoller>();
            if (roller == null)
                roller = root.AddComponent<BloodOrbRoller>();
            var so = new SerializedObject(roller);
            so.FindProperty("visual").objectReferenceValue = visual;
            so.FindProperty("core").objectReferenceValue = core;
            so.FindProperty("shell").objectReferenceValue = shell;
            so.FindProperty("dropletEmitterPrefab").objectReferenceValue = droplets;
            so.FindProperty("smearEmitterPrefab").objectReferenceValue = smear;
            so.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, OrbPrefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private static Transform Child(Transform parent, string name)
    {
        var t = parent.Find(name);
        if (t == null)
        {
            t = new GameObject(name).transform;
            t.SetParent(parent, false);
        }
        t.gameObject.layer = parent.gameObject.layer;
        return t;
    }

    private static void MeshPart(Transform t, Mesh mesh, Material mat)
    {
        if (!t.TryGetComponent(out MeshFilter f))
            f = t.gameObject.AddComponent<MeshFilter>();
        f.sharedMesh = mesh;
        if (!t.TryGetComponent(out MeshRenderer r))
            r = t.gameObject.AddComponent<MeshRenderer>();
        r.sharedMaterial = mat;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
        r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
        r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
    }

    /// <summary>Glowing blood drops orbiting the ball (local space, follow + scale with it).</summary>
    private static void BuildOrbiters(GameObject go, Material mat)
    {
        if (!go.TryGetComponent(out ParticleSystem ps))
            ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.duration = 1f;
        main.loop = true;
        main.playOnAwake = true;
        main.prewarm = true;
        main.startSpeed = 0f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, 1.1f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.11f);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.55f, 0.03f, 0.05f, 1f), new Color(1f, 0.12f, 0.1f, 1f));
        main.simulationSpace = ParticleSystemSimulationSpace.Local;
        main.scalingMode = ParticleSystemScalingMode.Hierarchy;
        main.maxParticles = 120;

        var emission = ps.emission;
        emission.rateOverTime = 55f;

        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.62f;
        shape.radiusThickness = 0f;

        // Spin mostly around the roll axis (local X), some around up, drifting slightly outward.
        var vel = ps.velocityOverLifetime;
        vel.enabled = true;
        vel.space = ParticleSystemSimulationSpace.Local;
        vel.x = vel.y = vel.z = new ParticleSystem.MinMaxCurve(0f);
        vel.orbitalX = new ParticleSystem.MinMaxCurve(6f, 9f);
        vel.orbitalY = new ParticleSystem.MinMaxCurve(-3f, 3f);
        vel.orbitalZ = new ParticleSystem.MinMaxCurve(0f, 0f); // all orbital curves must share one mode
        vel.radial = new ParticleSystem.MinMaxCurve(0.12f);

        var size = ps.sizeOverLifetime;
        size.enabled = true;
        var sc = new AnimationCurve(new Keyframe(0f, 0.2f), new Keyframe(0.2f, 1f), new Keyframe(1f, 0f));
        size.size = new ParticleSystem.MinMaxCurve(1f, sc);

        var col = ps.colorOverLifetime;
        col.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                  new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(0.8f, 0.7f), new GradientAlphaKey(0f, 1f) });
        col.color = g;

        var r = go.GetComponent<ParticleSystemRenderer>();
        r.renderMode = ParticleSystemRenderMode.Stretch; // streaks along the orbit
        r.velocityScale = 0.06f;
        r.lengthScale = 1.6f;
        r.sharedMaterial = mat;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
    }

    private static Material LoadOrCreate(string name, string shaderPath, out bool created)
    {
        string path = $"{MatFolder}/{name}.mat";
        var shader = AssetDatabase.LoadAssetAtPath<Shader>(shaderPath);
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        created = m == null;
        if (created)
        {
            m = new Material(shader);
            AssetDatabase.CreateAsset(m, path);
        }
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

    /// <summary>Wet floor smear: wobbly blob, soft-ish edge, darker pooled centre, glossy streaks. u, v in -1..1.</summary>
    private static Color SmearPixel(float u, float v)
    {
        float r = Mathf.Sqrt(u * u + v * v);
        float ang = Mathf.Atan2(v, u) / (Mathf.PI * 2f) + 0.5f;
        float wobble = Fbm(ang, 0.5f, 5, 4, 1301);
        float edge = 0.62f + 0.26f * wobble;
        float a = 1f - Smooth(edge - 0.14f, edge + 0.02f, r);
        // Thin film toward the edge, thicker pool inside.
        a *= Mathf.Lerp(0.55f, 1f, 1f - Smooth(0.2f, edge, r));
        float streak = Fbm(u * 0.6f + 0.5f, v * 3f + 0.5f, 4, 4, 1307);
        float shade = Mathf.Lerp(0.6f, 0.85f, Smooth(0f, edge, r)) * Mathf.Lerp(0.85f, 1.15f, streak);
        // Small wet highlight band.
        shade += 0.25f * Smooth(0.62f, 0.8f, streak) * (1f - Smooth(0.3f, edge, r));
        shade = Mathf.Clamp01(shade);
        return new Color(shade, shade, shade, Mathf.Clamp01(a));
    }
}
