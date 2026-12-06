using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using static ProceduralNoise;

/// <summary>
/// Brimstone Bloater blast look (user 2026-12-06): "a real explosion, pretty, easy on the eyes, many at once".
/// Builds Prefabs/VFX/BloaterExplosion.prefab (BloaterExplosionVfx) in place and wires it into the scene's
/// ExplosionPool (bloaterPrefab). Children, all one-shot local particles with Hierarchy scaling:
///  - Flash:   one soft additive glow, 0.14 s.
///  - Fireball: 7 billowing fire puffs (T_BlastFire 4x4 flipbook: hot core -> orange -> dark red, breaking up),
///             thrown out a little, slowed by drag.
///  - Jet:     short upward fire burst (same flipbook, narrow cone, fast, shrinking).
///  - Smoke:   7 dark lit puffs (T_BlastSmoke 2x2) rising and spreading, alpha blended, ~1.5 s.
///  - Shards:  9 tumbling low-poly iron chunks (BlastShard mesh), glowing hot then cooling dark, gravity,
///             bounce on a floor collision plane (no physics bodies).
///  - Sparks:  10 short stretched sparks.
///  - Dome:    see-through orange/red pressure dome (half sphere, BlastDome mesh, Survivors/ShockDome fresnel
///             shader) that expands from the Bloater out to the blast radius in ~0.35 s and fades, user 2026-12-06.
///  - Scorch:  flat burn mark (T_BlastScorch) on the floor, fades out over ~2.6 s.
///  - Embers:  flat glowing speckles (T_BlastEmbers) in the scorch, cooling over ~1.2 s.
///  - Flash light (point, capped at runtime).
/// Textures + mesh rewritten each build; materials made once (tweak them freely).
/// Menu: Tools/Survivors/Build Bloater Explosion.
/// </summary>
public static class BloaterExplosionGenerator
{
    private const string Folder = "Assets/_Project/Art/VFX/BloaterExplosion";
    private const string PrefabPath = "Assets/_Project/Prefabs/VFX/BloaterExplosion.prefab";

    [MenuItem("Tools/Survivors/Build Bloater Explosion")]
    public static void Build()
    {
        CharacterGenUtil.EnsureFolder("Assets/_Project/Art/VFX");
        CharacterGenUtil.EnsureFolder(Folder);

        var fireTex = Bake("T_BlastFire", 256, FirePixel);
        var smokeTex = Bake("T_BlastSmoke", 128, SmokePixel);
        var scorchTex = Bake("T_BlastScorch", 128, (float x, float y) => ScorchPixel(x, y));
        var emberTex = Bake("T_BlastEmbers", 128, EmberPixel);
        var glowTex = Bake("T_BlastGlow", 64, GlowPixel);
        var shard = ShardMesh();
        var dome = DomeMesh();

        var fireMat = Mat("M_BlastFire", fireTex, new Color(1f, 0.86f, 0.78f), Blend.Additive);
        var smokeMat = Mat("M_BlastSmoke", smokeTex, Color.white, Blend.Alpha);
        var scorchMat = Mat("M_BlastScorch", scorchTex, Color.white, Blend.Alpha);
        var emberMat = Mat("M_BlastEmbers", emberTex, new Color(1.5f, 0.75f, 0.45f), Blend.Additive);
        var glowMat = Mat("M_BlastGlow", glowTex, new Color(1f, 0.62f, 0.32f), Blend.Additive);
        var sparkMat = Mat("M_BlastSpark", glowTex, new Color(1.5f, 0.8f, 0.4f), Blend.Additive);
        var shardMat = Mat("M_BlastShard", null, Color.white, Blend.Opaque);
        var domeMat = DomeMat();

        bool fromPrefab = File.Exists(PrefabPath);
        GameObject root = fromPrefab ? PrefabUtility.LoadPrefabContents(PrefabPath) : new GameObject("BloaterExplosion");
        try
        {
            var vfx = root.GetComponent<BloaterExplosionVfx>();
            if (vfx == null)
                vfx = root.AddComponent<BloaterExplosionVfx>();

            // Floor rings were replaced by the dome (user 2026-12-06).
            foreach (string old in new[] { "Shockwave", "DustRing" })
            {
                Transform t = root.transform.Find(old);
                if (t != null)
                    Object.DestroyImmediate(t.gameObject);
            }

            Transform floor = Node(root.transform, "FloorPlane");
            floor.localPosition = Vector3.zero;
            floor.localRotation = Quaternion.identity;

            var systems = new[]
            {
                Scorch(root.transform, scorchMat),
                Embers(root.transform, emberMat),
                Dome(root.transform, domeMat, dome),
                Smoke(root.transform, smokeMat),
                Fireball(root.transform, fireMat),
                Jet(root.transform, fireMat),
                Flash(root.transform, glowMat),
                Shards(root.transform, shardMat, shard, floor),
                Sparks(root.transform, sparkMat, floor),
            };

            Transform lt = Node(root.transform, "Light");
            lt.localPosition = new Vector3(0f, 1.1f, 0f);
            var light = lt.GetComponent<Light>();
            if (light == null)
                light = lt.gameObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1f, 0.5f, 0.22f);
            light.shadows = LightShadows.None;
            light.enabled = false;

            var so = new SerializedObject(vfx);
            var arr = so.FindProperty("systems");
            arr.arraySize = systems.Length;
            for (int i = 0; i < systems.Length; i++)
                arr.GetArrayElementAtIndex(i).objectReferenceValue = systems[i];
            so.FindProperty("flash").objectReferenceValue = light;
            so.ApplyModifiedPropertiesWithoutUndo();

            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                t.gameObject.layer = 0;
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        }
        finally
        {
            if (fromPrefab)
                PrefabUtility.UnloadPrefabContents(root);
            else
                Object.DestroyImmediate(root);
        }
        AssetDatabase.SaveAssets();
        WirePool();
        Debug.Log("Bloater explosion built.");
    }

    private static void WirePool()
    {
        var pool = Object.FindAnyObjectByType<ExplosionPool>(FindObjectsInactive.Include);
        if (pool == null)
        {
            Debug.LogWarning("No ExplosionPool in the open scene: wire BloaterExplosion.prefab by hand.");
            return;
        }
        var so = new SerializedObject(pool);
        so.FindProperty("bloaterPrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<BloaterExplosionVfx>(PrefabPath);
        so.ApplyModifiedProperties();
        EditorSceneManager.MarkSceneDirty(pool.gameObject.scene);
        EditorSceneManager.SaveScene(pool.gameObject.scene);
    }

    // ---------- Particle systems ----------

    private static Transform Node(Transform parent, string name)
    {
        var t = parent.Find(name);
        if (t == null)
        {
            t = new GameObject(name).transform;
            t.SetParent(parent, false);
        }
        return t;
    }

    private static ParticleSystem System(Transform parent, string name, float duration, int max, Vector3 euler, float y = 0f)
    {
        Transform t = Node(parent, name);
        t.localPosition = new Vector3(0f, y, 0f);
        t.localRotation = Quaternion.Euler(euler);
        t.localScale = Vector3.one;
        var ps = t.GetComponent<ParticleSystem>();
        if (ps == null)
            ps = t.gameObject.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.duration = duration;
        main.loop = false;
        main.playOnAwake = false;
        main.simulationSpace = ParticleSystemSimulationSpace.Local;
        main.scalingMode = ParticleSystemScalingMode.Hierarchy;
        main.maxParticles = max;
        main.startRotation = 0f;
        main.gravityModifier = 0f;
        main.startColor = Color.white;
        var emission = ps.emission;
        emission.enabled = true;
        emission.rateOverTime = 0f;
        emission.rateOverDistance = 0f;
        // Reset modules a rebuild might have switched on.
        var vel = ps.velocityOverLifetime; vel.enabled = false;
        var lim = ps.limitVelocityOverLifetime; lim.enabled = false;
        var rot = ps.rotationOverLifetime; rot.enabled = false;
        var size = ps.sizeOverLifetime; size.enabled = false;
        var col = ps.colorOverLifetime; col.enabled = false;
        var sheet = ps.textureSheetAnimation; sheet.enabled = false;
        var coll = ps.collision; coll.enabled = false;
        var noise = ps.noise; noise.enabled = false;
        return ps;
    }

    private static void Burst(ParticleSystem ps, params (float time, int count)[] bursts)
    {
        var b = new ParticleSystem.Burst[bursts.Length];
        for (int i = 0; i < bursts.Length; i++)
            b[i] = new ParticleSystem.Burst(bursts[i].time, (short)bursts[i].count);
        ps.emission.SetBursts(b);
    }

    private static ParticleSystemRenderer Renderer(ParticleSystem ps, Material mat, ParticleSystemRenderMode mode, float fudge = 0f)
    {
        var r = ps.GetComponent<ParticleSystemRenderer>();
        r.renderMode = mode;
        r.sharedMaterial = mat;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
        r.sortingFudge = fudge;
        r.alignment = ParticleSystemRenderSpace.View;
        r.minParticleSize = 0f;
        r.maxParticleSize = 5f;
        return r;
    }

    private static Gradient Grad((Color c, float t)[] colors, (float a, float t)[] alphas)
    {
        var g = new Gradient();
        var ck = new GradientColorKey[colors.Length];
        for (int i = 0; i < colors.Length; i++)
            ck[i] = new GradientColorKey(colors[i].c, colors[i].t);
        var ak = new GradientAlphaKey[alphas.Length];
        for (int i = 0; i < alphas.Length; i++)
            ak[i] = new GradientAlphaKey(alphas[i].a, alphas[i].t);
        g.SetKeys(ck, ak);
        return g;
    }

    private static void ColorOverLife(ParticleSystem ps, Gradient g)
    {
        var col = ps.colorOverLifetime;
        col.enabled = true;
        col.color = new ParticleSystem.MinMaxGradient(g);
    }

    private static void SizeOverLife(ParticleSystem ps, AnimationCurve c)
    {
        var size = ps.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, c);
    }

    private static void Flipbook(ParticleSystem ps, int tiles, bool overLife)
    {
        var sheet = ps.textureSheetAnimation;
        sheet.enabled = true;
        sheet.mode = ParticleSystemAnimationMode.Grid;
        sheet.numTilesX = tiles;
        sheet.numTilesY = tiles;
        sheet.animation = ParticleSystemAnimationType.WholeSheet;
        sheet.cycleCount = 1;
        if (overLife)
        {
            sheet.frameOverTime = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0f, 1f, 1f));
            sheet.startFrame = 0f;
        }
        else
        {
            sheet.frameOverTime = new ParticleSystem.MinMaxCurve(0f);
            sheet.startFrame = new ParticleSystem.MinMaxCurve(0f, tiles * tiles - 0.001f);
        }
    }

    private static ParticleSystem Flash(Transform root, Material mat)
    {
        var ps = System(root, "Flash", 0.05f, 1, Vector3.zero, 0.9f);
        var main = ps.main;
        main.startLifetime = 0.14f;
        main.startSpeed = 0f;
        main.startSize = 4.2f;
        main.startColor = new Color(1f, 1f, 1f, 0.55f);
        Burst(ps, (0f, 1));
        var shape = ps.shape;
        shape.enabled = false;
        SizeOverLife(ps, new AnimationCurve(new Keyframe(0f, 0.55f), new Keyframe(0.25f, 1f), new Keyframe(1f, 1.1f)));
        ColorOverLife(ps, Grad(new[] { (Color.white, 0f), (Color.white, 1f) }, new[] { (1f, 0f), (0.8f, 0.3f), (0f, 1f) }));
        Renderer(ps, mat, ParticleSystemRenderMode.Billboard, -5f);
        return ps;
    }

    private static ParticleSystem Fireball(Transform root, Material mat)
    {
        var ps = System(root, "Fireball", 0.1f, 12, Vector3.zero, 0.75f);
        var main = ps.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.42f, 0.62f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(1.8f, 3.6f);
        main.startSize = new ParticleSystem.MinMaxCurve(2f, 2.8f);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.startColor = new Color(1f, 1f, 1f, 0.75f);
        Burst(ps, (0f, 5), (0.04f, 2));
        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.45f;
        var lim = ps.limitVelocityOverLifetime;
        lim.enabled = true;
        lim.limit = 0.6f;
        lim.dampen = 0.18f;
        var rot = ps.rotationOverLifetime;
        rot.enabled = true;
        rot.z = new ParticleSystem.MinMaxCurve(-1.2f, 1.2f);
        SizeOverLife(ps, new AnimationCurve(new Keyframe(0f, 0.45f), new Keyframe(0.3f, 1f), new Keyframe(1f, 1.25f)));
        ColorOverLife(ps, Grad(new[] { (Color.white, 0f), (Color.white, 1f) }, new[] { (1f, 0f), (0.85f, 0.4f), (0f, 1f) }));
        Flipbook(ps, 4, true);
        Renderer(ps, mat, ParticleSystemRenderMode.Billboard, -2f);
        return ps;
    }

    private static ParticleSystem Jet(Transform root, Material mat)
    {
        var ps = System(root, "Jet", 0.12f, 10, new Vector3(-90f, 0f, 0f), 0.3f);
        var main = ps.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.32f, 0.46f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(6f, 9.5f);
        main.startSize = new ParticleSystem.MinMaxCurve(1.2f, 1.8f);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.startColor = new Color(1f, 1f, 1f, 0.7f);
        Burst(ps, (0.02f, 4), (0.07f, 3));
        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 9f;
        shape.radius = 0.25f;
        var lim = ps.limitVelocityOverLifetime;
        lim.enabled = true;
        lim.limit = 1f;
        lim.dampen = 0.12f;
        SizeOverLife(ps, new AnimationCurve(new Keyframe(0f, 0.7f), new Keyframe(0.35f, 1f), new Keyframe(1f, 0.35f)));
        ColorOverLife(ps, Grad(new[] { (Color.white, 0f), (Color.white, 1f) }, new[] { (1f, 0f), (0.9f, 0.5f), (0f, 1f) }));
        Flipbook(ps, 4, true);
        Renderer(ps, mat, ParticleSystemRenderMode.Billboard, -3f);
        return ps;
    }

    private static ParticleSystem Smoke(Transform root, Material mat)
    {
        var ps = System(root, "Smoke", 0.2f, 12, new Vector3(-90f, 0f, 0f), 0.8f);
        var main = ps.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(1.1f, 1.7f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(1f, 2.4f);
        main.startSize = new ParticleSystem.MinMaxCurve(1.6f, 2.4f);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.3f, 0.26f, 0.24f, 0.78f), new Color(0.18f, 0.16f, 0.15f, 0.78f));
        Burst(ps, (0.05f, 6), (0.12f, 2));
        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Hemisphere;
        shape.radius = 0.6f;
        var vel = ps.velocityOverLifetime;
        vel.enabled = true;
        vel.space = ParticleSystemSimulationSpace.World;
        vel.x = new ParticleSystem.MinMaxCurve(0f, 0f);
        vel.y = new ParticleSystem.MinMaxCurve(0.5f, 0.9f);
        vel.z = new ParticleSystem.MinMaxCurve(0f, 0f);
        var lim = ps.limitVelocityOverLifetime;
        lim.enabled = true;
        lim.limit = 0.4f;
        lim.dampen = 0.1f;
        var rot = ps.rotationOverLifetime;
        rot.enabled = true;
        rot.z = new ParticleSystem.MinMaxCurve(-0.5f, 0.5f);
        SizeOverLife(ps, new AnimationCurve(new Keyframe(0f, 0.6f), new Keyframe(0.4f, 1.25f), new Keyframe(1f, 1.7f)));
        // Warm underlit at first (fire inside), then plain soot; fades in quickly, out slowly.
        ColorOverLife(ps, Grad(new[] { (new Color(1f, 0.62f, 0.4f), 0f), (Color.white, 0.25f), (new Color(0.85f, 0.85f, 0.85f), 1f) },
                               new[] { (0f, 0f), (1f, 0.12f), (0.7f, 0.55f), (0f, 1f) }));
        Flipbook(ps, 2, false);
        Renderer(ps, mat, ParticleSystemRenderMode.Billboard, 1f);
        return ps;
    }

    private static ParticleSystem Shards(Transform root, Material mat, Mesh mesh, Transform floor)
    {
        var ps = System(root, "Shards", 0.05f, 12, new Vector3(-90f, 0f, 0f), 0.7f);
        var main = ps.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.9f, 1.4f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(4.5f, 8f);
        main.startSize3D = false;
        main.startSize = new ParticleSystem.MinMaxCurve(0.14f, 0.26f);
        main.startRotation3D = true;
        main.startRotationX = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.startRotationY = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.startRotationZ = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.gravityModifier = 2.2f;
        Burst(ps, (0f, 9));
        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 62f;
        shape.radius = 0.3f;
        var rot = ps.rotationOverLifetime;
        rot.enabled = true;
        rot.separateAxes = true;
        rot.x = new ParticleSystem.MinMaxCurve(-9f, 9f);
        rot.y = new ParticleSystem.MinMaxCurve(-9f, 9f);
        rot.z = new ParticleSystem.MinMaxCurve(-9f, 9f);
        // Glowing hot iron cooling to dark, gone at the end.
        ColorOverLife(ps, Grad(new[] { (new Color(1f, 0.72f, 0.4f), 0f), (new Color(1f, 0.38f, 0.1f), 0.15f), (new Color(0.32f, 0.1f, 0.05f), 0.4f), (new Color(0.09f, 0.08f, 0.075f), 0.65f) },
                               new[] { (1f, 0f), (1f, 0.8f), (0f, 1f) }));
        SizeOverLife(ps, new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(0.8f, 1f), new Keyframe(1f, 0.2f)));
        FloorCollision(ps, floor, 0.35f, 0.55f);
        var r = Renderer(ps, mat, ParticleSystemRenderMode.Mesh);
        r.mesh = mesh;
        r.alignment = ParticleSystemRenderSpace.Local;
        return ps;
    }

    private static ParticleSystem Sparks(Transform root, Material mat, Transform floor)
    {
        var ps = System(root, "Sparks", 0.05f, 14, new Vector3(-90f, 0f, 0f), 0.6f);
        var main = ps.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.25f, 0.5f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(6f, 11f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.1f);
        main.gravityModifier = 1.2f;
        Burst(ps, (0f, 10));
        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 70f;
        shape.radius = 0.25f;
        ColorOverLife(ps, Grad(new[] { (Color.white, 0f), (new Color(1f, 0.5f, 0.2f), 1f) }, new[] { (1f, 0f), (1f, 0.6f), (0f, 1f) }));
        FloorCollision(ps, floor, 0.2f, 0.6f);
        var r = Renderer(ps, mat, ParticleSystemRenderMode.Stretch, -4f);
        r.velocityScale = 0.04f;
        r.lengthScale = 2.5f;
        return ps;
    }

    private static ParticleSystem Scorch(Transform root, Material mat)
    {
        var ps = System(root, "Scorch", 0.05f, 1, Vector3.zero, 0.03f);
        var main = ps.main;
        main.startLifetime = 2.6f;
        main.startSpeed = 0f;
        main.startSize = 4.2f;
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.startColor = new Color(1f, 1f, 1f, 0.9f);
        Burst(ps, (0.03f, 1));
        var shape = ps.shape;
        shape.enabled = false;
        SizeOverLife(ps, new AnimationCurve(new Keyframe(0f, 0.7f), new Keyframe(0.06f, 1f), new Keyframe(1f, 1.04f)));
        ColorOverLife(ps, Grad(new[] { (Color.white, 0f), (Color.white, 1f) }, new[] { (0f, 0f), (1f, 0.04f), (1f, 0.6f), (0f, 1f) }));
        Renderer(ps, mat, ParticleSystemRenderMode.HorizontalBillboard, 12f);
        return ps;
    }

    /// <summary>Pressure dome: see-through half sphere that swells from the Bloater out to the blast radius.</summary>
    private static ParticleSystem Dome(Transform root, Material mat, Mesh mesh)
    {
        var ps = System(root, "Dome", 0.05f, 1, Vector3.zero, 0f);
        var main = ps.main;
        main.startLifetime = 0.36f;
        main.startSpeed = 0f;
        main.startSize = 3f; // unit dome mesh: radius = size = blast radius 3 m
        main.startColor = new Color(1f, 1f, 1f, 1f);
        Burst(ps, (0f, 1));
        var shape = ps.shape;
        shape.enabled = false;
        // Ease-out: bursts out fast, then slows near the edge of the blast, like a real pressure wave.
        SizeOverLife(ps, new AnimationCurve(new Keyframe(0f, 0.1f, 0f, 5.5f), new Keyframe(0.3f, 0.78f, 1.2f, 1.2f), new Keyframe(1f, 1f, 0.12f, 0f)));
        // Hot orange at the burst, deepening to blood red as it thins out (user 2026-12-06: orange/red, was white).
        ColorOverLife(ps, Grad(new[] { (new Color(1f, 0.85f, 0.6f), 0f), (new Color(1f, 0.55f, 0.3f), 0.35f), (new Color(0.75f, 0.2f, 0.12f), 1f) },
                               new[] { (1f, 0f), (0.85f, 0.3f), (0f, 1f) }));
        var r = Renderer(ps, mat, ParticleSystemRenderMode.Mesh, 6f);
        r.mesh = mesh;
        r.alignment = ParticleSystemRenderSpace.Local; // dome stays upright
        return ps;
    }

    private static ParticleSystem Embers(Transform root, Material mat)
    {
        var ps = System(root, "Embers", 0.2f, 1, Vector3.zero, 0.04f);
        var main = ps.main;
        main.startLifetime = 1.3f;
        main.startSpeed = 0f;
        main.startSize = 3.2f;
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        Burst(ps, (0.05f, 1));
        var shape = ps.shape;
        shape.enabled = false;
        ColorOverLife(ps, Grad(new[] { (Color.white, 0f), (new Color(1f, 0.45f, 0.2f), 0.5f), (new Color(0.6f, 0.12f, 0.05f), 1f) },
                               new[] { (0f, 0f), (1f, 0.06f), (0.7f, 0.45f), (0f, 1f) }));
        Renderer(ps, mat, ParticleSystemRenderMode.HorizontalBillboard, 11f);
        return ps;
    }

    private static void FloorCollision(ParticleSystem ps, Transform floor, float bounce, float dampen)
    {
        var coll = ps.collision;
        coll.enabled = true;
        coll.type = ParticleSystemCollisionType.Planes;
        coll.mode = ParticleSystemCollisionMode.Collision3D;
        coll.SetPlane(0, floor);
        coll.bounce = bounce;
        coll.dampen = dampen;
        coll.lifetimeLoss = 0f;
        coll.radiusScale = 0.5f;
    }

    // ---------- Materials ----------

    private enum Blend { Opaque, Alpha, Additive }

    private static Material Mat(string name, Texture2D tex, Color color, Blend blend)
    {
        string path = $"{Folder}/{name}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m != null)
            return m;
        m = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit")) { name = name };
        AssetDatabase.CreateAsset(m, path);
        if (tex != null)
            m.SetTexture("_BaseMap", tex);
        m.SetColor("_BaseColor", color);
        if (blend != Blend.Opaque)
        {
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", blend == Blend.Additive ? 2f : 0f);
            m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)(blend == Blend.Additive ? UnityEngine.Rendering.BlendMode.One : UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha));
            m.SetFloat("_SrcBlendAlpha", (float)UnityEngine.Rendering.BlendMode.One);
            m.SetFloat("_DstBlendAlpha", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.SetKeyword(new UnityEngine.Rendering.LocalKeyword(m.shader, "_SURFACE_TYPE_TRANSPARENT"), true);
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        }
        EditorUtility.SetDirty(m);
        return m;
    }

    // ---------- Mesh ----------

    private static Material DomeMat()
    {
        string path = $"{Folder}/M_BlastDome.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m != null)
            return m;
        m = new Material(Shader.Find("Survivors/ShockDome")) { name = "M_BlastDome" };
        AssetDatabase.CreateAsset(m, path);
        m.SetColor("_Color", new Color(1f, 0.5f, 0.2f, 1f)); // orange/red pulse (user 2026-12-06)
        m.SetFloat("_RimStrength", 1.15f); // crisp bright outline, little face haze (tuned 2026-12-06)
        m.SetFloat("_Fill", 0.04f);
        m.SetFloat("_RimPower", 2.2f);
        EditorUtility.SetDirty(m);
        return m;
    }

    /// <summary>Unit half sphere (radius 1, base on y 0, open bottom), smooth normals, 32 x 10 segments.</summary>
    private static Mesh DomeMesh()
    {
        string path = $"{Folder}/BlastDome.asset";
        const int Seg = 32, Rings = 10;
        var verts = new Vector3[(Seg + 1) * (Rings + 1)];
        var tris = new int[Seg * Rings * 6];
        int vi = 0, ti = 0;
        for (int r = 0; r <= Rings; r++)
        {
            float lat = r / (float)Rings * Mathf.PI * 0.5f; // 0 = floor rim, pi/2 = top
            for (int sgm = 0; sgm <= Seg; sgm++)
            {
                float lon = sgm / (float)Seg * Mathf.PI * 2f;
                verts[vi++] = new Vector3(Mathf.Cos(lat) * Mathf.Cos(lon), Mathf.Sin(lat), Mathf.Cos(lat) * Mathf.Sin(lon));
            }
        }
        for (int r = 0; r < Rings; r++)
        for (int sgm = 0; sgm < Seg; sgm++)
        {
            int a = r * (Seg + 1) + sgm, b = a + Seg + 1;
            tris[ti++] = a; tris[ti++] = b; tris[ti++] = a + 1;
            tris[ti++] = a + 1; tris[ti++] = b; tris[ti++] = b + 1;
        }
        var normals = new Vector3[verts.Length];
        for (int i = 0; i < verts.Length; i++)
            normals[i] = verts[i].normalized;

        var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        bool create = mesh == null;
        if (create)
            mesh = new Mesh { name = "BlastDome" };
        mesh.Clear(); // in place via the Mesh API (CopySerialized leaves the GPU buffer stale)
        mesh.vertices = verts;
        mesh.normals = normals;
        mesh.triangles = tris;
        mesh.RecalculateBounds();
        if (create)
            AssetDatabase.CreateAsset(mesh, path);
        else
            EditorUtility.SetDirty(mesh);
        return mesh;
    }

    /// <summary>Irregular flat iron chunk (jittered octahedron, flat shaded), about 1 unit across.</summary>
    private static Mesh ShardMesh()
    {
        string path = $"{Folder}/BlastShard.asset";
        Vector3[] p =
        {
            new(0.5f, 0.05f, 0.08f), new(-0.42f, -0.04f, -0.1f), new(0.06f, 0.24f, -0.05f),
            new(-0.04f, -0.2f, 0.07f), new(0.1f, 0.02f, 0.36f), new(-0.08f, 0.03f, -0.3f),
        };
        int[] faces = { 0, 2, 4, 2, 1, 4, 1, 3, 4, 3, 0, 4, 2, 0, 5, 1, 2, 5, 3, 1, 5, 0, 3, 5 };
        var verts = new Vector3[faces.Length];
        var tris = new int[faces.Length];
        for (int i = 0; i < faces.Length; i++)
        {
            verts[i] = p[faces[i]];
            tris[i] = i;
        }
        var fresh = new Mesh { name = "BlastShard" };
        fresh.vertices = verts;
        fresh.triangles = tris;
        fresh.RecalculateNormals();
        fresh.RecalculateBounds();

        var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (mesh == null)
        {
            AssetDatabase.CreateAsset(fresh, path);
            return fresh;
        }
        // Copy via the Mesh API (CopySerialized leaves the GPU buffer stale, see CLAUDE.md).
        mesh.Clear();
        mesh.vertices = fresh.vertices;
        mesh.triangles = fresh.triangles;
        mesh.normals = fresh.normals;
        mesh.RecalculateBounds();
        EditorUtility.SetDirty(mesh);
        Object.DestroyImmediate(fresh);
        return mesh;
    }

    // ---------- Textures ----------

    private static Texture2D Bake(string name, int size, System.Func<int, int, int, Color> fn)
    {
        string path = $"{Folder}/{name}.png";
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
            tex.SetPixel(x, y, fn(x, y, size));
        tex.Apply();
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(path);
        var imp = (TextureImporter)AssetImporter.GetAtPath(path);
        imp.wrapMode = TextureWrapMode.Clamp;
        imp.mipmapEnabled = true;
        imp.alphaIsTransparency = true;
        imp.textureCompression = TextureImporterCompression.Uncompressed;
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    private static Texture2D Bake(string name, int size, System.Func<float, float, Color> fn) =>
        Bake(name, size, (x, y, s) => fn((x + 0.5f) / s * 2f - 1f, (y + 0.5f) / s * 2f - 1f));

    private static float Smoothstep(float a, float b, float x)
    {
        float t = Mathf.Clamp01((x - a) / (b - a));
        return t * t * (3f - 2f * t);
    }

    private static float Frac(float v) => v - Mathf.Floor(v);

    /// <summary>Soft cluster of lobes around the centre; lobes fixed per seed so frames stay continuous.</summary>
    private static float Lobes(float x, float y, float spread, float grow, int seed, int count)
    {
        float d = 0f;
        float core = Mathf.Sqrt(x * x + y * y) / (0.34f + grow * 0.7f);
        d = Mathf.Max(d, 1f - core);
        for (int k = 0; k < count; k++)
        {
            float a = Hash(k, 3, seed) * Mathf.PI * 2f;
            float dist = (0.25f + 0.75f * Hash(k, 5, seed)) * spread;
            float r = (0.2f + 0.14f * Hash(k, 7, seed)) + grow * (0.5f + 0.5f * Hash(k, 9, seed));
            float dx = x - Mathf.Cos(a) * dist, dy = y - Mathf.Sin(a) * dist;
            d = Mathf.Max(d, 1f - Mathf.Sqrt(dx * dx + dy * dy) / r);
        }
        return Mathf.Clamp01(d);
    }

    /// <summary>4x4 fire billow: hot white-yellow core -> orange -> dark red edge; grows, breaks up and cools.</summary>
    private static Color FirePixel(int px, int py, int size)
    {
        int frameSize = size / 4;
        int fx = px / frameSize, fyFromTop = 3 - py / frameSize;
        int f = fyFromTop * 4 + fx; // texture sheet: frame 0 = top-left, row-major
        float p = f / 15f;
        float u = (px % frameSize + 0.5f) / frameSize, v = (py % frameSize + 0.5f) / frameSize;
        // Content kept inside r < 0.8 of the cell: mip levels would bleed neighbour frames in as hard edges.
        float x = (u * 2f - 1f) * 1.25f, y = (v * 2f - 1f) * 1.25f;
        float r = Mathf.Sqrt(x * x + y * y);

        float dens = Lobes(x, y, 0.15f + 0.3f * p, 0.08f + 0.22f * p, 911, 6);
        float n = Fbm(Frac(u * 0.9f + p * 0.37f), Frac(v * 0.9f - p * 0.53f), 4, 4, 917);
        float n2 = Fbm(Frac(u + 0.31f), Frac(v + p * 0.2f), 8, 3, 919);
        dens = dens * (0.75f + 0.5f * n) - (0.15f + 0.55f * p) * (1f - n2) * 0.6f;
        float alpha = Smoothstep(0.04f, 0.3f, dens) * (1f - Smoothstep(0.85f, 1.15f, r)) * (1f - 0.6f * Smoothstep(0.45f, 1f, p));
        float heat = dens * (1.15f - 0.95f * p) + (n - 0.5f) * 0.25f;

        Color c;
        if (heat > 0.7f) c = Color.Lerp(new Color(1f, 0.7f, 0.3f), new Color(1f, 0.86f, 0.58f), Smoothstep(0.7f, 0.95f, heat));
        else if (heat > 0.42f) c = Color.Lerp(new Color(0.95f, 0.4f, 0.1f), new Color(1f, 0.74f, 0.32f), Smoothstep(0.42f, 0.7f, heat));
        else if (heat > 0.18f) c = Color.Lerp(new Color(0.5f, 0.12f, 0.04f), new Color(0.95f, 0.4f, 0.1f), Smoothstep(0.18f, 0.42f, heat));
        else c = Color.Lerp(new Color(0.16f, 0.04f, 0.02f), new Color(0.5f, 0.12f, 0.04f), Smoothstep(0f, 0.18f, heat));
        c.a = alpha;
        return c;
    }

    /// <summary>2x2 smoke puffs: lumpy, lit from the top-left (RGB grey shade, tinted by the particle colour).</summary>
    private static Color SmokePixel(int px, int py, int size)
    {
        int frameSize = size / 2;
        int f = (1 - py / frameSize) * 2 + px / frameSize;
        float u = (px % frameSize + 0.5f) / frameSize, v = (py % frameSize + 0.5f) / frameSize;
        float x = (u * 2f - 1f) * 1.2f, y = (v * 2f - 1f) * 1.2f; // padding against mip bleed
        float r = Mathf.Sqrt(x * x + y * y);
        float dens = Lobes(x, y, 0.32f, 0.12f, 1201 + f * 17, 5);
        float n = Fbm(u, v, 4, 4, 1231 + f);
        dens = dens * (0.7f + 0.6f * n) - 0.08f;
        float alpha = Smoothstep(0.02f, 0.45f, dens) * (1f - Smoothstep(0.82f, 0.98f, r)) * 0.95f;
        float light = Mathf.Clamp01(0.5f + 0.55f * (-x * 0.6f + y * 0.8f)) * 0.45f + 0.5f + (n - 0.5f) * 0.3f;
        return new Color(light, light, light, alpha);
    }

    /// <summary>Burn mark: charcoal blotch with a ragged edge, ash rim, short soot streaks.</summary>
    private static Color ScorchPixel(float x, float y)
    {
        float r = Mathf.Sqrt(x * x + y * y);
        float a = Mathf.Atan2(y, x);
        float ca = Mathf.Cos(a) * 0.45f + 0.5f, sa = Mathf.Sin(a) * 0.45f + 0.5f;
        float edgeN = Fbm(ca, sa, 4, 3, 1301);
        float edge = 0.6f + 0.2f * edgeN;
        float blotch = 1f - Smoothstep(edge - 0.2f, edge, r);
        float spokes = Mathf.Pow(Mathf.Abs(Mathf.Sin(a * 4.5f + edgeN * 3f)), 24f);
        float streak = spokes * Smoothstep(0.25f, 0.45f, r) * (1f - Smoothstep(0.6f, 0.95f, r));
        float grain = Fbm(x * 0.5f + 0.5f, y * 0.5f + 0.5f, 16, 3, 1307);
        float alpha = Mathf.Clamp01(Mathf.Max(blotch * (0.72f + 0.28f * grain), streak * 0.35f) + Mathf.Clamp01(1f - r / 0.35f) * 0.15f);
        alpha *= 1f - Smoothstep(0.92f, 1f, r);
        float ash = Smoothstep(edge - 0.3f, edge - 0.05f, r) * (1f - Smoothstep(edge - 0.05f, edge + 0.05f, r));
        Color c = Color.Lerp(new Color(0.045f, 0.035f, 0.03f), new Color(0.17f, 0.15f, 0.14f), ash * 0.8f + grain * 0.2f);
        c.a = alpha;
        return c;
    }

    /// <summary>Glowing speckles + faint core in the scorch (additive: RGB x A).</summary>
    private static Color EmberPixel(int px, int py, int size)
    {
        float x = (px + 0.5f) / size * 2f - 1f, y = (py + 0.5f) / size * 2f - 1f;
        float r = Mathf.Sqrt(x * x + y * y);
        float fall = Mathf.Clamp01(1f - r / 0.6f);
        float speck = Hash(px / 3, py / 3, 1401) > 0.9f ? 1f : 0f;
        speck *= 0.5f + 0.5f * Hash(px / 3, py / 3, 1403);
        float core = Mathf.Pow(Mathf.Clamp01(1f - r / 0.38f), 2f) * 0.45f;
        float v = Mathf.Clamp01(speck * fall + core);
        return new Color(1f, 0.42f + 0.3f * v, 0.12f + 0.15f * v, v);
    }

    private static Color GlowPixel(float x, float y)
    {
        float a = Mathf.Clamp01(1f - Mathf.Sqrt(x * x + y * y));
        return new Color(1f, 1f, 1f, a * a * a);
    }
}
