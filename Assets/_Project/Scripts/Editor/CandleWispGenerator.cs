using System.IO;
using UnityEditor;
using UnityEngine;
using static ProceduralNoise;

/// <summary>
/// Candle Wisp look (user 2026-12-03): fire shaped like ghost faces, made of particles, soul-sand-like
/// brown ghost faces in the flame (inspiration only, own art), black aura trail behind. Rebuilds
/// Prefabs/Weapons/CandleWisp.prefab in place (HomingProjectile, hit radius and the WeaponData
/// reference stay):
///  - T_SoulFlameFaces: 64 x 64 point-filtered 2x2 flipbook, four 32 px ghost faces made of flame
///    (flame tongues on top, wavy ghost tail below, dark navy eye + mouth hollows, deep blue outline,
///    banded azure -> icy white core; blue since user 2026-12-06, was amber). Azure, not pure blue:
///    the grade's split toning pushes blue toward violet. Faces: scream, wail, grin, hollow stare.
///  - "Face": local-space particles, one big face riding the wisp, faces cross-fade and rise a little.
///  - "Flames": world-space small face flames shed behind, rising and shrinking (the fire trail).
///  - Root TrailRenderer -> M_WispTrail (Survivors/FogTrail, dark azure head -> black: dark aura left behind).
///  - Old sphere "Visual" removed. Materials made once.
/// Menu: Tools/Survivors/Build Candle Wisp.
/// </summary>
public static class CandleWispGenerator
{
    private const string Folder = "Assets/_Project/Art/Weapons/CandleWisp";
    private const string PrefabPath = "Assets/_Project/Prefabs/Weapons/CandleWisp.prefab";
    private const int Frame = 32;

    [MenuItem("Tools/Survivors/Build Candle Wisp")]
    public static void Build()
    {
        CharacterGenUtil.EnsureFolder("Assets/_Project/Art/Weapons");
        CharacterGenUtil.EnsureFolder(Folder);

        var sheet = BakeSheet();
        var flame = MatOnce("M_SoulFlame", "Survivors/SoulFlameParticle", m => m.SetTexture("_MainTex", sheet));
        var trail = MatOnce("M_WispTrail", "Survivors/FogTrail", m =>
        {
            m.SetColor("_HeadColor", new Color(0.04f, 0.08f, 0.18f, 1f)); // dark azure smoulder at the wisp (user 2026-12-06: blue)
            m.SetColor("_TailColor", new Color(0f, 0f, 0f, 1f));
            m.SetFloat("_Opacity", 1f);
            m.SetFloat("_NoiseScale", 3f);
            m.SetFloat("_Breakup", 0.45f);
        });

        var root = PrefabUtility.LoadPrefabContents(PrefabPath);
        try
        {
            int layer = root.layer;
            var oldVisual = root.transform.Find("Visual");
            if (oldVisual != null)
                Object.DestroyImmediate(oldVisual.gameObject);

            BuildFace(Child(root.transform, "Face", layer), flame);
            BuildFlames(Child(root.transform, "Flames", layer), flame);
            SetupTrail(root, trail);
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
        AssetDatabase.SaveAssets();
        Debug.Log("Candle Wisp built.");
    }

    // ---------- Particles ----------

    private static GameObject Child(Transform parent, string name, int layer)
    {
        var t = parent.Find(name);
        if (t == null)
        {
            t = new GameObject(name).transform;
            t.SetParent(parent, false);
        }
        t.localPosition = Vector3.zero;
        t.localRotation = Quaternion.identity;
        t.localScale = Vector3.one;
        t.gameObject.layer = layer;
        return t.gameObject;
    }

    private static ParticleSystem Particles(GameObject go)
    {
        if (!go.TryGetComponent(out ParticleSystem ps))
            ps = go.AddComponent<ParticleSystem>();
        return ps;
    }

    private static void Flipbook(ParticleSystem ps)
    {
        var sheet = ps.textureSheetAnimation;
        sheet.enabled = true;
        sheet.mode = ParticleSystemAnimationMode.Grid;
        sheet.numTilesX = 2;
        sheet.numTilesY = 2;
        sheet.animation = ParticleSystemAnimationType.WholeSheet;
        sheet.frameOverTime = new ParticleSystem.MinMaxCurve(0f); // one face per particle
        sheet.startFrame = new ParticleSystem.MinMaxCurve(0f, 3.999f);
        sheet.cycleCount = 1;
    }

    /// <summary>The big ghost face riding the wisp: faces cross-fade, swell and rise a little.</summary>
    private static void BuildFace(GameObject go, Material mat)
    {
        var ps = Particles(go);
        var main = ps.main;
        main.duration = 1f;
        main.loop = true;
        main.playOnAwake = true;
        main.prewarm = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.3f, 0.42f);
        main.startSpeed = 0f;
        main.startSize = new ParticleSystem.MinMaxCurve(0.7f, 0.85f);
        main.startRotation = 0f; // faces stay upright
        main.startColor = new ParticleSystem.MinMaxGradient(Color.white, new Color(0.75f, 0.87f, 1f));
        main.simulationSpace = ParticleSystemSimulationSpace.Local;
        main.scalingMode = ParticleSystemScalingMode.Hierarchy;
        main.maxParticles = 12;

        var emission = ps.emission;
        emission.rateOverTime = 11f;
        emission.rateOverDistance = 0f;

        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.04f;

        var vel = ps.velocityOverLifetime;
        vel.enabled = true;
        vel.space = ParticleSystemSimulationSpace.World;
        vel.x = new ParticleSystem.MinMaxCurve(0f, 0f);
        vel.y = new ParticleSystem.MinMaxCurve(0.25f, 0.5f);
        vel.z = new ParticleSystem.MinMaxCurve(0f, 0f);

        var size = ps.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.75f), new Keyframe(0.4f, 1f), new Keyframe(1f, 0.85f)));

        var col = ps.colorOverLifetime;
        col.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(0.6f, 0.74f, 0.92f), 1f) },
                  new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.25f), new GradientAlphaKey(0.9f, 0.6f), new GradientAlphaKey(0f, 1f) });
        col.color = g;

        Flipbook(ps);
        var r = go.GetComponent<ParticleSystemRenderer>();
        r.renderMode = ParticleSystemRenderMode.Billboard;
        r.sharedMaterial = mat;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
        r.sortingFudge = -2f; // over the shed flames
    }

    /// <summary>Small ghost-face flames left behind, rising, darkening and shrinking (world space).</summary>
    private static void BuildFlames(GameObject go, Material mat)
    {
        var ps = Particles(go);
        var main = ps.main;
        main.duration = 1f;
        main.loop = true;
        main.playOnAwake = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.22f, 0.4f);
        main.startSpeed = 0f;
        main.startSize = new ParticleSystem.MinMaxCurve(0.28f, 0.45f);
        main.startRotation = 0f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.scalingMode = ParticleSystemScalingMode.Hierarchy;
        main.maxParticles = 40;

        var emission = ps.emission;
        emission.rateOverTime = 40f;
        emission.rateOverDistance = 0f;

        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.15f;

        var vel = ps.velocityOverLifetime;
        vel.enabled = true;
        vel.space = ParticleSystemSimulationSpace.World;
        vel.x = new ParticleSystem.MinMaxCurve(-0.2f, 0.2f);
        vel.y = new ParticleSystem.MinMaxCurve(0.9f, 1.7f);
        vel.z = new ParticleSystem.MinMaxCurve(-0.2f, 0.2f);

        var size = ps.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0.2f)));

        var col = ps.colorOverLifetime;
        col.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(0.22f, 0.33f, 0.56f), 1f) },
                  new[] { new GradientAlphaKey(0.9f, 0f), new GradientAlphaKey(0.7f, 0.5f), new GradientAlphaKey(0f, 1f) });
        col.color = g;

        Flipbook(ps);
        var r = go.GetComponent<ParticleSystemRenderer>();
        r.renderMode = ParticleSystemRenderMode.Billboard;
        r.sharedMaterial = mat;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
    }

    /// <summary>Black aura behind the wisp (Survivors/FogTrail, cleared by Projectile.Launch on reuse).</summary>
    private static void SetupTrail(GameObject root, Material mat)
    {
        if (!root.TryGetComponent(out TrailRenderer t))
            t = root.AddComponent<TrailRenderer>();
        t.time = 0.45f;
        t.minVertexDistance = 0.08f;
        t.widthMultiplier = 0.7f;
        t.widthCurve = new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 1.8f)); // aura spreads behind
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                  new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
        t.colorGradient = g;
        t.textureMode = LineTextureMode.Stretch;
        t.alignment = LineAlignment.View;
        t.numCapVertices = 3;
        t.sharedMaterial = mat;
        t.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        t.receiveShadows = false;
    }

    // ---------- Flipbook ----------

    private static Texture2D BakeSheet()
    {
        string path = $"{Folder}/T_SoulFlameFaces.png";
        int size = Frame * 2;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        for (int f = 0; f < 4; f++)
        {
            // Texture sheet animation: frame 0 = top-left, row-major, rows from the top.
            int ox = (f % 2) * Frame, oy = (1 - f / 2) * Frame;
            Color[] px = PaintFrame(f);
            for (int y = 0; y < Frame; y++)
            for (int x = 0; x < Frame; x++)
                tex.SetPixel(ox + x, oy + y, px[y * Frame + x]);
        }
        tex.Apply();
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(path);
        var imp = (TextureImporter)AssetImporter.GetAtPath(path);
        imp.alphaIsTransparency = true;
        imp.filterMode = FilterMode.Point;
        imp.mipmapEnabled = false;
        imp.wrapMode = TextureWrapMode.Clamp;
        imp.textureCompression = TextureImporterCompression.Uncompressed;
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    private static bool Ellipse(float u, float v, float cx, float cy, float rx, float ry, float rotDeg = 0f)
    {
        float a = rotDeg * Mathf.Deg2Rad;
        float dx = u - cx, dy = v - cy;
        float x = dx * Mathf.Cos(a) + dy * Mathf.Sin(a), y = -dx * Mathf.Sin(a) + dy * Mathf.Cos(a);
        return x * x / (rx * rx) + y * y / (ry * ry) <= 1f;
    }

    /// <summary>Flame-shaped ghost head: round face, three flame tongues on top, wavy tail below.</summary>
    private static bool Silhouette(float u, float v, int f)
    {
        if (Ellipse(u, v, 0.5f, 0.42f, 0.3f, 0.29f))
            return true;
        float shift = (f - 1.5f) * 0.03f;
        float tongue = 0f;
        float[] cx = { 0.31f + shift, 0.5f - shift * 0.5f, 0.69f + shift };
        float[] h = { 0.55f + 0.1f * (f % 2), 1f, 0.65f + 0.1f * ((f + 1) % 2) };
        for (int k = 0; k < 3; k++)
        {
            float d = (u - cx[k]) / 0.1f;
            tongue = Mathf.Max(tongue, h[k] * Mathf.Exp(-d * d));
        }
        float top = 0.6f + 0.36f * tongue;
        if (v >= 0.42f && v <= top && Mathf.Abs(u - 0.5f) < 0.31f)
            return true;
        if (v > 0.03f && v < 0.2f)
        {
            float w = 0.2f * (v / 0.2f);
            float c = 0.5f + 0.06f * Mathf.Sin(v * 22f + f * 1.7f);
            return Mathf.Abs(u - c) < w;
        }
        return false;
    }

    /// <summary>Eyes + mouth hollows per face: 0 scream, 1 wail, 2 grin, 3 hollow stare.</summary>
    private static bool Hollow(float u, float v, int f)
    {
        switch (f)
        {
            case 0:
                return Ellipse(u, v, 0.38f, 0.5f, 0.07f, 0.075f) || Ellipse(u, v, 0.62f, 0.5f, 0.07f, 0.075f)
                       || Ellipse(u, v, 0.5f, 0.29f, 0.085f, 0.11f);
            case 1:
                return Ellipse(u, v, 0.38f, 0.5f, 0.08f, 0.05f, -22f) || Ellipse(u, v, 0.62f, 0.5f, 0.08f, 0.05f, 22f)
                       || Ellipse(u, v, 0.5f, 0.27f, 0.06f, 0.13f);
            case 2:
                return Ellipse(u, v, 0.38f, 0.52f, 0.08f, 0.04f, -24f) || Ellipse(u, v, 0.62f, 0.52f, 0.08f, 0.04f, 24f) // angry slant
                       || (Ellipse(u, v, 0.5f, 0.32f, 0.19f, 0.1f) && !Ellipse(u, v, 0.5f, 0.38f, 0.2f, 0.09f));
            default:
                return Ellipse(u, v, 0.37f, 0.49f, 0.085f, 0.105f) || Ellipse(u, v, 0.63f, 0.49f, 0.085f, 0.105f)
                       || Ellipse(u, v, 0.5f, 0.27f, 0.05f, 0.045f);
        }
    }

    private static Color[] PaintFrame(int f)
    {
        var inside = new bool[Frame, Frame];
        var hole = new bool[Frame, Frame];
        for (int y = 0; y < Frame; y++)
        for (int x = 0; x < Frame; x++)
        {
            float u = (x + 0.5f) / Frame, v = (y + 0.5f) / Frame;
            inside[x, y] = Silhouette(u, v, f);
            hole[x, y] = inside[x, y] && Hollow(u, v, f);
        }

        bool In(bool[,] m, int x, int y) => x >= 0 && y >= 0 && x < Frame && y < Frame && m[x, y];

        var px = new Color[Frame * Frame];
        for (int y = 0; y < Frame; y++)
        for (int x = 0; x < Frame; x++)
        {
            if (!inside[x, y])
            {
                px[y * Frame + x] = new Color(0f, 0f, 0f, 0f);
                continue;
            }
            float u = (x + 0.5f) / Frame, v = (y + 0.5f) / Frame;
            bool edge = !In(inside, x - 1, y) || !In(inside, x + 1, y) || !In(inside, x, y - 1) || !In(inside, x, y + 1);
            bool holeRim = !hole[x, y] && (In(hole, x - 1, y) || In(hole, x + 1, y) || In(hole, x, y - 1) || In(hole, x, y + 1));

            Color c;
            if (hole[x, y])
                c = new Color(0.025f, 0.04f, 0.09f, 1f); // dark navy hollow
            else if (edge)
                c = new Color(0.06f, 0.15f, 0.34f, 0.92f); // deep blue outline
            else
            {
                // Heat: hottest low in the face, cooler toward the flame tips; pixel noise for texture.
                float dx = (u - 0.5f) / 0.3f, dy = (v - 0.36f) / 0.45f;
                float heat = 1f - Mathf.Sqrt(dx * dx + dy * dy);
                heat += (Hash(x, y, 1501 + f) - 0.5f) * 0.25f + (Fbm(u, v * 0.6f, 4, 2, 1511 + f) - 0.5f) * 0.3f;
                if (heat > 0.62f) c = new Color(0.82f, 0.95f, 1f);
                else if (heat > 0.38f) c = new Color(0.36f, 0.76f, 1f);
                else if (heat > 0.15f) c = new Color(0.12f, 0.46f, 0.9f);
                else c = new Color(0.06f, 0.22f, 0.56f);
                if (holeRim)
                    c *= 0.6f; // carved edge round the hollows
                c.a = 1f;
            }
            px[y * Frame + x] = c;
        }
        return px;
    }

    private static Material MatOnce(string name, string shader, System.Action<Material> init)
    {
        string path = $"{Folder}/{name}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m != null)
            return m;
        m = new Material(Shader.Find(shader)) { name = name };
        AssetDatabase.CreateAsset(m, path);
        init?.Invoke(m);
        EditorUtility.SetDirty(m);
        return m;
    }
}
