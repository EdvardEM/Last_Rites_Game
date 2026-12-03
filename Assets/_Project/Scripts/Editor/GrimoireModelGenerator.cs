using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using static ProceduralNoise;

/// <summary>
/// Cursed Grimoire book look (user 2026-12-03): old, ruined, cracked, evil book with an eye in the
/// middle of the cover, orbiting with a foggy black + purple trail. Rebuilds the Visual of
/// Prefabs/Weapons/CursedBook.prefab in place (the OrbitProjectile, hit radius and WeaponData reference
/// stay) and restyles its trail.
///  - Mesh Art/Weapons/Grimoire/Grimoire_Book: faceted slabs for the covers (warped, bumpy leather,
///    chipped corners, raised mound round the eye), ragged page block, ridged round spine, iron corner
///    guards with spikes, iron clasp + lock spike, two torn pages sticking out, fleshy eyelid mound.
///    Submeshes: cover / leather / pages / iron / flesh. Book lies flat, cover up, spine at -X, +Z along
///    the orbit (Visual keeps the -25 deg outward tilt).
///  - "Eye" child: sphere + Survivors/GrimoireEye + GrimoireEye (darting glances).
///  - Textures (point filtered): cover 64 px (mottled leather, tooled border, grime, veins + cracks
///    spreading from the eye, cracks glow violet through an emission map), leather / pages / iron /
///    flesh 32 px. Simple Lit materials, made once.
///  - Root TrailRenderer -> Survivors/FogTrail (violet head, black tail, world-space fog noise);
///    "Smoke" child = world-space black-purple puffs (T_FogPuff).
/// Menu: Tools/Survivors/Build Grimoire.
/// </summary>
public static class GrimoireModelGenerator
{
    private const string Folder = "Assets/_Project/Art/Weapons/Grimoire";
    private const string PrefabPath = "Assets/_Project/Prefabs/Weapons/CursedBook.prefab";
    private const string FogPuffPath = "Assets/_Project/VFX/Textures/T_FogPuff.png";

    private const int SubCover = 0, SubLeather = 1, SubPages = 2, SubIron = 3, SubFlesh = 4;

    // Book size (m).
    private const float W = 0.74f, L = 0.96f;
    private static readonly Vector3 EyeCenter = new(0.02f, 0.11f, 0f);
    private const float EyeRadius = 0.1f;

    [MenuItem("Tools/Survivors/Build Grimoire")]
    public static void Build()
    {
        EnsureFolder("Assets/_Project/Art/Weapons");
        EnsureFolder(Folder);

        var cover = CoverMaterial();
        var leather = LitOnce("M_Grimoire_Leather", Paint("T_Grimoire_Leather", 32, LeatherPixel));
        var pages = LitOnce("M_Grimoire_Pages", Paint("T_Grimoire_Pages", 32, PagesPixel));
        var iron = LitOnce("M_Grimoire_Iron", Paint("T_Grimoire_Iron", 32, IronPixel), 0.35f);
        var flesh = LitOnce("M_Grimoire_Flesh", Paint("T_Grimoire_Flesh", 32, FleshPixel), 0.3f);
        var eye = MatOnce("M_Grimoire_Eye", "Survivors/GrimoireEye", null);
        var trail = MatOnce("M_GrimoireTrail", "Survivors/FogTrail", null);
        var smoke = MatOnce("M_GrimoireSmoke", "Survivors/BloodParticle", m =>
        {
            m.SetTexture("_MainTex", AssetDatabase.LoadAssetAtPath<Texture2D>(FogPuffPath));
            m.SetFloat("_Brightness", 1f);
        });

        var mesh = CharacterGenUtil.SaveMesh(Folder, "Grimoire_Book", CharacterGenUtil.ToMesh(BuildBook()));

        var root = PrefabUtility.LoadPrefabContents(PrefabPath);
        try
        {
            int layer = root.layer;
            var visual = root.transform.Find("Visual");
            if (visual == null)
            {
                visual = new GameObject("Visual").transform;
                visual.SetParent(root.transform, false);
            }
            BuildModel(visual, layer, mesh, new[] { cover, leather, pages, iron, flesh }, eye);
            SetupTrail(root, trail);
            SetupSmoke(root.transform, layer, smoke);

            var orbit = root.GetComponent<OrbitProjectile>();
            var so = new SerializedObject(orbit);
            so.FindProperty("visual").objectReferenceValue = visual;
            so.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
        AssetDatabase.SaveAssets();
        Debug.Log("Grimoire built.");
    }

    // ---------- Prefab parts ----------

    private static void BuildModel(Transform visual, int layer, Mesh mesh, Material[] mats, Material eyeMat)
    {
        for (int i = visual.childCount - 1; i >= 0; i--)
            Object.DestroyImmediate(visual.GetChild(i).gameObject);
        visual.gameObject.layer = layer;
        visual.localPosition = Vector3.zero;
        visual.localEulerAngles = new Vector3(0f, 0f, -25f); // tilt toward the outside so the cover reads
        visual.localScale = Vector3.one;

        var book = new GameObject("Book", typeof(MeshFilter), typeof(MeshRenderer)) { layer = layer };
        book.transform.SetParent(visual, false);
        book.GetComponent<MeshFilter>().sharedMesh = mesh;
        var r = book.GetComponent<MeshRenderer>();
        r.sharedMaterials = mats;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;

        var sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        Mesh sphereMesh = sphere.GetComponent<MeshFilter>().sharedMesh;
        Object.DestroyImmediate(sphere);
        var eye = new GameObject("Eye", typeof(MeshFilter), typeof(MeshRenderer)) { layer = layer };
        eye.transform.SetParent(visual, false);
        eye.transform.localPosition = EyeCenter;
        eye.transform.localScale = Vector3.one * EyeRadius * 2f;
        eye.GetComponent<MeshFilter>().sharedMesh = sphereMesh;
        var er = eye.GetComponent<MeshRenderer>();
        er.sharedMaterial = eyeMat;
        er.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        eye.AddComponent<GrimoireEye>();
    }

    private static void SetupTrail(GameObject root, Material mat)
    {
        if (!root.TryGetComponent(out TrailRenderer t))
            t = root.AddComponent<TrailRenderer>();
        t.time = 0.7f;
        t.minVertexDistance = 0.08f;
        t.widthMultiplier = 0.85f;
        t.widthCurve = new AnimationCurve(new Keyframe(0f, 0.7f), new Keyframe(1f, 1.4f)); // fog spreads out behind
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                  new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.8f, 0.5f), new GradientAlphaKey(0f, 1f) });
        t.colorGradient = g;
        t.textureMode = LineTextureMode.Stretch;
        t.alignment = LineAlignment.View;
        t.numCapVertices = 3;
        t.sharedMaterial = mat;
        t.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        t.receiveShadows = false;
    }

    private static void SetupSmoke(Transform root, int layer, Material mat)
    {
        var t = root.Find("Smoke");
        if (t == null)
        {
            t = new GameObject("Smoke").transform;
            t.SetParent(root, false);
        }
        t.gameObject.layer = layer;
        if (!t.TryGetComponent(out ParticleSystem ps))
            ps = t.gameObject.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.duration = 1f;
        main.loop = true;
        main.playOnAwake = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.7f, 1.2f);
        main.startSpeed = 0f;
        main.startSize = new ParticleSystem.MinMaxCurve(0.5f, 0.85f);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.03f, 0f, 0.05f, 1f), new Color(0.48f, 0.14f, 0.74f, 0.9f));
        main.simulationSpace = ParticleSystemSimulationSpace.World; // left behind along the orbit
        main.scalingMode = ParticleSystemScalingMode.Hierarchy;
        main.maxParticles = 90;

        var emission = ps.emission;
        emission.rateOverTime = 45f;
        emission.rateOverDistance = 0f;

        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.18f;

        var vel = ps.velocityOverLifetime;
        vel.enabled = true;
        vel.space = ParticleSystemSimulationSpace.World;
        vel.x = new ParticleSystem.MinMaxCurve(-0.1f, 0.1f);
        vel.y = new ParticleSystem.MinMaxCurve(0.1f, 0.35f);
        vel.z = new ParticleSystem.MinMaxCurve(-0.1f, 0.1f);

        var size = ps.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.6f), new Keyframe(1f, 2.2f)));

        var rot = ps.rotationOverLifetime;
        rot.enabled = true;
        rot.z = new ParticleSystem.MinMaxCurve(-0.8f, 0.8f);

        var col = ps.colorOverLifetime;
        col.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(0.4f, 0.35f, 0.45f), 1f) },
                  new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(0f, 1f) });
        col.color = g;

        var r = t.GetComponent<ParticleSystemRenderer>();
        r.renderMode = ParticleSystemRenderMode.Billboard;
        r.sharedMaterial = mat;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
    }

    // ---------- Mesh ----------

    private static LowPolyMesh BuildBook()
    {
        var m = new LowPolyMesh(5) { UvTile = 0.25f };

        // Top cover: bumpy warped leather, raised mound round the eye, full 0..1 UV for the cover art.
        Slab(m, SubCover, SubLeather, Vector2.zero, W, L, 0.075f, 0.11f, 10, 13, 11, 0.011f, 0.035f, true,
             (x, z) =>
             {
                 float r = new Vector2(x - EyeCenter.x, z - EyeCenter.z).magnitude;
                 return 0.022f * (1f - Smooth(0.09f, 0.2f, r));
             });
        // Bottom cover (underside rarely seen) and the ragged page block.
        Slab(m, SubLeather, SubLeather, Vector2.zero, W, L, -0.11f, -0.075f, 6, 8, 23, 0.005f, 0.035f, false, null);
        Slab(m, SubPages, SubPages, new Vector2(0.008f, 0f), 0.675f, 0.9f, -0.077f, 0.077f, 6, 8, 37, 0.004f, 0.018f, false, null);

        // Round spine with raised bands.
        Matrix4x4 spine = Matrix4x4.TRS(new Vector3(-0.33f, 0f, -0.47f), Quaternion.Euler(90f, 0f, 0f), Vector3.one);
        m.Lathe(SubLeather, new[] { V(0f, 0f), V(0.095f, 0f), V(0.106f, 0.02f), V(0.106f, 0.92f), V(0.095f, 0.94f), V(0f, 0.94f) }, 9, spine);
        foreach (float z in new[] { 0.14f, 0.36f, 0.58f, 0.8f })
            m.Lathe(SubLeather, new[] { V(0.104f, z - 0.018f), V(0.117f, z - 0.006f), V(0.117f, z + 0.006f), V(0.104f, z + 0.018f) }, 9, spine);

        // Iron corner guards: spiked on the cover, plain under the book.
        for (int sx = -1; sx <= 1; sx += 2)
        for (int sz = -1; sz <= 1; sz += 2)
        {
            var corner = new Vector3(sx * (W * 0.5f - 0.012f), 0f, sz * (L * 0.5f - 0.012f));
            CornerGuard(m, corner, sx, sz, 0.106f, 0.128f, true);
            CornerGuard(m, corner, sx, sz, -0.124f, -0.106f, false);
        }

        // Clasp: strap over the fore edge, lock plate with a spike.
        m.Box(SubIron, new Vector3(0.325f, 0.12f, 0f), new Vector3(0.1f, 0.018f, 0.075f), Quaternion.identity);
        m.Box(SubIron, new Vector3(0.325f, -0.118f, 0f), new Vector3(0.1f, 0.018f, 0.075f), Quaternion.identity);
        m.Box(SubIron, new Vector3(0.38f, 0f, 0f), new Vector3(0.018f, 0.25f, 0.075f), Quaternion.identity);
        m.Box(SubIron, new Vector3(0.392f, 0f, 0f), new Vector3(0.03f, 0.075f, 0.1f), Quaternion.identity);
        m.Lathe(SubIron, new[] { V(0.022f, 0f), V(0f, 0.06f) }, 4,
                Matrix4x4.TRS(new Vector3(0.405f, 0f, 0f), Quaternion.FromToRotation(Vector3.up, Vector3.right), Vector3.one), 45f);

        // Torn pages sticking out of the fore edge.
        TornPage(m, 0.22f, 0.035f, 7f, 101);
        TornPage(m, -0.27f, -0.03f, -11f, 211);

        // Fleshy eyelid mound round the eye (open in the middle).
        Matrix4x4 lid = Matrix4x4.Translate(new Vector3(EyeCenter.x, 0f, EyeCenter.z));
        m.Lathe(SubFlesh, new[] { V(0.17f, 0.114f), V(0.15f, 0.134f), V(0.125f, 0.152f), V(0.1f, 0.162f), V(0.082f, 0.152f), V(0.078f, 0.132f) }, 14, lid, 7f);
        return m;
    }

    private static Vector2 V(float r, float y) => new(r, y);

    /// <summary>
    /// Grid-topped slab: bumpy top at y1 (fbm + extra), ragged chipped outline, walls down to y0, flat
    /// bottom. Top UV = 0..1 over the slab when <paramref name="fullUv"/>, else metres.
    /// </summary>
    private static void Slab(LowPolyMesh m, int topSub, int sideSub, Vector2 c, float w, float l, float y0, float y1,
                             int nx, int nz, int seed, float bump, float chip, bool fullUv, System.Func<float, float, float> extra)
    {
        var P = new Vector3[nx + 1, nz + 1];
        for (int i = 0; i <= nx; i++)
        for (int j = 0; j <= nz; j++)
        {
            float u = (float)i / nx, v = (float)j / nz;
            float x = (u - 0.5f) * w, z = (v - 0.5f) * l;
            float h = y1 + (Fbm(u, v, 3, 3, seed) - 0.5f) * 2f * bump;
            if (extra != null)
                h += extra(x + c.x, z + c.y);
            bool edgeX = i == 0 || i == nx, edgeZ = j == 0 || j == nz;
            float dx = 0f, dz = 0f;
            if (edgeX)
                dx = -Mathf.Sign(x) * Hash(i, j, seed + 1) * chip;
            if (edgeZ)
                dz = -Mathf.Sign(z) * Hash(i, j, seed + 2) * chip;
            if (edgeX && edgeZ)
            {
                // Corners worn away.
                dx *= 1.8f;
                dz *= 1.8f;
            }
            if (edgeX || edgeZ)
                h -= bump * 0.9f + Hash(i, j, seed + 3) * bump; // rounded, worn rim
            P[i, j] = new Vector3(x + dx + c.x, h, z + dz + c.y);
        }

        Vector2 Uv(int i, int j, Vector3 p) => fullUv ? new Vector2((float)i / nx, (float)j / nz) : new Vector2(p.x, p.z) / m.UvTile;

        for (int i = 0; i < nx; i++)
        for (int j = 0; j < nz; j++)
        {
            Vector3 a = P[i, j], b = P[i + 1, j], cc = P[i + 1, j + 1], d = P[i, j + 1];
            Tri(m, topSub, a, b, cc, Uv(i, j, a), Uv(i + 1, j, b), Uv(i + 1, j + 1, cc), Vector3.up);
            Tri(m, topSub, a, cc, d, Uv(i, j, a), Uv(i + 1, j + 1, cc), Uv(i, j + 1, d), Vector3.up);
        }

        // Outline loop.
        var loop = new List<Vector3>();
        for (int i = 0; i < nx; i++) loop.Add(P[i, 0]);
        for (int j = 0; j < nz; j++) loop.Add(P[nx, j]);
        for (int i = nx; i > 0; i--) loop.Add(P[i, nz]);
        for (int j = nz; j > 0; j--) loop.Add(P[0, j]);

        var center = new Vector3(c.x, y0, c.y);
        float acc = 0f;
        for (int k = 0; k < loop.Count; k++)
        {
            Vector3 p = loop[k], q = loop[(k + 1) % loop.Count];
            Vector3 pb = new(p.x, y0, p.z), qb = new(q.x, y0, q.z);
            Vector3 mid = (p + q) * 0.5f;
            Vector3 outward = new Vector3(mid.x - c.x, 0f, mid.z - c.y);
            float len = Vector3.Distance(pb, qb) / m.UvTile;
            m.QuadUv(sideSub, pb, qb, q, p, new Vector2(acc, 0f), new Vector2(acc + len, 0f), new Vector2(acc + len, 1f), new Vector2(acc, 1f), outward);
            acc += len;
            m.Triangle(sideSub, center, qb, pb, Vector3.down);
        }
    }

    private static void Tri(LowPolyMesh m, int sub, Vector3 a, Vector3 b, Vector3 c, Vector2 ua, Vector2 ub, Vector2 uc, Vector3 outward)
    {
        int ia = m.Add(a, ua), ib = m.Add(b, ub), ic = m.Add(c, uc);
        m.Tri(sub, ia, ib, ic, outward);
    }

    /// <summary>Triangular iron plate over a corner, optional spike leaning out.</summary>
    private static void CornerGuard(LowPolyMesh m, Vector3 corner, int sx, int sz, float y0, float y1, bool spike)
    {
        const float leg = 0.17f;
        Vector3 a = corner, b = corner - new Vector3(sx * leg, 0f, 0f), c = corner - new Vector3(0f, 0f, sz * leg);
        Vector3 up = Vector3.up * (y1 - y0);
        Vector3 a0 = a + Vector3.up * y0, b0 = b + Vector3.up * y0, c0 = c + Vector3.up * y0;
        Vector3 a1 = a0 + up, b1 = b0 + up, c1 = c0 + up;
        m.Triangle(SubIron, a1, b1, c1, Vector3.up);
        m.Triangle(SubIron, a0, b0, c0, Vector3.down);
        Vector3 mid = (a0 + b0 + c0) / 3f;
        void Side(Vector3 p0, Vector3 q0, Vector3 q1, Vector3 p1) => m.Quad(SubIron, p0, q0, q1, p1, (p0 + q0) * 0.5f - mid);
        Side(a0, b0, b1, a1);
        Side(b0, c0, c1, b1);
        Side(c0, a0, a1, c1);
        // Rivets.
        m.Box(SubIron, Vector3.Lerp(a1, b1, 0.55f) - new Vector3(0f, 0f, sz * 0.03f) + Vector3.up * 0.005f, Vector3.one * 0.018f, Quaternion.Euler(0f, 45f, 0f));
        m.Box(SubIron, Vector3.Lerp(a1, c1, 0.55f) - new Vector3(sx * 0.03f, 0f, 0f) + Vector3.up * 0.005f, Vector3.one * 0.018f, Quaternion.Euler(0f, 45f, 0f));
        if (!spike)
            return;
        Vector3 basePos = Vector3.Lerp(a1, mid + up, 0.45f);
        Vector3 lean = (new Vector3(sx, 0f, sz).normalized * 0.6f + Vector3.up).normalized;
        m.Lathe(SubIron, new[] { V(0.024f, 0f), V(0.012f, 0.04f), V(0f, 0.085f) }, 4,
                Matrix4x4.TRS(basePos, Quaternion.FromToRotation(Vector3.up, lean), Vector3.one), 45f);
    }

    /// <summary>Torn page poking out of the fore edge (+X), two-sided, jagged outer edge.</summary>
    private static void TornPage(LowPolyMesh m, float z0, float y, float tiltDeg, int seed)
    {
        var pts = new List<Vector3> { new(0.3f, 0f, z0 - 0.09f) };
        int n = 7;
        for (int k = 0; k <= n; k++)
        {
            float t = (float)k / n;
            float reach = 0.4f + 0.06f * Hash(k, 1, seed) + 0.03f * Mathf.Sin(t * Mathf.PI);
            pts.Add(new Vector3(reach, 0f, z0 - 0.08f + t * 0.16f));
        }
        pts.Add(new Vector3(0.3f, 0f, z0 + 0.09f));
        var rot = Quaternion.Euler(0f, 0f, tiltDeg);
        var origin = new Vector3(0.3f, y, 0f);
        for (int k = 0; k < pts.Count; k++)
            pts[k] = origin + rot * (pts[k] - new Vector3(0.3f, 0f, 0f));
        Vector3 center = Vector3.zero;
        foreach (var p in pts)
            center += p;
        center /= pts.Count;
        var ring = pts.ToArray();
        Vector3 nrm = rot * Vector3.up;
        m.Fan(SubPages, center, ring, nrm);
        m.Fan(SubPages, center, ring, -nrm);
    }

    // ---------- Textures ----------

    private delegate Color PixelFn(int x, int y, int size);

    private static Texture2D Paint(string name, int size, PixelFn fn)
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
        imp.filterMode = FilterMode.Point;
        imp.mipmapEnabled = false;
        imp.wrapMode = TextureWrapMode.Repeat;
        imp.textureCompression = TextureImporterCompression.Uncompressed;
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    private static Color Leather(float u, float v, int seed)
    {
        float n = Fbm(u, v, 6, 4, seed);
        float scuff = Fbm(u, v, 12, 3, seed + 5);
        var c = Color.Lerp(new Color(0.1f, 0.05f, 0.07f), new Color(0.3f, 0.16f, 0.17f), n);
        if (scuff > 0.66f)
            c = Color.Lerp(c, new Color(0.28f, 0.18f, 0.17f), (scuff - 0.66f) * 2.2f); // worn scuffs
        return c;
    }

    private static Color LeatherPixel(int x, int y, int s)
    {
        float u = (x + 0.5f) / s, v = (y + 0.5f) / s;
        Color c = Leather(u, v, 501);
        // A few small dark cracks.
        float crack = Mathf.Abs(Fbm(u, v, 4, 2, 509) - 0.5f);
        if (crack < 0.018f)
            c *= 0.35f;
        c.a = 1f;
        return c;
    }

    private static bool[,] coverCracks;
    private static float[,] coverVeins;

    private static Color CoverPixel(int x, int y, int s)
    {
        if (coverCracks == null || coverCracks.GetLength(0) != s)
            BuildCoverMaps(s);
        float u = (x + 0.5f) / s, v = (y + 0.5f) / s;
        Color c = Leather(u, v, 601);

        // Grime toward the edges, tooled border groove + highlight.
        float edge = Mathf.Min(Mathf.Min(u, 1f - u), Mathf.Min(v, 1f - v));
        c *= Mathf.Lerp(0.55f, 1f, Smooth(0f, 0.12f, edge));
        int b = Mathf.RoundToInt(s * 0.1f);
        bool onBorder = (x == b || x == s - 1 - b) && y >= b && y <= s - 1 - b || (y == b || y == s - 1 - b) && x >= b && x <= s - 1 - b;
        bool belowBorder = (x == b + 1 || x == s - 2 - b) && y > b && y < s - 1 - b || (y == b + 1 || y == s - 2 - b) && x > b && x < s - 1 - b;
        if (onBorder)
            c *= 0.45f;
        else if (belowBorder)
            c *= 1.35f;

        // Dark fleshy halo round the eye with veins.
        float er = new Vector2(u - (0.5f + EyeCenter.x / W), v - 0.5f).magnitude;
        c = Color.Lerp(c, new Color(0.16f, 0.03f, 0.05f), (1f - Smooth(0.1f, 0.22f, er)) * 0.7f);
        float vein = coverVeins[x, y];
        if (vein > 0f)
            c = Color.Lerp(c, new Color(0.38f, 0.03f, 0.07f), vein);

        if (coverCracks[x, y])
            c = new Color(0.025f, 0.005f, 0.03f);
        else if (Near(coverCracks, x, y))
            c *= 0.6f;
        c.a = 1f;
        return c;
    }

    private static Color CoverGlowPixel(int x, int y, int s)
    {
        if (coverCracks == null || coverCracks.GetLength(0) != s)
            BuildCoverMaps(s);
        float g = coverCracks[x, y] ? 1f : 0f; // thin: only the crack itself glows
        return new Color(g, g, g, 1f);
    }

    private static bool Near(bool[,] map, int x, int y)
    {
        int s = map.GetLength(0);
        for (int dx = -1; dx <= 1; dx++)
        for (int dy = -1; dy <= 1; dy++)
        {
            int nx = x + dx, ny = y + dy;
            if (nx >= 0 && ny >= 0 && nx < s && ny < s && map[nx, ny])
                return true;
        }
        return false;
    }

    /// <summary>Cracks spreading out from the eye (branching random walks) + a few from the edges; veins round the eye.</summary>
    private static void BuildCoverMaps(int s)
    {
        coverCracks = new bool[s, s];
        coverVeins = new float[s, s];
        var rng = new System.Random(4242);
        float cx = (0.5f + EyeCenter.x / W) * s, cy = 0.5f * s;

        void Walk(float x, float y, float angle, int steps, int depth, bool[,] map, float[,] veinMap, float veinValue)
        {
            for (int k = 0; k < steps; k++)
            {
                angle += (float)(rng.NextDouble() - 0.5) * 0.9f;
                x += Mathf.Cos(angle);
                y += Mathf.Sin(angle);
                int ix = Mathf.RoundToInt(x), iy = Mathf.RoundToInt(y);
                if (ix < 1 || iy < 1 || ix >= s - 1 || iy >= s - 1)
                    return;
                if (map != null)
                    map[ix, iy] = true;
                else
                    veinMap[ix, iy] = Mathf.Max(veinMap[ix, iy], veinValue * (1f - (float)k / steps));
                if (map != null && depth < 2 && rng.NextDouble() < 0.1)
                    Walk(x, y, angle + (rng.NextDouble() < 0.5 ? -1f : 1f) * (0.6f + (float)rng.NextDouble() * 0.6f),
                         steps / 3, depth + 1, map, null, 0f);
            }
        }

        const int cracks = 7;
        for (int k = 0; k < cracks; k++)
        {
            float a = (k + (float)rng.NextDouble() * 0.6f) / cracks * Mathf.PI * 2f;
            float r0 = 0.13f * s;
            Walk(cx + Mathf.Cos(a) * r0, cy + Mathf.Sin(a) * r0, a, (int)(s * (0.28f + 0.2f * (float)rng.NextDouble())), 0, coverCracks, null, 0f);
        }
        for (int k = 0; k < 4; k++)
        {
            // Edge cracks heading inward.
            int side = k % 4;
            float t = 0.2f + 0.6f * (float)rng.NextDouble();
            Vector2 p = side switch { 0 => new Vector2(t * s, 1), 1 => new Vector2(s - 2, t * s), 2 => new Vector2(t * s, s - 2), _ => new Vector2(1, t * s) };
            float a = Mathf.Atan2(cy - p.y, cx - p.x);
            Walk(p.x, p.y, a, (int)(s * 0.18f), 1, coverCracks, null, 0f);
        }
        for (int k = 0; k < 12; k++)
        {
            float a = (float)rng.NextDouble() * Mathf.PI * 2f;
            float r0 = 0.1f * s;
            Walk(cx + Mathf.Cos(a) * r0, cy + Mathf.Sin(a) * r0, a, (int)(s * 0.14f), 0, null, coverVeins, 0.85f);
        }
    }

    private static Color PagesPixel(int x, int y, int s)
    {
        float u = (x + 0.5f) / s, v = (y + 0.5f) / s;
        float n = Fbm(u, v, 4, 3, 701);
        var c = Color.Lerp(new Color(0.36f, 0.28f, 0.17f), new Color(0.6f, 0.5f, 0.34f), n);
        if (y % 2 == 0)
            c *= 0.82f; // page edges
        float stain = Fbm(u, v, 3, 3, 709);
        if (stain > 0.62f)
            c = Color.Lerp(c, new Color(0.2f, 0.1f, 0.05f), (stain - 0.62f) * 2.5f);
        if (Hash(x, y, 713) > 0.96f)
            c = new Color(0.3f, 0.03f, 0.04f); // blood specks
        c.a = 1f;
        return c;
    }

    private static Color IronPixel(int x, int y, int s)
    {
        float u = (x + 0.5f) / s, v = (y + 0.5f) / s;
        float n = Fbm(u, v, 4, 3, 801);
        var c = Color.Lerp(new Color(0.08f, 0.08f, 0.09f), new Color(0.26f, 0.25f, 0.27f), n);
        float rust = Fbm(u, v, 6, 3, 809);
        if (rust > 0.58f)
            c = Color.Lerp(c, new Color(0.32f, 0.12f, 0.05f), (rust - 0.58f) * 2.4f);
        c.a = 1f;
        return c;
    }

    private static Color FleshPixel(int x, int y, int s)
    {
        float u = (x + 0.5f) / s, v = (y + 0.5f) / s;
        float n = Fbm(u, v, 4, 3, 901);
        var c = Color.Lerp(new Color(0.18f, 0.03f, 0.05f), new Color(0.42f, 0.12f, 0.13f), n);
        if (Mathf.Abs(Fbm(u, v, 5, 2, 907) - 0.5f) < 0.025f)
            c = new Color(0.12f, 0.0f, 0.06f); // veins
        c.a = 1f;
        return c;
    }

    // ---------- Materials (made once) ----------

    private static Material LitOnce(string name, Texture2D tex, float smoothness = 0.1f)
    {
        string path = $"{Folder}/{name}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m != null)
            return m;
        m = new Material(Shader.Find(CharacterGenUtil.LitShaderName)) { name = name };
        AssetDatabase.CreateAsset(m, path);
        m.SetTexture("_BaseMap", tex);
        m.SetColor("_BaseColor", Color.white);
        m.SetColor("_SpecColor", new Color(0.2f, 0.2f, 0.2f));
        m.SetFloat("_Smoothness", smoothness);
        EditorUtility.SetDirty(m);
        return m;
    }

    /// <summary>Cover: painted leather + cracks glowing violet through an emission map.</summary>
    private static Material CoverMaterial()
    {
        coverCracks = null;
        var baseTex = Paint("T_Grimoire_Cover", 64, CoverPixel);
        var glowTex = Paint("T_Grimoire_CoverGlow", 64, CoverGlowPixel);
        string path = $"{Folder}/M_Grimoire_Cover.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = LitOnce("M_Grimoire_Cover", baseTex, 0.15f);
            m.SetTexture("_EmissionMap", glowTex);
            m.SetColor("_EmissionColor", new Color(0.5f, 0.12f, 1f) * 0.35f);
        }
        var keyword = new UnityEngine.Rendering.LocalKeyword(m.shader, "_EMISSION");
        if (!m.IsKeywordEnabled(keyword))
        {
            m.SetKeyword(keyword, true);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        }
        EditorUtility.SetDirty(m);
        return m;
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

    private static void EnsureFolder(string folder) => CharacterGenUtil.EnsureFolder(folder);
}
