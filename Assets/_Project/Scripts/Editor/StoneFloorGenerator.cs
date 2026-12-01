using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Bakes the tileable rugged stone floor textures (albedo + normal) used by M_StoneFloor.
/// One texture = 4 x 4 slabs in running bond, with chipped edges, cracks, per-slab tilt and tone.
/// All noise is periodic, so the texture tiles without seams. Menu: Tools/Survivors/Bake Stone Floor.
/// </summary>
public static class StoneFloorGenerator
{
    private const string Folder = "Assets/_Project/Art/Textures/Floor";
    private const string AlbedoPath = Folder + "/T_StoneFloor_Albedo.png";
    private const string NormalPath = Folder + "/T_StoneFloor_Normal.png";

    private const int Size = 1024;
    private const int Slabs = 4;            // slabs per texture side
    private const float Grout = 0.012f;      // joint half-width, slab units
    private const float Bevel = 0.045f;      // worn edge width, slab units
    private const float NormalStrength = 9f;
    private const int Seed = 1337;

    [MenuItem("Tools/Survivors/Bake Stone Floor")]
    public static void Bake()
    {
        var height = new float[Size * Size];
        var albedo = new Color32[Size * Size];

        for (int y = 0; y < Size; y++)
        for (int x = 0; x < Size; x++)
        {
            float u = (x + 0.5f) / Size;
            float v = (y + 0.5f) / Size;

            // Wobbly joints: warp the slab grid a little.
            float wu = u + (Fbm(u, v, 4, 3, Seed + 11) - 0.5f) * 0.012f;
            float wv = v + (Fbm(u, v, 4, 3, Seed + 23) - 0.5f) * 0.012f;

            int row = Mod(Mathf.FloorToInt(wv * Slabs), Slabs);
            float offset = (row & 1) * 0.5f;
            float gx = wu * Slabs + offset;
            int col = Mod(Mathf.FloorToInt(gx), Slabs);
            float lx = gx - Mathf.Floor(gx);
            float ly = wv * Slabs - Mathf.Floor(wv * Slabs);

            float slabRnd = Hash(col, row, Seed);
            float slabRnd2 = Hash(col, row, Seed + 7);
            float slabRnd3 = Hash(col, row, Seed + 13);

            float edge = Mathf.Min(Mathf.Min(lx, 1f - lx), Mathf.Min(ly, 1f - ly));
            float top = Smooth(Grout, Grout + Bevel, edge);

            // Chipped edges: noise bites into the bevel near joints.
            float chip = Fbm(u, v, 40, 3, Seed + 31);
            if (edge < 0.12f && chip > 0.56f)
                top *= Mathf.Lerp(1f, 0.3f, Smooth(0.56f, 0.66f, chip) * (1f - edge / 0.12f));

            // Pits: small dents scattered over the surface.
            float pitNoise = Fbm(u, v, 96, 2, Seed + 37);
            float pit = Smooth(0.75f, 0.83f, pitNoise);

            // Rough surface + per-slab tilt (uneven, settled slabs).
            float detail = Fbm(u, v, 16, 6, Seed + 41);
            float stain = Fbm(u, v, 5, 4, Seed + 47);
            float tilt = (slabRnd - 0.5f) * (lx - 0.5f) * 0.18f + (slabRnd2 - 0.5f) * (ly - 0.5f) * 0.18f;

            // Cracks: thin lines where a noise field crosses 0.5, only in some areas.
            float crackField = Fbm(u, v, 8, 5, Seed + 53);
            float crackLine = 1f - Smooth(0f, 0.007f, Mathf.Abs(crackField - 0.5f));
            float crackMask = Smooth(0.6f, 0.68f, Fbm(u, v, 3, 2, Seed + 67));
            float crack = crackLine * crackMask * top;

            float h = top * (0.6f + 0.4f * detail + tilt) - crack * 0.3f - pit * 0.12f * top;
            height[y * Size + x] = h;

            // Albedo: mid grey slabs, dark joints and cracks, grime in low spots.
            float tone = Mathf.Lerp(0.38f, 0.5f, slabRnd3) * Mathf.Lerp(0.72f, 1.15f, detail);
            tone *= Mathf.Lerp(0.78f, 1.06f, Smooth(0.3f, 0.7f, stain)); // worn / grimy patches
            float speck = Fbm(u, v, 128, 2, Seed + 79);
            tone *= Mathf.Lerp(0.88f, 1.1f, speck);
            tone *= Mathf.Lerp(1f, 0.7f, pit);
            float g = Mathf.Lerp(0.13f, tone, Smooth(0f, 0.55f, top));
            g = Mathf.Lerp(g, 0.1f, crack * 0.85f);
            g *= Mathf.Lerp(0.82f, 1f, Smooth(0.2f, 0.8f, h)); // cavity darkening
            byte b = (byte)Mathf.Clamp(Mathf.RoundToInt(g * 255f), 0, 255);
            albedo[y * Size + x] = new Color32(b, b, (byte)Mathf.Clamp(b + 2, 0, 255), 255);
        }

        var normal = new Color32[Size * Size];
        for (int y = 0; y < Size; y++)
        for (int x = 0; x < Size; x++)
        {
            float dx = height[y * Size + Mod(x + 1, Size)] - height[y * Size + Mod(x - 1, Size)];
            float dy = height[Mod(y + 1, Size) * Size + x] - height[Mod(y - 1, Size) * Size + x];
            var n = new Vector3(-dx * NormalStrength, -dy * NormalStrength, 1f).normalized;
            normal[y * Size + x] = new Color32((byte)((n.x * 0.5f + 0.5f) * 255f), (byte)((n.y * 0.5f + 0.5f) * 255f),
                                               (byte)((n.z * 0.5f + 0.5f) * 255f), 255);
        }

        Directory.CreateDirectory(Folder);
        Write(AlbedoPath, albedo);
        Write(NormalPath, normal);
        AssetDatabase.Refresh();
        Import(AlbedoPath, false);
        Import(NormalPath, true);
        Debug.Log("Stone floor textures baked: " + Folder);
    }

    private static void Write(string path, Color32[] pixels)
    {
        var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
        tex.SetPixels32(pixels);
        tex.Apply();
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
    }

    private static void Import(string path, bool isNormal)
    {
        var imp = (TextureImporter)AssetImporter.GetAtPath(path);
        imp.textureType = isNormal ? TextureImporterType.NormalMap : TextureImporterType.Default;
        imp.sRGBTexture = !isNormal;
        imp.wrapMode = TextureWrapMode.Repeat;
        imp.anisoLevel = 4;
        imp.mipmapEnabled = true;
        imp.SaveAndReimport();
    }

    private static int Mod(int a, int m) => ((a % m) + m) % m;

    private static float Smooth(float a, float b, float t)
    {
        t = Mathf.Clamp01((t - a) / (b - a));
        return t * t * (3f - 2f * t);
    }

    private static float Hash(int x, int y, int seed)
    {
        unchecked
        {
            uint h = (uint)(x * 374761393 + y * 668265263 + seed * 1442695041);
            h = (h ^ (h >> 13)) * 1274126177u;
            h ^= h >> 16;
            return (h & 0xFFFFFF) / 16777215f;
        }
    }

    /// <summary>Value noise with period <paramref name="period"/> cells over u, v in [0, 1).</summary>
    private static float ValueNoise(float u, float v, int period, int seed)
    {
        float x = u * period, y = v * period;
        int x0 = Mathf.FloorToInt(x), y0 = Mathf.FloorToInt(y);
        float fx = x - x0, fy = y - y0;
        fx = fx * fx * (3f - 2f * fx);
        fy = fy * fy * (3f - 2f * fy);
        int ax = Mod(x0, period), bx = Mod(x0 + 1, period);
        int ay = Mod(y0, period), by = Mod(y0 + 1, period);
        float a = Hash(ax, ay, seed), b = Hash(bx, ay, seed);
        float c = Hash(ax, by, seed), d = Hash(bx, by, seed);
        return Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fy);
    }

    /// <summary>Tileable fractal noise, 0..1.</summary>
    private static float Fbm(float u, float v, int basePeriod, int octaves, int seed)
    {
        float sum = 0f, amp = 0.5f, norm = 0f;
        int period = basePeriod;
        for (int o = 0; o < octaves; o++)
        {
            sum += amp * ValueNoise(u, v, period, seed + o * 101);
            norm += amp;
            amp *= 0.5f;
            period *= 2;
        }
        return sum / norm;
    }
}
