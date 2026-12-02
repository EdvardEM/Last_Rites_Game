using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Bakes the religious pixel-art portraits that hang on the cathedral walls into one point-filtered atlas
/// (Art/Textures/Cathedral/T_Portraits.png, 256 x 128). Six paintings, 48 x 64 px each (3 x 2 grid), drawn in
/// code from simple shapes in the style of a gilded gothic altarpiece: pointed-arch panel, punched gold leaf
/// in the spandrels, dark 1 px outline around every figure. Plus a 32 x 32 gold moulding tile for the frames.
/// Called by CathedralWallGenerator; menu Tools/Survivors/Bake Portraits rebakes the atlas only.
/// </summary>
public static class PixelPortraitGenerator
{
    public const string TexturePath = "Assets/_Project/Art/Textures/Cathedral/T_Portraits.png";
    public const int AtlasW = 256, AtlasH = 128;
    public const int PW = 48, PH = 64;
    public const int Count = 6;
    /// <summary>Gold frame moulding tile in the atlas (pixels).</summary>
    public static readonly RectInt FrameTile = new(144, 0, 32, 32);

    public static readonly string[] Names =
        { "Madonna and Child", "Archangel and Demon", "Holy Rood", "Saint with Candle", "Lamb of God", "Trumpet of Judgement" };

    /// <summary>Atlas UV rect of painting <paramref name="i"/>.</summary>
    public static Rect PortraitUv(int i) =>
        new((i % 3) * PW / (float)AtlasW, (i / 3) * PH / (float)AtlasH, PW / (float)AtlasW, PH / (float)AtlasH);

    public static Rect FrameUv =>
        new(FrameTile.x / (float)AtlasW, FrameTile.y / (float)AtlasH, FrameTile.width / (float)AtlasW, FrameTile.height / (float)AtlasH);

    // ---------- Palette ----------
    private static Color C(float r, float g, float b) => new(r, g, b, 1f);
    private static readonly Color Ink = C(0.07f, 0.04f, 0.05f);
    private static readonly Color Skin = C(0.93f, 0.74f, 0.6f), SkinShade = C(0.72f, 0.5f, 0.42f);
    private static readonly Color Gold = C(0.84f, 0.63f, 0.2f), GoldLight = C(1f, 0.86f, 0.45f), GoldDark = C(0.5f, 0.34f, 0.1f);
    private static readonly Color Crimson = C(0.62f, 0.06f, 0.08f), CrimsonLight = C(0.86f, 0.16f, 0.14f), CrimsonDark = C(0.32f, 0.02f, 0.04f);
    private static readonly Color Blue = C(0.12f, 0.27f, 0.66f), BlueLight = C(0.3f, 0.5f, 0.9f), BlueDark = C(0.05f, 0.1f, 0.32f);
    private static readonly Color White = C(0.92f, 0.9f, 0.84f), WhiteShade = C(0.62f, 0.62f, 0.68f);
    private static readonly Color Brown = C(0.36f, 0.22f, 0.14f), BrownDark = C(0.2f, 0.12f, 0.08f);
    private static readonly Color Silver = C(0.78f, 0.8f, 0.85f), SilverDark = C(0.45f, 0.47f, 0.53f);
    private static readonly Color Black = C(0.05f, 0.03f, 0.04f);
    private static readonly Color Flame = C(1f, 0.55f, 0.12f), FlameYellow = C(1f, 0.88f, 0.35f);
    private static readonly Color Azure = C(0.45f, 0.8f, 1f);

    [MenuItem("Tools/Survivors/Bake Portraits")]
    public static void Bake()
    {
        var atlas = new Color[AtlasW * AtlasH];
        for (int i = 0; i < atlas.Length; i++)
            atlas[i] = Black;

        for (int i = 0; i < Count; i++)
        {
            var c = new Canvas();
            Draw(i, c);
            c.Frame();
            int ox = (i % 3) * PW, oy = (i / 3) * PH;
            for (int y = 0; y < PH; y++)
            for (int x = 0; x < PW; x++)
                atlas[(oy + PH - 1 - y) * AtlasW + ox + x] = c.Px[y * PW + x];
        }
        FrameMoulding(atlas);

        CharacterGenUtil.EnsureFolder("Assets/_Project/Art/Textures/Cathedral");
        var tex = new Texture2D(AtlasW, AtlasH, TextureFormat.RGBA32, false);
        tex.SetPixels(atlas);
        tex.Apply();
        File.WriteAllBytes(TexturePath, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(TexturePath);
        PixelImport(TexturePath);
        Debug.Log("Portrait atlas baked: " + TexturePath);
    }

    /// <summary>Point filter, no mips, uncompressed, clamp: crisp pixels, no bleeding between atlas cells.</summary>
    public static void PixelImport(string path)
    {
        var imp = (TextureImporter)AssetImporter.GetAtPath(path);
        imp.textureType = TextureImporterType.Default;
        imp.sRGBTexture = true;
        imp.filterMode = FilterMode.Point;
        imp.mipmapEnabled = false;
        imp.wrapMode = TextureWrapMode.Clamp;
        imp.npotScale = TextureImporterNPOTScale.None;
        imp.textureCompression = TextureImporterCompression.Uncompressed;
        imp.SaveAndReimport();
    }

    private static void Draw(int i, Canvas c)
    {
        switch (i)
        {
            case 0: Madonna(c); break;
            case 1: Archangel(c); break;
            case 2: HolyRood(c); break;
            case 3: SaintWithCandle(c); break;
            case 4: LambOfGod(c); break;
            default: TrumpetAngel(c); break;
        }
        c.Outline(Ink);
    }

    // ---------- Paintings (x right, y down, 48 x 64) ----------

    private static void Madonna(Canvas c)
    {
        c.Gradient(C(0.03f, 0.06f, 0.2f), C(0.1f, 0.17f, 0.42f));
        c.Stars(GoldLight, 0.025f, 11);
        c.Disc(24, 16, 8.5f, Gold);
        c.Disc(24, 16, 7f, GoldLight);
        c.Ring(24, 16, 5.6f, 6.2f, Gold);
        // Mantle (veil + body), red dress, folds.
        c.Poly(Blue, 19, 10, 29, 10, 31, 21, 36, 30, 41, 58, 7, 58, 12, 30, 17, 21);
        c.Poly(Crimson, 21, 25, 27, 25, 30, 58, 18, 58);
        c.Line(21, 25, 27, 25, Gold);
        c.Line(18, 57, 30, 57, Gold);
        c.Line(14, 33, 10, 57, BlueDark);
        c.Line(19, 37, 17, 57, BlueDark);
        c.Line(33, 35, 38, 57, BlueDark);
        c.Line(12, 31, 8, 50, BlueLight);
        c.Line(35, 31, 39, 48, BlueLight);
        // Face.
        c.Ellipse(24, 17, 3.3f, 4.2f, Skin);
        c.Dot(23, 16, BrownDark); c.Dot(25, 16, BrownDark);
        c.Dot(24, 18, SkinShade); c.Dot(24, 19, CrimsonDark);
        // Child on her arm, small halo.
        c.Disc(31, 29, 3.6f, GoldLight);
        c.Ring(31, 29, 3f, 3.6f, Gold);
        c.Ellipse(30, 36, 4.2f, 3.6f, White);
        c.Line(27, 37, 33, 35, WhiteShade);
        c.Disc(31, 30, 2.4f, Skin);
        c.Dot(30, 30, BrownDark); c.Dot(32, 30, BrownDark);
        // Hands.
        c.Ellipse(26, 40, 2.2f, 1.5f, Skin);
        c.Ellipse(34, 38, 1.6f, 1.4f, Skin);
        c.Rect(4, 58, 44, 59, CrimsonDark, false);
    }

    private static void Archangel(Canvas c)
    {
        c.Gradient(C(0.2f, 0.02f, 0.04f), C(0.55f, 0.08f, 0.06f));
        c.Rays(24, 14, 12, C(0.6f, 0.12f, 0.08f), 0.35f);
        // Wings.
        float[] wing = { 20, 23, 10, 6, 5, 11, 4, 24, 8, 35, 18, 31 };
        c.Poly(White, wing);
        c.Poly(White, Mirror(wing));
        for (int k = 0; k < 3; k++)
        {
            c.Line(18 - k * 3, 28 - k, 7 + k, 12 + k * 6, WhiteShade);
            c.Line(30 + k * 3, 28 - k, 41 - k, 12 + k * 6, WhiteShade);
        }
        c.Disc(24, 12, 5.8f, Gold);
        c.Disc(24, 12, 4.6f, GoldLight);
        c.Ellipse(24, 13, 3.8f, 3.6f, Gold);
        c.Ellipse(24, 14.5f, 2.8f, 3.3f, Skin);
        c.Dot(23, 14, BrownDark); c.Dot(25, 14, BrownDark);
        // Armour + skirt.
        c.Poly(Silver, 19, 19, 29, 19, 30, 36, 18, 36);
        c.Line(24, 20, 24, 35, SilverDark);
        c.Line(19, 27, 29, 27, SilverDark);
        c.Poly(Blue, 17, 35, 31, 35, 35, 50, 13, 50);
        c.Line(20, 36, 18, 49, BlueDark);
        c.Line(28, 36, 30, 49, BlueDark);
        c.Line(17, 35, 31, 35, Gold);
        c.Rect(19, 50, 21, 54, SilverDark);
        c.Rect(27, 50, 29, 54, SilverDark);
        // Shield with a red cross.
        c.Ellipse(15, 31, 4.2f, 5.2f, Gold);
        c.Line(15, 27, 15, 35, Crimson);
        c.Line(12, 30, 18, 30, Crimson);
        // Raised sword arm.
        c.Line(29, 22, 34, 16, Silver, 2);
        c.Line(34, 15, 42, 3, White, 2);
        c.Line(35, 15, 43, 3, SilverDark);
        c.Line(31, 13, 36, 18, Gold, 2);
        c.Disc(33, 16, 1.5f, Skin);
        // Demon under the feet.
        c.Ellipse(25, 56, 13, 3.5f, Black);
        c.Disc(10, 53, 3.2f, Black);
        c.Poly(White, 7, 51, 8, 46, 9, 50);
        c.Poly(White, 11, 50, 13, 46, 13, 51);
        c.Line(37, 56, 43, 50, Black, 2);
        c.Dot(9, 53, CrimsonLight, false); c.Dot(11, 53, CrimsonLight, false);
        c.Line(30, 54, 34, 54, CrimsonDark, 1, false);
    }

    private static void HolyRood(Canvas c)
    {
        c.Gradient(C(0.35f, 0.03f, 0.04f), C(0.7f, 0.14f, 0.08f));
        c.Rays(24, 21, 16, C(0.85f, 0.3f, 0.12f), 0.5f);
        c.Glow(24, 20, 11, GoldLight, 0.55f);
        // Golgotha.
        c.Poly(C(0.12f, 0.07f, 0.07f), 4, 60, 4, 52, 14, 46, 24, 43, 34, 46, 44, 52, 44, 60);
        c.Line(14, 46, 24, 43, C(0.3f, 0.16f, 0.12f), 1, false);
        c.Line(24, 43, 34, 46, C(0.3f, 0.16f, 0.12f), 1, false);
        // Cross.
        c.Ring(24, 19, 6f, 7.5f, Gold);
        c.Rect(22, 7, 25, 47, Brown);
        c.Rect(13, 17, 34, 20, Brown);
        c.Line(23, 9, 23, 45, BrownDark, 1, false);
        c.Line(15, 18, 32, 18, BrownDark, 1, false);
        c.Rect(21, 10, 26, 12, White);
        c.Line(22, 11, 25, 11, Crimson, 1, false);
        // Skull at the foot.
        c.Disc(24, 48, 2.2f, White);
        c.Dot(23, 48, Black, false); c.Dot(25, 48, Black, false);
    }

    private static void SaintWithCandle(Canvas c)
    {
        c.Gradient(C(0.08f, 0.04f, 0.13f), C(0.24f, 0.1f, 0.32f));
        c.Glow(37.5f, 28, 8, Flame, 0.45f);
        c.Disc(24, 15, 7.5f, Gold);
        c.Disc(24, 15, 6.2f, GoldLight);
        // Habit + cowl.
        c.Poly(Brown, 17, 23, 31, 23, 36, 58, 12, 58);
        c.Line(20, 26, 16, 57, BrownDark);
        c.Line(28, 26, 32, 57, BrownDark);
        c.Line(16, 41, 32, 41, GoldDark);
        c.Line(27, 41, 28, 51, GoldDark);
        c.Ellipse(24, 17, 5.6f, 6.2f, Brown);
        c.Ellipse(24, 17, 3.1f, 3.7f, Skin);
        c.Ellipse(24, 21, 2.6f, 2.2f, White);
        c.Dot(23, 16, BrownDark); c.Dot(25, 16, BrownDark);
        // Sleeves + red book with a gold cross.
        c.Ellipse(24, 32, 7.5f, 3f, Brown);
        c.Rect(20, 28, 28, 34, Crimson);
        c.Line(24, 29, 24, 33, Gold, 1, false);
        c.Line(22, 30, 26, 30, Gold, 1, false);
        c.Disc(19, 32, 1.5f, Skin);
        c.Disc(29, 32, 1.5f, Skin);
        // Candle on a stand.
        c.Rect(35, 47, 40, 48, Gold);
        c.Rect(37, 40, 38, 47, Gold);
        c.Rect(36, 30, 39, 40, White);
        c.Line(39, 31, 39, 40, WhiteShade, 1, false);
        c.Ellipse(37.5f, 27, 1.5f, 2.6f, FlameYellow);
        c.Dot(37, 28, C(1f, 1f, 0.85f), false); c.Dot(38, 28, C(1f, 1f, 0.85f), false);
        // Memento mori.
        c.Disc(10, 55, 2.6f, White);
        c.Dot(9, 55, Black, false); c.Dot(11, 55, Black, false);
        c.Rect(4, 58, 44, 59, C(0.12f, 0.07f, 0.12f), false);
    }

    private static void LambOfGod(Canvas c)
    {
        c.Gradient(C(0.04f, 0.08f, 0.25f), C(0.12f, 0.22f, 0.5f));
        c.Stars(GoldLight, 0.03f, 23);
        c.Poly(CrimsonDark, 4, 60, 4, 50, 44, 50, 44, 60);
        for (int x = 5; x < 44; x += 3)
            c.Dot(x, 49 + (x % 2), Crimson, false);
        // Banner over the back.
        c.Line(15, 47, 12, 8, Gold);
        c.Line(10, 10, 14, 10, Gold);
        c.Poly(White, 13, 12, 26, 13, 23, 17, 26, 21, 13, 20);
        c.Line(18, 13, 18, 20, Crimson, 1, false);
        c.Line(14, 16, 23, 16, Crimson, 1, false);
        // Legs, body with wool, cruciform halo, head.
        foreach (int lx in new[] { 15, 19, 27, 31 })
        {
            c.Rect(lx, 44, lx + 1, 51, WhiteShade);
            c.Rect(lx, 51, lx + 1, 51, Black);
        }
        c.Ellipse(23, 40, 11, 6.5f, White);
        c.Speckle(23, 40, 10, 5.5f, WhiteShade, 0.22f, 31);
        c.Disc(34, 30, 6.2f, Gold);
        c.Line(34, 24, 34, 36, Crimson, 1, false);
        c.Line(28, 30, 40, 30, Crimson, 1, false);
        c.Ellipse(34, 33, 4f, 3.6f, White);
        c.Ellipse(31, 31, 2f, 1f, WhiteShade);
        c.Dot(35, 32, Black, false);
        c.Dot(37, 34, SkinShade, false);
    }

    private static void TrumpetAngel(Canvas c)
    {
        c.Gradient(C(0.04f, 0.05f, 0.2f), C(0.25f, 0.05f, 0.1f));
        c.Stars(GoldLight, 0.02f, 41);
        // Hellfire along the bottom, lost souls rising.
        for (int x = 0; x < Canvas.W; x++)
        {
            float h = 8f + 7f * ProceduralNoise.Fbm(x / 48f, 0.3f, 6, 3, 57);
            for (int y = Canvas.H - 1; y > Canvas.H - 1 - h; y--)
            {
                float t = (Canvas.H - 1 - y) / h;
                Color col = t < 0.35f ? FlameYellow : t < 0.7f ? Flame : CrimsonLight;
                c.Set(x, y, col, false);
            }
        }
        c.Ellipse(12, 49, 1.6f, 2.6f, Azure);
        c.Ellipse(36, 47, 1.6f, 2.6f, Azure);
        c.Ellipse(25, 53, 1.4f, 2.2f, Azure);
        // Wings.
        float[] wing = { 21, 21, 8, 5, 4, 13, 6, 26, 18, 30 };
        c.Poly(White, wing);
        c.Poly(White, Mirror(wing));
        c.Line(17, 27, 7, 13, WhiteShade);
        c.Line(31, 27, 41, 13, WhiteShade);
        // Robe.
        c.Poly(Crimson, 18, 20, 30, 20, 34, 44, 14, 44);
        c.Line(21, 22, 18, 43, CrimsonDark);
        c.Line(27, 22, 30, 43, CrimsonDark);
        c.Line(17, 30, 31, 30, Gold);
        c.Disc(24, 11, 5.2f, Gold);
        c.Disc(24, 11, 4f, GoldLight);
        c.Ellipse(24, 12.5f, 2.8f, 3.3f, Skin);
        c.Dot(23, 12, BrownDark); c.Dot(25, 12, BrownDark);
        // Trumpet blown to the left.
        c.Line(20, 21, 18, 17, Crimson, 2);
        c.Line(22, 15, 13, 19, Gold, 2);
        c.Poly(GoldLight, 14, 16, 9, 14, 9, 23, 14, 21);
        c.Line(9, 15, 9, 22, Gold);
        c.Disc(19, 16, 1.4f, Skin);
        c.Disc(15, 18, 1.4f, Skin);
    }

    private static float[] Mirror(float[] pts)
    {
        var m = new float[pts.Length];
        for (int i = 0; i < pts.Length; i += 2)
        {
            m[i] = 48f - pts[i];
            m[i + 1] = pts[i + 1];
        }
        return m;
    }

    private static void FrameMoulding(Color[] atlas)
    {
        RectInt r = FrameTile;
        for (int y = 0; y < r.height; y++)
        for (int x = 0; x < r.width; x++)
        {
            // Profile across the frame (y), small repeating ornament along it (x).
            Color col = y < 3 || y > 28 ? GoldDark
                      : y < 9 ? Gold
                      : y < 13 ? GoldLight
                      : y < 19 ? ((x + y) % 4 == 0 ? GoldDark : Gold)
                      : y < 24 ? GoldLight
                      : Gold;
            if ((y == 3 || y == 28 || y == 13 || y == 18) && x % 2 == 0)
                col = Ink;
            if (y >= 14 && y <= 17 && x % 8 == 3)
                col = CrimsonDark; // garnets
            atlas[(r.y + y) * AtlasW + r.x + x] = col;
        }
    }

    // ---------- Pixel canvas ----------

    private sealed class Canvas
    {
        public const int W = PW, H = PH;
        public readonly Color[] Px = new Color[W * H];
        private readonly bool[] fig = new bool[W * H];

        // Gothic pointed-arch panel: sides x 4..43, springs at y 28, arcs of radius 26.
        private const float Left = 4f, Right = 44f, Spring = 28f, ArchR = 26f, Bottom = 60f;

        public static bool InArch(int x, int y)
        {
            float px = x + 0.5f, py = y + 0.5f;
            if (px < Left || px > Right || py > Bottom)
                return false;
            if (py >= Spring)
                return true;
            float dl = new Vector2(px - (Left + ArchR), py - Spring).magnitude;
            float dr = new Vector2(px - (Right - ArchR), py - Spring).magnitude;
            return dl <= ArchR && dr <= ArchR;
        }

        public void Set(int x, int y, Color col, bool figure = true)
        {
            if (x < 0 || y < 0 || x >= W || y >= H)
                return;
            Px[y * W + x] = col;
            if (figure)
                fig[y * W + x] = true;
        }

        public void Dot(int x, int y, Color col, bool figure = true) => Set(x, y, col, figure);

        /// <summary>Two-colour vertical gradient, quantised in 5 bands with ordered dither (pixel-art shading).</summary>
        public void Gradient(Color top, Color bottom)
        {
            int[] bayer = { 0, 2, 3, 1 };
            for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                float t = y / (float)(H - 1) * 4f;
                int band = Mathf.FloorToInt(t);
                float frac = t - band;
                if (frac > (bayer[(x & 1) + (y & 1) * 2] + 0.5f) / 4f)
                    band++;
                Px[y * W + x] = Color.Lerp(top, bottom, Mathf.Min(band, 4) / 4f);
            }
        }

        public void Stars(Color col, float density, int seed)
        {
            for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
                if (ProceduralNoise.Hash(x, y, seed) < density)
                    Px[y * W + x] = col;
        }

        /// <summary>Alternating light wedges from a point (background, no outline).</summary>
        public void Rays(float cx, float cy, int count, Color col, float strength)
        {
            for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                float a = Mathf.Atan2(y + 0.5f - cy, x + 0.5f - cx) / (2f * Mathf.PI) + 0.5f;
                if ((Mathf.FloorToInt(a * count * 2f) & 1) == 0)
                    Px[y * W + x] = Color.Lerp(Px[y * W + x], col, strength);
            }
        }

        /// <summary>Soft dithered glow (background, no outline).</summary>
        public void Glow(float cx, float cy, float r, Color col, float strength)
        {
            int[] bayer = { 0, 2, 3, 1 };
            for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                float d = new Vector2(x + 0.5f - cx, y + 0.5f - cy).magnitude / r;
                if (d >= 1f)
                    continue;
                float k = (1f - d) * strength;
                k = Mathf.Round(k * 4f + (bayer[(x & 1) + (y & 1) * 2] - 1.5f) / 4f) / 4f;
                Px[y * W + x] = Color.Lerp(Px[y * W + x], col, Mathf.Clamp01(k));
            }
        }

        public void Ellipse(float cx, float cy, float rx, float ry, Color col, bool figure = true)
        {
            for (int y = Mathf.FloorToInt(cy - ry - 1); y <= cy + ry + 1; y++)
            for (int x = Mathf.FloorToInt(cx - rx - 1); x <= cx + rx + 1; x++)
            {
                float dx = (x + 0.5f - cx) / rx, dy = (y + 0.5f - cy) / ry;
                if (dx * dx + dy * dy <= 1f)
                    Set(x, y, col, figure);
            }
        }

        public void Disc(float cx, float cy, float r, Color col, bool figure = true) => Ellipse(cx, cy, r, r, col, figure);

        public void Ring(float cx, float cy, float r0, float r1, Color col, bool figure = true)
        {
            for (int y = Mathf.FloorToInt(cy - r1 - 1); y <= cy + r1 + 1; y++)
            for (int x = Mathf.FloorToInt(cx - r1 - 1); x <= cx + r1 + 1; x++)
            {
                float d = new Vector2(x + 0.5f - cx, y + 0.5f - cy).magnitude;
                if (d >= r0 && d <= r1)
                    Set(x, y, col, figure);
            }
        }

        /// <summary>Random speckles inside an ellipse (wool, texture). Keeps the figure mask as is.</summary>
        public void Speckle(float cx, float cy, float rx, float ry, Color col, float density, int seed)
        {
            for (int y = Mathf.FloorToInt(cy - ry); y <= cy + ry; y++)
            for (int x = Mathf.FloorToInt(cx - rx); x <= cx + rx; x++)
            {
                float dx = (x + 0.5f - cx) / rx, dy = (y + 0.5f - cy) / ry;
                if (dx * dx + dy * dy <= 1f && ProceduralNoise.Hash(x, y, seed) < density)
                    Set(x, y, col, false);
            }
        }

        public void Rect(int x0, int y0, int x1, int y1, Color col, bool figure = true)
        {
            for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
                Set(x, y, col, figure);
        }

        /// <summary>Filled polygon from x, y pairs (even-odd rule on pixel centres).</summary>
        public void Poly(Color col, params float[] pts)
        {
            int n = pts.Length / 2;
            for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                float px = x + 0.5f, py = y + 0.5f;
                bool inside = false;
                for (int i = 0, j = n - 1; i < n; j = i++)
                {
                    float xi = pts[i * 2], yi = pts[i * 2 + 1], xj = pts[j * 2], yj = pts[j * 2 + 1];
                    if ((yi > py) != (yj > py) && px < (xj - xi) * (py - yi) / (yj - yi) + xi)
                        inside = !inside;
                }
                if (inside)
                    Set(x, y, col);
            }
        }

        public void Line(float x0, float y0, float x1, float y1, Color col, int thick = 1, bool figure = true)
        {
            int steps = Mathf.CeilToInt(Mathf.Max(Mathf.Abs(x1 - x0), Mathf.Abs(y1 - y0))) * 2 + 1;
            for (int s = 0; s <= steps; s++)
            {
                float t = s / (float)steps;
                int x = Mathf.RoundToInt(Mathf.Lerp(x0, x1, t)), y = Mathf.RoundToInt(Mathf.Lerp(y0, y1, t));
                for (int oy = 0; oy < thick; oy++)
                for (int ox = 0; ox < thick; ox++)
                    Set(x + ox, y + oy, col, figure);
            }
        }

        /// <summary>1 px dark line around every figure (drawn just outside the shapes).</summary>
        public void Outline(Color col)
        {
            var add = new bool[W * H];
            for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                if (fig[y * W + x])
                    continue;
                if ((x > 0 && fig[y * W + x - 1]) || (x < W - 1 && fig[y * W + x + 1]) ||
                    (y > 0 && fig[(y - 1) * W + x]) || (y < H - 1 && fig[(y + 1) * W + x]))
                    add[y * W + x] = true;
            }
            for (int i = 0; i < add.Length; i++)
                if (add[i])
                    Px[i] = col;
        }

        /// <summary>Gilded altarpiece: punched gold leaf outside the pointed arch, dark edge, light inner rim.</summary>
        public void Frame()
        {
            var inside = new bool[W * H];
            for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
                inside[y * W + x] = InArch(x, y);

            for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                int i = y * W + x;
                if (inside[i])
                {
                    bool edge = (x > 0 && !inside[i - 1]) || (x < W - 1 && !inside[i + 1]) ||
                                (y > 0 && !inside[i - W]) || (y < H - 1 && !inside[i + W]);
                    if (edge)
                        Px[i] = Ink;
                    continue;
                }
                bool rim = (x > 0 && inside[i - 1]) || (x < W - 1 && inside[i + 1]) ||
                           (y > 0 && inside[i - W]) || (y < H - 1 && inside[i + W]);
                Color col = rim ? GoldLight : Gold;
                if (!rim && (x + y) % 4 == 0 && (x & 1) == 0)
                    col = GoldDark; // punched dots
                else if (!rim && ProceduralNoise.Hash(x, y, 77) < 0.12f)
                    col = GoldLight;
                if (x == 0 || y == 0 || x == W - 1 || y == H - 1)
                    col = GoldDark;
                Px[i] = col;
            }
        }
    }
}
