using System.IO;
using UnityEditor;
using UnityEngine;
using static ProceduralNoise;

/// <summary>
/// Bakes the gothic health bar frame (Assets/_Project/UI/Textures/T_UI_HealthFrame.png): hammered,
/// rusted iron band with brass rivets and finial spikes, a pointed end cap and a spiked medallion
/// with a crimson gem. Shapes are signed distance fields; a height field from them is lit from the
/// top-left (bevels, grooves, domes). The bar window is transparent: the blood shader shows through.
/// Menu: Tools/Survivors/Bake Gothic UI.
/// Layout in texture pixels (1024 x 192, y up). The UI rect is half size (512 x 96).
/// Window = x 170..980, y 58..134  ->  UI x 85..490, y 29..67.
/// </summary>
public static class GothicUiGenerator
{
    private const string Folder = "Assets/_Project/UI/Textures";
    public const string FramePath = Folder + "/T_UI_HealthFrame.png";
    private const int W = 1024, H = 192;

    private enum Mat { Iron, Brass, Gem }

    [MenuItem("Tools/Survivors/Bake Gothic UI")]
    public static void Bake()
    {
        var height = new float[W * H];
        var cover = new float[W * H];
        var mat = new Mat[W * H];

        for (int y = 0; y < H; y++)
        for (int x = 0; x < W; x++)
        {
            Sample(x + 0.5f, y + 0.5f, out float h, out float a, out Mat m);
            int i = y * W + x;
            height[i] = h;
            cover[i] = a;
            mat[i] = m;
        }

        var px = new Color32[W * H];
        Vector3 light = new Vector3(-0.5f, 0.65f, 0.6f).normalized;
        Vector3 half = (light + Vector3.forward).normalized;
        const float heightScale = 7f;
        for (int y = 0; y < H; y++)
        for (int x = 0; x < W; x++)
        {
            int i = y * W + x;
            if (cover[i] <= 0f)
            {
                px[i] = new Color32(0, 0, 0, 0);
                continue;
            }
            float dx = height[y * W + Mathf.Min(x + 1, W - 1)] - height[y * W + Mathf.Max(x - 1, 0)];
            float dy = height[Mathf.Min(y + 1, H - 1) * W + x] - height[Mathf.Max(y - 1, 0) * W + x];
            Vector3 n = new Vector3(-dx * heightScale, -dy * heightScale, 1f).normalized;
            float diff = Mathf.Max(0f, Vector3.Dot(n, light));
            float specDot = Mathf.Max(0f, Vector3.Dot(n, half));

            var p = new Vector3(x * 0.045f, y * 0.045f, 0f);
            float hammer = Fbm3(p * 2.2f, 3, 11);
            float grain = Noise3(p * 9f, 17);
            Color albedo;
            float specStrength, specPower;
            switch (mat[i])
            {
                case Mat.Brass:
                    albedo = new Color(0.5f, 0.36f, 0.15f) * Mathf.Lerp(0.75f, 1.1f, hammer);
                    specStrength = 0.7f; specPower = 18f;
                    break;
                case Mat.Gem:
                    albedo = new Color(0.5f, 0.02f, 0.04f);
                    specStrength = 1.1f; specPower = 40f;
                    break;
                default:
                    albedo = new Color(0.2f, 0.19f, 0.2f) * Mathf.Lerp(0.7f, 1.15f, hammer) * Mathf.Lerp(0.9f, 1.05f, grain);
                    float rust = Smooth(0.6f, 0.74f, Fbm3(p * 0.9f + new Vector3(3f, 7f, 0f), 4, 23));
                    albedo = Color.Lerp(albedo, new Color(0.3f, 0.12f, 0.06f), rust * 0.75f);
                    specStrength = 0.35f; specPower = 12f;
                    break;
            }

            float cavity = Mathf.Lerp(0.45f, 1f, Mathf.Clamp01(height[i] * 1.4f));
            Color c = albedo * (0.3f + 0.9f * diff) * cavity + Color.white * (Mathf.Pow(specDot, specPower) * specStrength);
            if (mat[i] == Mat.Gem)
            {
                float r = Vector2.Distance(new Vector2(x, y), new Vector2(96f, 96f)) / 17f;
                c += new Color(0.7f, 0.03f, 0.03f) * (1f - Mathf.Clamp01(r)) * 0.6f; // inner glow
            }
            c.a = cover[i];
            px[i] = c;
        }

        Directory.CreateDirectory(Folder);
        var tex = new Texture2D(W, H, TextureFormat.RGBA32, false);
        tex.SetPixels32(px);
        tex.Apply();
        File.WriteAllBytes(FramePath, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.Refresh();

        var imp = (TextureImporter)AssetImporter.GetAtPath(FramePath);
        imp.textureType = TextureImporterType.Sprite;
        imp.spriteImportMode = SpriteImportMode.Single;
        imp.alphaIsTransparency = true;
        imp.mipmapEnabled = false;
        imp.wrapMode = TextureWrapMode.Clamp;
        imp.SaveAndReimport();
        Debug.Log("Gothic UI baked: " + FramePath);
    }

    /// <summary>Height (0..~1.6), coverage (0..1) and material at one texture pixel.</summary>
    private static void Sample(float x, float y, out float h, out float a, out Mat m)
    {
        var p = new Vector2(x, y);
        m = Mat.Iron;
        // Chipped, uneven silhouette: noise added to every outer distance.
        float chip = (Fbm3(new Vector3(x * 0.09f, y * 0.09f, 5f), 3, 61) - 0.5f) * 4f;

        // Band with the bar window cut out, engraved line inset from the outer edge.
        float sdOuter = SdRoundBox(p - new Vector2(575f, 96f), new Vector2(425f, 56f), 18f) + chip;
        float sdWindow = SdRoundBox(p - new Vector2(575f, 96f), new Vector2(405f, 38f), 12f);
        float sdBand = Mathf.Max(sdOuter, -sdWindow);
        float hBand = Bevel(-sdBand, 7f);
        float engrave = 1f - Smooth(0f, 1.5f, Mathf.Abs(sdOuter + 8f));
        hBand -= 0.35f * engrave * (sdWindow > 6f ? 1f : 0f);

        // End boss: small spiked star + round boss with a brass rim, echoing the medallion.
        Vector2 ec = p - new Vector2(984f, 96f);
        float sdEndStar = (Mathf.Abs(ec.x) + Mathf.Abs(ec.y) - 38f) * 0.7071f + chip;
        float er = ec.magnitude;
        float sdEndBoss = er - 29f + chip * 0.5f;
        float sdCap = Mathf.Min(sdEndStar, sdEndBoss);
        float hCap = Mathf.Max(0.75f * Bevel(-sdEndStar, 4f), 1.15f * Bevel(-sdEndBoss, 6f));
        float endCross = 1f - Smooth(0f, 2f, Mathf.Min(Mathf.Abs(ec.x), Mathf.Abs(ec.y)));
        if (sdEndBoss < -6f)
            hCap -= 0.3f * endCross; // engraved cross
        bool endBrass = sdEndBoss < 0f && er > 22f;

        // Finial spikes along the top edge.
        float sdFin = float.MaxValue;
        int fi = 0;
        for (float fx = 225f; fx < 940f; fx += 92f, fi++)
        {
            float tip = fi % 2 == 0 ? 176f : 166f;
            sdFin = Mathf.Min(sdFin, SdConvex(p, new[] { new Vector2(fx - 10f, 146f), new Vector2(fx + 10f, 146f), new Vector2(fx, tip) }));
        }
        float hFin = 0.9f * Bevel(-sdFin, 4f);

        // Medallion: spiked star behind a round boss.
        Vector2 c = p - new Vector2(96f, 96f);
        float sdStarA = (Mathf.Abs(c.x) + Mathf.Abs(c.y) - 94f) * 0.7071f;
        float u = (c.x + c.y) * 0.7071f, v = (c.x - c.y) * 0.7071f;
        float sdStarB = (Mathf.Abs(u) + Mathf.Abs(v) - 88f) * 0.7071f;
        float sdStar = Mathf.Min(sdStarA, sdStarB) + chip;
        float hStar = 0.75f * Bevel(-sdStar, 5f);

        float r = c.magnitude;
        float sdMed = r - 76f + chip * 0.5f;
        float hMed = 1.2f * Bevel(-sdMed, 8f);
        float ring = 1f - Smooth(0f, 3f, Mathf.Abs(r - 60f));
        hMed -= 0.5f * ring * (sdMed < 0f ? 1f : 0f);
        float sdQuat = float.MaxValue;
        for (int k = 0; k < 4; k++)
        {
            float ang = k * Mathf.PI * 0.5f;
            sdQuat = Mathf.Min(sdQuat, (c - new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * 21f).magnitude - 19f);
        }
        if (sdMed < 0f && r > 19f)
            hMed += 0.35f * Bevel(-sdQuat, 4f);
        bool brassRing = sdMed < 0f && r > 66f; // brass rim on the boss
        bool gem = r < 17f;
        if (gem)
            hMed = 1.55f + 0.5f * Mathf.Sqrt(Mathf.Max(0f, 1f - (r / 17f) * (r / 17f)));

        // Rivets on the band strips.
        float hRivet = 0f;
        bool rivet = false;
        for (float rx = 190f; rx < 970f; rx += 79f)
        {
            foreach (float ry in new[] { 49f, 143f })
            {
                float d = Vector2.Distance(p, new Vector2(rx, ry));
                if (d < 5.5f)
                {
                    hRivet = 1f + 0.45f * Mathf.Sqrt(Mathf.Max(0f, 1f - (d / 5.5f) * (d / 5.5f)));
                    rivet = true;
                }
            }
        }

        h = Mathf.Max(Mathf.Max(hBand, hCap), Mathf.Max(hFin, Mathf.Max(hStar, hMed)));
        if (rivet && sdBand < 0f)
            h = Mathf.Max(h, hRivet);

        float minSd = Mathf.Min(Mathf.Min(sdBand, sdCap), Mathf.Min(sdFin, Mathf.Min(sdStar, sdMed)));
        a = Mathf.Clamp01(0.5f - minSd);

        if (gem)
            m = Mat.Gem;
        else if ((rivet && sdBand < 0f) || (brassRing && hMed >= h - 0.001f) || (endBrass && hCap >= h - 0.001f))
            m = Mat.Brass;
    }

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

    /// <summary>Approximate signed distance to a convex polygon (counter-clockwise or clockwise).</summary>
    private static float SdConvex(Vector2 p, Vector2[] poly)
    {
        // Winding sign from the polygon area.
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
}
