using System.IO;
using UnityEditor;
using UnityEngine;
using static ProceduralNoise;

/// <summary>
/// Bakes the level-up screen art (Diablo-like weathered grey stone, chipped edges, crack network):
///  - T_UI_LevelUpFrame.png (1280 x 800, UI 1:1): big slab with a dark recessed floor for the
///    columns, a pointed gable crest with a header plaque, corner bosses with iron spikes, side spikes
///    and a bottom pendant.
///  - T_UI_UpgradeColumn.png (480 x 960, UI 240 x 480): stone lancet-window trim (pointed arch,
///    keystone, springing corbels, base plinth). Window is transparent: the fluid shows through.
///  - T_UI_UpgradeColumnMask.png: window shape (a bit larger, hidden under the trim). Sprite of the
///    fluid Image; Survivors/UI/RarityFluid uses its alpha as the shape.
/// Also creates M_UI_RarityFluid once (never overwritten: values may be hand-tuned).
/// Shapes are signed distance fields -> height field lit from the top-left, like GothicUiGenerator.
/// Menu: Tools/Survivors/Bake Level-Up UI.
/// </summary>
public static class LevelUpUiGenerator
{
    private const string Folder = "Assets/_Project/UI/Textures";
    public const string FramePath = Folder + "/T_UI_LevelUpFrame.png";
    public const string ColumnPath = Folder + "/T_UI_UpgradeColumn.png";
    public const string MaskPath = Folder + "/T_UI_UpgradeColumnMask.png";
    public const string MaterialPath = "Assets/_Project/Materials/M_UI_RarityFluid.mat";
    private const string NoisePath = "Assets/_Project/Art/Textures/Fog/T_FogNoise.png";

    private const int FrameW = 1280, FrameH = 800;
    private const int ColW = 480, ColH = 960;

    // Column lancet geometry (texture px). Outer and window arcs share centres (concentric trim).
    private const float ColCx = 240f, ColHw = 232f, ColR = 300f, ColSpring = 656f, ColBottom = 10f;
    private const float ColTrim = 26f, ColWindowBottom = 78f;

    private enum Mat { Stone, Dark, Iron }

    private delegate void Sampler(float x, float y, out float h, out float a, out Mat m);

    [MenuItem("Tools/Survivors/Bake Level-Up UI")]
    public static void BakeAll()
    {
        Directory.CreateDirectory(Folder);
        Bake(FrameW, FrameH, SampleFrame, FramePath, 101, 1f);
        Bake(ColW, ColH, SampleColumn, ColumnPath, 202, 0.5f);
        BakeMask();
        AssetDatabase.Refresh();
        foreach (string path in new[] { FramePath, ColumnPath, MaskPath })
            ImportAsSprite(path);
        EnsureMaterial();
        Debug.Log("Level-up UI baked: " + FramePath + ", " + ColumnPath + ", " + MaskPath);
    }

    // ---------------------------------------------------------------- shared bake

    /// <param name="uiScale">UI px per texture px (detail noise scales with it so both match on screen).</param>
    private static void Bake(int w, int h, Sampler sampler, string path, int seed, float uiScale)
    {
        var height = new float[w * h];
        var cover = new float[w * h];
        var crack = new float[w * h];
        var mat = new Mat[w * h];
        float s = uiScale; // texture px -> UI px

        for (int y = 0; y < h; y++)
        for (int x = 0; x < w; x++)
        {
            sampler(x + 0.5f, y + 0.5f, out float hh, out float a, out Mat m);
            int i = y * w + x;
            cover[i] = a;
            mat[i] = m;
            if (a <= 0f)
                continue;
            // Detail in UI px so the column (2x texture) and the frame (1x) look the same on screen.
            float ux = x * s, uy = y * s;
            if (m != Mat.Iron)
            {
                // Pitted, rugged stone surface.
                float rough = Fbm3(new Vector3(ux * 0.06f, uy * 0.06f, 1f), 4, seed);
                float pit = Smooth(0.28f, 0.18f, Noise3(new Vector3(ux * 0.35f, uy * 0.35f, 2f), seed + 3));
                hh += (rough - 0.5f) * 0.22f - pit * 0.1f;
                float c = Crack(ux, uy, seed) * (m == Mat.Dark ? 0.5f : 1f); // calmer recess floor
                crack[i] = c;
                hh -= 0.6f * c;
            }
            height[i] = hh;
        }

        var px = new Color32[w * h];
        Vector3 light = new Vector3(-0.5f, 0.65f, 0.6f).normalized;
        Vector3 half = (light + Vector3.forward).normalized;
        float heightScale = 7f / Mathf.Max(0.25f, s); // same apparent relief at 2x resolution
        for (int y = 0; y < h; y++)
        for (int x = 0; x < w; x++)
        {
            int i = y * w + x;
            if (cover[i] <= 0f)
            {
                px[i] = new Color32(0, 0, 0, 0);
                continue;
            }
            float dx = height[y * w + Mathf.Min(x + 1, w - 1)] - height[y * w + Mathf.Max(x - 1, 0)];
            float dy = height[Mathf.Min(y + 1, h - 1) * w + x] - height[Mathf.Max(y - 1, 0) * w + x];
            Vector3 n = new Vector3(-dx * heightScale, -dy * heightScale, 1f).normalized;
            float diff = Mathf.Max(0f, Vector3.Dot(n, light));
            float specDot = Mathf.Max(0f, Vector3.Dot(n, half));
            float slope = Mathf.Sqrt(dx * dx + dy * dy) * heightScale;

            float ux = x * s, uy = y * s;
            var p = new Vector3(ux * 0.03f, uy * 0.03f, 0f);
            float tone = Fbm3(p, 4, seed + 11);
            float grain = Noise3(p * 12f, seed + 17);
            Color albedo;
            float specStrength, specPower;
            switch (mat[i])
            {
                case Mat.Iron:
                    albedo = new Color(0.13f, 0.13f, 0.14f) * Mathf.Lerp(0.8f, 1.1f, tone);
                    specStrength = 0.55f; specPower = 22f;
                    break;
                case Mat.Dark:
                    albedo = new Color(0.12f, 0.115f, 0.115f) * Mathf.Lerp(0.7f, 1.15f, tone) * Mathf.Lerp(0.85f, 1.05f, grain);
                    specStrength = 0.06f; specPower = 8f;
                    break;
                default:
                    albedo = Color.Lerp(new Color(0.27f, 0.27f, 0.28f), new Color(0.47f, 0.46f, 0.44f), tone)
                             * Mathf.Lerp(0.82f, 1.06f, grain);
                    // Dark weathering streaks + grime.
                    float grime = Smooth(0.55f, 0.75f, Fbm3(p * 0.6f + new Vector3(4f, 9f, 0f), 4, seed + 23));
                    albedo = Color.Lerp(albedo, new Color(0.12f, 0.12f, 0.12f), grime * 0.55f);
                    specStrength = 0.1f; specPower = 10f;
                    break;
            }
            // Worn, lighter raised edges; black cracks.
            if (mat[i] != Mat.Iron)
                albedo = Color.Lerp(albedo, albedo * 1.45f, Smooth(0.3f, 0.9f, slope) * Mathf.Clamp01(height[i]));
            albedo *= 1f - 0.85f * crack[i];

            float cavity = Mathf.Lerp(0.4f, 1f, Mathf.Clamp01(height[i] * 1.3f + 0.2f));
            Color c = albedo * (0.3f + 0.9f * diff) * cavity + Color.white * (Mathf.Pow(specDot, specPower) * specStrength);
            c.a = cover[i];
            px[i] = c;
        }

        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.SetPixels32(px);
        tex.Apply();
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
    }

    /// <summary>0..1 crack strength: fine patchy crack network + a few long fractures (UI px).</summary>
    private static float Crack(float x, float y, int seed)
    {
        float wobX = (Fbm3(new Vector3(x * 0.05f, y * 0.05f, 3f), 2, seed + 41) - 0.5f) * 16f;
        float wobY = (Fbm3(new Vector3(x * 0.05f, y * 0.05f, 7f), 2, seed + 43) - 0.5f) * 16f;

        Worley(x + wobX, y + wobY, 46f, seed + 51, out float a1, out float a2);
        float fine = 1f - Smooth(0.3f, 1.3f, (a2 - a1) * 0.5f);
        fine *= Smooth(0.56f, 0.64f, Fbm3(new Vector3(x * 0.012f, y * 0.012f, 11f), 3, seed + 53));

        Worley(x + wobX * 1.6f, y + wobY * 1.6f, 150f, seed + 61, out float b1, out float b2);
        float large = 1f - Smooth(0.4f, 1.9f, (b2 - b1) * 0.5f);
        large *= Smooth(0.47f, 0.56f, Fbm3(new Vector3(x * 0.006f, y * 0.006f, 17f), 3, seed + 63));

        return Mathf.Max(fine * 0.75f, large);
    }

    /// <summary>Nearest and second-nearest feature point distance (same units as x, y).</summary>
    private static void Worley(float x, float y, float cell, int seed, out float f1, out float f2)
    {
        float gx = x / cell, gy = y / cell;
        int ix = Mathf.FloorToInt(gx), iy = Mathf.FloorToInt(gy);
        f1 = f2 = float.MaxValue;
        for (int oy = -1; oy <= 1; oy++)
        for (int ox = -1; ox <= 1; ox++)
        {
            int cx = ix + ox, cy = iy + oy;
            float fx = cx + Hash(cx, cy, seed), fy = cy + Hash(cx, cy, seed + 7);
            float d = Mathf.Sqrt((fx - gx) * (fx - gx) + (fy - gy) * (fy - gy));
            if (d < f1) { f2 = f1; f1 = d; }
            else if (d < f2) f2 = d;
        }
        f1 *= cell;
        f2 *= cell;
    }

    // ---------------------------------------------------------------- big frame

    /// <summary>
    /// Frame layout (texture px = UI px, y up). Slab centre (640, 380), half (596, 336).
    /// Recess (column floor) centre (640, 370), half (548, 288) -> UI centre (0, -30) from frame centre.
    /// Header plaque centre (640, 712) -> UI (0, 312).
    /// </summary>
    private static void SampleFrame(float x, float y, out float h, out float a, out Mat m)
    {
        var p = new Vector2(x, y);
        m = Mat.Stone;
        float chip = Chip(x, y, 301);

        // Slab, recess, moulding.
        float sdOuter = SdRoundBox(p - new Vector2(640f, 380f), new Vector2(596f, 336f), 26f) + chip;
        float sdRecess = SdRoundBox(p - new Vector2(640f, 370f), new Vector2(548f, 288f), 14f) + chip * 0.25f;
        float hSlab = Bevel(-sdOuter, 11f);
        float recess = Bevel(-sdRecess, 7f);
        hSlab -= 0.72f * recess;
        hSlab += 0.3f * Line(sdRecess - 13f, 3.5f);               // raised lip round the recess
        hSlab -= 0.32f * Line(sdOuter + 19f, 1.6f);                // engraved line inset from the edge
        // Masonry joints on the band (between engraved line and lip).
        bool onBand = sdRecess > 20f && sdOuter < -22f;
        if (onBand)
        {
            float jw = (Fbm3(new Vector3(x * 0.04f, y * 0.04f, 5f), 2, 307) - 0.5f) * 5f;
            float joint = 0f;
            foreach (float jx in new[] { 300f, 980f })
                joint = Mathf.Max(joint, Line(x - jx + jw, 1.4f) * (Mathf.Abs(y - 380f) > 290f ? 1f : 0f));
            foreach (float jy in new[] { 210f, 560f })
                joint = Mathf.Max(joint, Line(y - jy + jw, 1.4f) * (Mathf.Abs(x - 640f) > 550f ? 1f : 0f));
            hSlab -= 0.4f * joint;
        }
        bool recessFloor = sdRecess < 0f;

        // Gable crest with the header plaque.
        float sdCrest = SdConvex(p, new[]
        {
            new Vector2(340f, 664f), new Vector2(940f, 664f), new Vector2(940f, 742f),
            new Vector2(640f, 793f), new Vector2(340f, 742f),
        }) + chip;
        float hCrest = 1.2f * Bevel(-sdCrest, 10f) - 0.3f * Line(sdCrest + 11f, 1.6f);
        float sdPlaque = SdRoundBox(p - new Vector2(640f, 712f), new Vector2(252f, 34f), 8f);
        hCrest -= 0.62f * Bevel(-sdPlaque, 6f);
        bool plaque = sdPlaque < 0f;

        // Bottom pendant with a round boss.
        float sdPend = SdConvex(p, new[]
        {
            new Vector2(510f, 64f), new Vector2(770f, 64f), new Vector2(770f, 36f),
            new Vector2(640f, 7f), new Vector2(510f, 36f),
        }) + chip;
        float hPend = 1.1f * Bevel(-sdPend, 8f);
        float rp = Vector2.Distance(p, new Vector2(640f, 38f));
        if (rp < 17f)
            hPend = Mathf.Max(hPend, 1.15f + 0.4f * Dome(rp, 17f));

        // Side spikes at mid height.
        float sdSide = Mathf.Min(
            SdConvex(p, new[] { new Vector2(56f, 340f), new Vector2(56f, 420f), new Vector2(10f, 380f) }),
            SdConvex(p, new[] { new Vector2(1224f, 420f), new Vector2(1224f, 340f), new Vector2(1270f, 380f) })) + chip;
        float hSide = 0.95f * Bevel(-sdSide, 6f);

        // Corner bosses: diagonal diamond + round boss + iron spike.
        float sdCorner = float.MaxValue, hCorner = 0f;
        bool iron = false;
        foreach (var cc in new[] { new Vector2(44f, 44f), new Vector2(1236f, 44f), new Vector2(44f, 716f), new Vector2(1236f, 716f) })
        {
            Vector2 d = p - cc;
            float u = (d.x + d.y) * 0.7071f, v = (d.x - d.y) * 0.7071f;
            float sdDiamond = (Mathf.Abs(u) + Mathf.Abs(v) * 2.2f - 52f) * 0.6f + chip;
            float r = d.magnitude;
            float sdBoss = r - 30f + chip * 0.5f;
            float hc = Mathf.Max(0.9f * Bevel(-sdDiamond, 5f), 1.25f * Bevel(-sdBoss, 7f));
            if (sdBoss < 0f)
                hc -= 0.35f * Line(r - 21f, 2f); // carved ring
            if (r < 12f)
            {
                hc = 1.3f + 0.6f * Dome(r, 12f);
                iron = true;
            }
            sdCorner = Mathf.Min(sdCorner, Mathf.Min(sdDiamond, sdBoss));
            hCorner = Mathf.Max(hCorner, hc);
        }

        h = Mathf.Max(Mathf.Max(hSlab, hCrest), Mathf.Max(Mathf.Max(hPend, hSide), hCorner));
        float minSd = Mathf.Min(Mathf.Min(sdOuter, sdCrest), Mathf.Min(Mathf.Min(sdPend, sdSide), sdCorner));
        a = Mathf.Clamp01(0.5f - minSd);

        bool crestOnTop = hCrest >= h - 0.001f && sdCrest < 0f;
        if (iron && hCorner >= h - 0.001f)
            m = Mat.Iron;
        else if (crestOnTop ? plaque : (recessFloor && hSlab >= h - 0.001f))
            m = Mat.Dark;
    }

    // ---------------------------------------------------------------- column trim

    private static void SampleColumn(float x, float y, out float h, out float a, out Mat m)
    {
        var p = new Vector2(x, y);
        m = Mat.Stone;
        float chip = Chip(x * 0.5f, y * 0.5f, 401) * 1.4f; // noise in UI px, size in texture px

        float sdOuter = SdLancet(p, ColHw, ColR, ColBottom) + chip;
        float sdWindow = SdLancet(p, ColHw - ColTrim, ColR - ColTrim, ColWindowBottom);
        float sdTrim = Mathf.Max(sdOuter, -sdWindow);
        float hTrim = Mathf.Min(Bevel(-sdOuter, 9f), Bevel(sdWindow, 8f));
        hTrim -= 0.3f * Line(sdWindow - ColTrim * 0.5f, 2f) * (y > ColWindowBottom + 8f ? 1f : 0f); // groove

        // Keystone at the apex.
        float apex = ColSpring + Mathf.Sqrt(ColR * ColR - (ColR - ColHw) * (ColR - ColHw));
        Vector2 k = p - new Vector2(ColCx, apex - 34f);
        float sdKey = (Mathf.Abs(k.x) * 1.25f + Mathf.Abs(k.y) - 30f) * 0.7f + chip;
        float hKey = 1.25f * Bevel(-sdKey, 5f);

        // Springing corbels.
        float sdCorbel = Mathf.Min(
            SdRoundBox(p - new Vector2(ColCx - ColHw + 16f, ColSpring), new Vector2(18f, 13f), 3f),
            SdRoundBox(p - new Vector2(ColCx + ColHw - 16f, ColSpring), new Vector2(18f, 13f), 3f)) + chip;
        float hCorbel = 1.15f * Bevel(-sdCorbel, 4f);

        // Base plinth: recessed slot.
        float sdSlot = SdRoundBox(p - new Vector2(ColCx, 44f), new Vector2(172f, 15f), 5f);
        bool slot = sdSlot < 0f && sdTrim < 0f;
        if (slot)
            hTrim -= 0.45f * Bevel(-sdSlot, 4f);

        h = Mathf.Max(hTrim, Mathf.Max(hKey, hCorbel));
        float minSd = Mathf.Min(sdTrim, Mathf.Min(sdKey, sdCorbel));
        a = Mathf.Clamp01(0.5f - minSd);
        if (slot && hTrim >= h - 0.001f)
            m = Mat.Dark;
    }

    private static void BakeMask()
    {
        var px = new Color32[ColW * ColH];
        const float grow = 7f; // hidden under the trim: no gap at the window edge
        for (int y = 0; y < ColH; y++)
        for (int x = 0; x < ColW; x++)
        {
            float sd = SdLancet(new Vector2(x + 0.5f, y + 0.5f), ColHw - ColTrim + grow, ColR - ColTrim + grow, ColWindowBottom - grow);
            byte al = (byte)Mathf.RoundToInt(Mathf.Clamp01(0.5f - sd) * 255f);
            px[y * ColW + x] = new Color32(255, 255, 255, al);
        }
        var tex = new Texture2D(ColW, ColH, TextureFormat.RGBA32, false);
        tex.SetPixels32(px);
        tex.Apply();
        File.WriteAllBytes(MaskPath, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
    }

    /// <summary>
    /// Lancet window: box below the springing line, pointed arch above (two arcs of radius r whose
    /// centres sit on the springing line, r - hw inside the opposite side).
    /// </summary>
    private static float SdLancet(Vector2 p, float hw, float r, float bottom)
    {
        float sdSides = Mathf.Abs(p.x - ColCx) - hw;
        if (p.y < ColSpring)
            return Mathf.Max(sdSides, bottom - p.y);
        var cL = new Vector2(ColCx - hw + r, ColSpring);
        var cR = new Vector2(ColCx + hw - r, ColSpring);
        return Mathf.Max(Vector2.Distance(p, cL) - r, Vector2.Distance(p, cR) - r);
    }

    // ---------------------------------------------------------------- helpers

    /// <summary>Chipped silhouette offset (px): broad wobble + occasional bites.</summary>
    private static float Chip(float x, float y, int seed)
    {
        float wobble = (Fbm3(new Vector3(x * 0.07f, y * 0.07f, 5f), 3, seed) - 0.5f) * 5f;
        float bite = Smooth(0.66f, 0.8f, Fbm3(new Vector3(x * 0.03f, y * 0.03f, 9f), 3, seed + 9)) * 9f;
        return wobble + bite;
    }

    private static float Line(float d, float width) => 1f - Smooth(0f, width, Mathf.Abs(d));

    private static float Dome(float r, float radius) => Mathf.Sqrt(Mathf.Max(0f, 1f - (r / radius) * (r / radius)));

    private static float Bevel(float inside, float width)
    {
        float t = Mathf.Clamp01(inside / width);
        return t * t * (3f - 2f * t);
    }

    private static float SdRoundBox(Vector2 p, Vector2 halfSize, float radius)
    {
        Vector2 q = new Vector2(Mathf.Abs(p.x), Mathf.Abs(p.y)) - halfSize + Vector2.one * radius;
        return new Vector2(Mathf.Max(q.x, 0f), Mathf.Max(q.y, 0f)).magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0f) - radius;
    }

    private static float SdConvex(Vector2 p, Vector2[] poly)
    {
        float area = 0f;
        for (int i = 0; i < poly.Length; i++)
        {
            Vector2 a0 = poly[i], a1 = poly[(i + 1) % poly.Length];
            area += a0.x * a1.y - a1.x * a0.y;
        }
        float sign = area > 0f ? 1f : -1f;
        float d = float.MinValue;
        for (int i = 0; i < poly.Length; i++)
        {
            Vector2 a0 = poly[i], a1 = poly[(i + 1) % poly.Length];
            Vector2 e = (a1 - a0).normalized;
            Vector2 outward = new Vector2(e.y, -e.x) * sign;
            d = Mathf.Max(d, Vector2.Dot(p - a0, outward));
        }
        return d;
    }

    private static void ImportAsSprite(string path)
    {
        var imp = (TextureImporter)AssetImporter.GetAtPath(path);
        imp.textureType = TextureImporterType.Sprite;
        imp.spriteImportMode = SpriteImportMode.Single;
        imp.alphaIsTransparency = true;
        imp.mipmapEnabled = false;
        imp.wrapMode = TextureWrapMode.Clamp;
        imp.textureCompression = TextureImporterCompression.Uncompressed;
        imp.SaveAndReimport();
    }

    private static void EnsureMaterial()
    {
        if (AssetDatabase.LoadAssetAtPath<Material>(MaterialPath) != null)
            return;
        Shader shader = Shader.Find("Survivors/UI/RarityFluid");
        if (shader == null)
        {
            Debug.LogWarning("Shader Survivors/UI/RarityFluid missing: material not created.");
            return;
        }
        var mat = new Material(shader);
        mat.SetTexture("_NoiseTex", AssetDatabase.LoadAssetAtPath<Texture2D>(NoisePath));
        AssetDatabase.CreateAsset(mat, MaterialPath);
        AssetDatabase.SaveAssets();
    }
}
