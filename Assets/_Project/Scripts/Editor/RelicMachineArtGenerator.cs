using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using static PixelIconCanvas;

/// <summary>
/// Pixel art for the relic chest slot machine (user 2026-12-06: "a gambling machine straight out of hell: red, bloody,
/// glowy, spiky, the bottom almost covered in magma"), painted in code on PixelIconCanvas, shown 3x (point filter):
/// - T_RelicMachine (320 x 216): crimson-iron cabinet with a demon-maw reel window (bone teeth, two big centre fangs
///   = the pointer), horned demon skull crest with glowing eyes crying blood, glowing rune band, glowing vein cracks,
///   blood drips, side thorns, top spikes, a soul slot, a lever socket on the right, plinth sinking in magma with
///   half-sunk skulls. The reel window is a transparent hole: the reel draws behind the body.
/// - T_RelicMachine_Fx (same size, point): R = emissive pixels, G = magma pixels (read by Survivors/UI/HellMachine).
/// - T_RelicMachine_Glow (half size, bilinear): blurred R / G = soft halos that spill past the sprite.
/// - T_RelicLever (36 x 124): spiked iron lever with a glowing blood-orb knob in a crown of thorns; pivot = socket.
/// Deterministic (fixed seeds). Layout constants are read by RelicMachineBuilder. Menu: Tools/Survivors/Bake Relic Machine Art.
/// </summary>
public static class RelicMachineArtGenerator
{
    public const string Folder = "Assets/_Project/Art/UI/RelicMachine";
    public const string BodyPath = Folder + "/T_RelicMachine.png";
    public const string FxPath = Folder + "/T_RelicMachine_Fx.png";
    public const string GlowPath = Folder + "/T_RelicMachine_Glow.png";
    public const string LeverPath = Folder + "/T_RelicLever.png";

    /// <summary>Body canvas (art px) and on-screen scale.</summary>
    public const int W = 320, H = 216, Scale = 3;
    /// <summary>Reel window hole, art px, y down.</summary>
    public const float WinX0 = 54, WinX1 = 266, WinY0 = 84, WinY1 = 140;
    /// <summary>Lever socket centre on the body, art px, y down.</summary>
    public const float SocketX = 304, SocketY = 112;
    /// <summary>Lever canvas; pivot (socket) at (LeverW / 2, LeverPivotY), y down.</summary>
    public const int LeverW = 36, LeverH = 124;
    public const float LeverPivotY = 116;

    private static readonly Ramp HellIron = new("050203", "0e0507", "180709", "240a0d", "330e11", "451316", "5c1a1a", "782420");
    private static readonly Ramp BlackIron = new("040304", "0a080a", "141014", "1e181d", "2a2228", "3a2f36", "4e414a");
    private static readonly Ramp Horn = new("060304", "0f0607", "1a0b0c", "281112", "381817", "4a201c", "5e2b22", "7a3a2c");
    private static readonly Ramp Dark = new("030102", "080304", "0e0507", "150709");

    private static PixelIconCanvas c;
    private static bool[] emit, magma;

    private static Vector2 V(float x, float y) => new(x, y);
    private static Vector2 Mirror(Vector2 p) => new(W - p.x, p.y);

    [MenuItem("Tools/Survivors/Bake Relic Machine Art")]
    public static void Bake()
    {
        ItemIconGenerator.EnsureFolders(Folder);

        c = new PixelIconCanvas(W, H, 666);
        emit = new bool[W * H];
        magma = new bool[W * H];
        PaintBody();
        SaveSprite(BodyPath, W, H, c.ToTexturePixels());
        SaveFx();
        SaveGlow();

        c = new PixelIconCanvas(LeverW, LeverH, 667);
        emit = new bool[LeverW * LeverH];
        magma = new bool[LeverW * LeverH];
        PaintLever();
        SaveSprite(LeverPath, LeverW, LeverH, c.ToTexturePixels());

        c = null;
        emit = magma = null;
        AssetDatabase.SaveAssets();
    }

    // ---------- paint helpers (keep the fx masks in step with the colour layers) ----------

    private static void Mark(Mask m, bool isEmit, bool isMagma)
    {
        for (int i = 0; i < m.M.Length; i++)
        {
            if (!m.M[i]) continue;
            emit[i] = isEmit;
            magma[i] = isMagma;
        }
    }

    private static void Solid(Mask m, Ramp r, float round, float light = 1f, float grain = 0.8f, bool shadow = true)
    {
        c.Shape(m, r, round, light, grain, shadow);
        Mark(m, false, false);
    }

    private static void Glowing(Mask m, Ramp r, float round, bool shadow = false)
    {
        c.Shape(m, r, round, 1f, 0.3f, shadow);
        Mark(m, true, false);
    }

    private static void FlatPaint(Mask m, Ramp r, int tone, bool isEmit = false)
    {
        c.Flat(m, r, tone);
        Mark(m, isEmit, false);
    }

    private static Mask Thorn(Vector2 b0, Vector2 b1, Vector2 tip, float bend)
    {
        Vector2 m0 = (b0 + tip) * 0.5f, m1 = (b1 + tip) * 0.5f;
        Vector2 dir = (tip - (b0 + b1) * 0.5f).normalized;
        var n = new Vector2(-dir.y, dir.x) * bend;
        return c.Between(b0, m0 + n, tip, b1, m1 + n, 20);
    }

    // ---------- body ----------

    private static float ArchY(float x) => 66f - 22f * Mathf.Sin(Mathf.Clamp01((x - 36f) / 248f) * Mathf.PI);

    private static void PaintBody()
    {
        var rng = new System.Random(13);

        // Side thorns (behind the cabinet). Left: 4, right: 2 (the lever socket sits between them).
        void SideThorn(float y, float len, float lift, bool right)
        {
            Vector2 b0 = V(42, y - 6), b1 = V(42, y + 6), tip = V(42 - len, y - lift);
            if (right) { b0 = Mirror(b0); b1 = Mirror(b1); tip = Mirror(tip); }
            var m = Thorn(b0, b1, tip, right ? -3f : 3f);
            Solid(m, Horn, 2.5f, 1f, 0.8f);
            Vector2 mid = Vector2.Lerp((b0 + b1) * 0.5f, tip, 0.45f);
            c.Scratch(mid.x, mid.y, tip.x, tip.y, +2); // lit ridge
        }
        SideThorn(70, 26, 12, false);
        SideThorn(102, 36, 8, false);
        SideThorn(136, 30, 4, false);
        SideThorn(162, 22, -2, false);
        SideThorn(72, 26, 12, true);
        SideThorn(150, 32, 4, true);

        // Spikes along the top arch.
        for (float x = 46; x <= 274; x += 12)
        {
            if (x > 126 && x < 194) continue; // crest
            float y = ArchY(x) + 3f;
            float h = 9f + (float)rng.NextDouble() * 8f + (Mathf.Abs(x - 160f) < 90f ? 3f : 0f);
            float lean = (x - 160f) / 160f * 5f;
            Solid(Thorn(V(x - 4, y), V(x + 4, y), V(x + lean, y - h), lean > 0 ? -1f : 1f), Horn, 1.5f, 1.05f, 0.6f);
        }

        // Horns of the crest.
        foreach (bool right in new[] { false, true })
        {
            Vector2 F(Vector2 p) => right ? Mirror(p) : p;
            // Bull horns: out and down from the skull, then sweeping up to a sharp tip.
            Vector2 tip = F(V(76, 1)), a0 = F(V(140, 16)), c0 = F(V(92, 30)), a1 = F(V(146, 36)), c1 = F(V(100, 50));
            var horn = c.Between(a0, c0, tip, a1, c1, 40);
            Solid(horn, Horn, 4f, 1f, 1f);
            for (int k = 1; k < 8; k++) // ridges
            {
                float u = k / 9f;
                Vector2 a = Bez(a0, c0, tip, u), b = Bez(a1, c1, tip, u);
                c.Scratch(a.x, a.y, b.x, b.y, -2);
            }
        }

        // Cabinet (gothic arch top), window hole cut out.
        var archPts = new List<Vector2>();
        for (int k = 0; k <= 24; k++)
        {
            float x = Mathf.Lerp(36f, 284f, k / 24f);
            archPts.Add(V(x, ArchY(x)));
        }
        archPts.Add(V(290, 96));
        archPts.Add(V(286, 140));
        archPts.Add(V(294, 176));
        archPts.Add(V(26, 176));
        archPts.Add(V(34, 140));
        archPts.Add(V(30, 96));
        Mask window = c.Rect(WinX0, WinY0, WinX1 - 1, WinY1 - 1);
        Mask cabinet = c.Poly(archPts.ToArray()).Minus(window);
        Solid(cabinet, HellIron, 6f, 1f, 1.3f);
        // Inset border groove following the outline.
        for (int k = 0; k < 24; k++)
        {
            float x0 = Mathf.Lerp(42f, 278f, k / 24f), x1 = Mathf.Lerp(42f, 278f, (k + 1) / 24f);
            c.Scratch(x0, ArchY(x0) + 6f, x1, ArchY(x1) + 6f, -2);
            c.Scratch(x0, ArchY(x0) + 7f, x1, ArchY(x1) + 7f, +1);
        }

        // Plinth.
        Mask plinth = c.Poly(18, 166, 302, 166, 312, 196, 318, 216, 2, 216, 8, 196);
        Solid(plinth, HellIron, 4f, 0.85f, 1.4f);
        c.Scratch(20, 171, 300, 171, -3);
        c.Scratch(20, 172, 300, 172, +1);
        // Plinth thorns, out and down (they end up in the magma).
        foreach (bool right in new[] { false, true })
        {
            Vector2 F(Vector2 p) => right ? Mirror(p) : p;
            Solid(Thorn(F(V(14, 176)), F(V(16, 190)), F(V(0, 196)), right ? 2f : -2f), Horn, 2f, 1f, 0.6f);
            Solid(Thorn(F(V(24, 166)), F(V(34, 168)), F(V(10, 154)), right ? -2f : 2f), Horn, 2f, 1f, 0.6f);
        }

        // Reel window frame: black iron, rivets, corner spikes.
        Mask frame = c.Rect(WinX0 - 8, WinY0 - 8, WinX1 + 7, WinY1 + 7).Minus(window);
        Solid(frame, BlackIron, 3f, 1f, 1f);
        for (float x = WinX0 - 2; x <= WinX1 + 2; x += 14)
        {
            foreach (float y in new[] { WinY0 - 4.5f, WinY1 + 3.5f })
                Solid(c.Circle(x, y, 1.7f), BlackIron, 1.5f, 1.4f, 0.2f, shadow: false);
        }
        foreach (float y in new[] { 100f, 124f })
        foreach (float x in new[] { WinX0 - 4.5f, WinX1 + 3.5f })
            Solid(c.Circle(x, y, 1.7f), BlackIron, 1.5f, 1.4f, 0.2f, shadow: false);
        foreach (var (corner, dir) in new[]
                 {
                     (V(WinX0 - 8, WinY0 - 8), V(-1, -1)), (V(WinX1 + 7, WinY0 - 8), V(1, -1)),
                     (V(WinX0 - 8, WinY1 + 7), V(-1, 1)), (V(WinX1 + 7, WinY1 + 7), V(1, 1)),
                 })
        {
            Vector2 n = V(-dir.y, dir.x).normalized * 4f;
            Solid(Thorn(corner + n - dir * 4f, corner - n - dir * 4f, corner + dir * 9f, 0f), Horn, 1.5f, 1.1f, 0.4f);
        }

        // Glowing vein cracks over the cabinet face (not over the frame or the rune band).
        Mask face = cabinet.Minus(c.Rect(WinX0 - 9, WinY0 - 9, WinX1 + 8, WinY1 + 8)).Minus(c.Rect(92, 62, 228, 79));
        Mask veins = new(W, H);
        void Vein(Vector2 p, float angle, float reach, int forks)
        {
            while (reach > 0f)
            {
                angle += ((float)rng.NextDouble() - 0.5f) * 1.1f;
                float step = 3f + (float)rng.NextDouble() * 4f;
                Vector2 q = p + V(Mathf.Cos(angle), Mathf.Sin(angle)) * step;
                veins = veins.Union(c.Capsule(p.x, p.y, q.x, q.y, 0.7f));
                if (forks > 0 && rng.NextDouble() < 0.25)
                {
                    forks--;
                    Vein(q, angle + (rng.NextDouble() < 0.5 ? 0.9f : -0.9f), reach * 0.45f, 0);
                }
                p = q;
                reach -= step;
            }
        }
        // From the frame corners and the crest outward, and from the plinth upward.
        Vein(V(WinX0 - 9, WinY0 - 9), -2.4f, 40f, 2);
        Vein(V(WinX1 + 8, WinY0 - 9), -0.7f, 40f, 2);
        Vein(V(WinX0 - 9, WinY1 + 8), 2.3f, 26f, 1);
        Vein(V(WinX1 + 8, WinY1 + 8), 0.8f, 26f, 1);
        Vein(V(140, 56), 3.4f, 50f, 2);
        Vein(V(180, 56), -0.25f, 50f, 2);
        Vein(V(96, 166), -1.9f, 18f, 1);
        Vein(V(224, 166), -1.2f, 18f, 1);
        Vein(V(60, 160), -2.4f, 20f, 1);
        Vein(V(260, 160), -0.7f, 20f, 1);
        veins = veins.Intersect(face);
        FlatPaint(veins, Rune, 3, true);
        // Darker scorched rim along the veins.
        Mask rim = new(W, H);
        for (int y = 1; y < H - 1; y++)
        for (int x = 1; x < W - 1; x++)
        {
            int i = y * W + x;
            if (veins.M[i] || !face.M[i]) continue;
            rim.M[i] = veins[x - 1, y] || veins[x + 1, y] || veins[x, y - 1] || veins[x, y + 1];
        }
        c.Tone(rim, -2);

        // Rune band under the crest.
        FlatPaint(c.Rect(92, 64, 228, 77), Dark, 1);
        c.Scratch(92, 63, 228, 63, +2);
        c.Scratch(92, 78, 228, 78, +2);
        for (int k = 0; k < 10; k++)
        {
            float gx = 97f + k * 13f, gy = 66f;
            Mask g = new(W, H);
            int strokes = 2 + rng.Next(2);
            for (int s = 0; s < strokes; s++)
            {
                Vector2 a = V(gx + rng.Next(0, 9), gy + rng.Next(0, 3)), b = V(gx + rng.Next(0, 9), gy + 8 + rng.Next(0, 3));
                if (s == 2) { a = V(gx, gy + 5); b = V(gx + 8, gy + 4); }
                g = g.Union(c.Capsule(a.x, a.y, b.x, b.y, 0.6f));
            }
            g = g.Union(c.Capsule(gx + 4, gy, gx + 4, gy + 10, 0.6f));
            FlatPaint(g.Intersect(c.Rect(93, 65, 227, 76)), Rune, 4, true);
        }

        // Soul slot under the window (coin slot of the machine).
        FlatPaint(c.Rect(146, 154, 174, 163), BlackIron, 2);
        c.Scratch(146, 153, 174, 153, +2);
        FlatPaint(c.Rect(150, 157, 170, 159), Dark, 0);
        FlatPaint(c.Rect(152, 158, 168, 158), HellFire, 4, true);
        foreach (float x in new[] { 118f, 202f })
            Skull(x, 158f, 0.95f, null);

        // Crest: horned demon skull, glowing slanted eyes crying blood, small crown spikes.
        foreach (float x in new[] { 148f, 160f, 172f })
        {
            float h = x == 160f ? 14f : 9f;
            Solid(Thorn(V(x - 4, 16), V(x + 4, 16), V(x + (x - 160f) * 0.3f, 16 - h), 0f), Horn, 1.5f, 1.1f, 0.5f);
        }
        Mask cranium = c.Ellipse(160, 30, 23, 19);
        Mask jaw = c.Poly(142, 38, 178, 38, 171, 58, 149, 58);
        Solid(cranium.Union(jaw), Bone, 5f, 0.95f, 1.2f);
        c.Tone(c.Rect(130, 40, 190, 60), -1); // shadow under the brow
        foreach (float d in new[] { -1f, 1f })
        {
            float ex = 160f + 9f * d;
            FlatPaint(c.Ellipse(ex, 32, 6.5f, 5f, 22f * d), Dark, 0);
            Glowing(c.Ellipse(ex + 0.5f * d, 32.5f, 3.6f, 2.3f, 22f * d), HellFire, 2.5f);
            // Brow ridge.
            Solid(c.Capsule(ex - 6f * d, 24.5f - 2f, ex + 7f * d, 27.5f, 1.6f, 1.2f), Bone, 1.2f, 1.15f, 0.3f, shadow: false);
            // Tears of blood.
            float tx = ex - 1f * d;
            Mask tear = c.Capsule(tx, 36, tx + 0.5f * d, 52 + 4f * (d > 0 ? 1 : 0), 1.1f, 1.5f)
                .Union(c.Circle(tx + 0.5f * d, 53 + 4f * (d > 0 ? 1 : 0), 2f));
            Solid(tear, Blood, 1.5f, 1.15f, 0.3f, shadow: false);
        }
        FlatPaint(c.Poly(160, 38, 156, 45, 164, 45), Dark, 0);
        for (int k = -4; k <= 4; k++)
            c.Scratch(160 + k * 3f, 50, 160 + k * 3f, 57, -3);
        c.Scratch(147, 50, 173, 50, -2);
        c.Scratch(166, 13, 170, 20, -3);
        c.Scratch(170, 20, 168, 24, -3);

        // Blood running down from the top arch and over the window frame.
        void Drip(float x, float y0, float len, float r)
        {
            // Thin at the top, a fat drop at the end.
            Mask d = c.Capsule(x, y0, x + ((float)rng.NextDouble() - 0.5f), y0 + len, r * 0.6f, r)
                .Union(c.Circle(x, y0 + len + r * 0.8f, r * 1.5f));
            Solid(d, Blood, 1.5f, 1.15f, 0.4f, shadow: false);
            c.Dot(Mathf.RoundToInt(x - r * 0.6f), Mathf.RoundToInt(y0 + len), Blood, Blood.Top);
        }
        foreach (float x in new[] { 50f, 63f, 80f, 238f, 255f, 270f })
            Drip(x, ArchY(x) + 2f, 6f + (float)rng.NextDouble() * 16f, 1.3f + (float)rng.NextDouble() * 0.5f);
        foreach (float x in new[] { 96f, 224f })
            Drip(x, 79f, 2f + (float)rng.NextDouble() * 3f, 1.1f); // off the rune band
        foreach (float x in new[] { 74f, 131f, 196f, 243f })
            Drip(x, WinY0 - 8f, 4f + (float)rng.NextDouble() * 4f, 1.1f);

        // Teeth of the maw (in the window, over the reel) and the two centre fangs = the pointer.
        for (float x = WinX0 + 6f; x <= WinX1 - 6f; x += 11f)
        {
            if (Mathf.Abs(x - 160f) < 12f) continue;
            float len = 4.5f + (float)rng.NextDouble() * 2.5f;
            Solid(c.Poly(x - 4, WinY0 - 1, x + 4, WinY0 - 1, x + (float)rng.NextDouble() - 0.5f, WinY0 + len), Bone, 1.5f, 1f, 0.5f);
            len = 4.5f + (float)rng.NextDouble() * 2.5f;
            Solid(c.Poly(x - 4, WinY1, x + 4, WinY1, x + (float)rng.NextDouble() - 0.5f, WinY1 - len - 1), Bone, 1.5f, 1f, 0.5f);
        }
        Solid(c.Between(V(150, WinY0 - 3), V(152, WinY0 + 8), V(160, WinY0 + 18), V(170, WinY0 - 3), V(168, WinY0 + 8), 24), Bone, 3f, 1.05f, 0.5f);
        Solid(c.Between(V(150, WinY1 + 2), V(152, WinY1 - 9), V(160, WinY1 - 19), V(170, WinY1 + 2), V(168, WinY1 - 9), 24), Bone, 3f, 1.05f, 0.5f);
        Solid(c.Between(V(155, WinY0 + 8), V(156, WinY0 + 12), V(160, WinY0 + 18), V(165, WinY0 + 8), V(164, WinY0 + 12), 12), Blood, 1f, 1.2f, 0.2f, shadow: false);
        Solid(c.Between(V(155, WinY1 - 9), V(156, WinY1 - 13), V(160, WinY1 - 19), V(165, WinY1 - 9), V(164, WinY1 - 13), 12), Blood, 1f, 1.2f, 0.2f, shadow: false);
        Drip(158f, WinY0 + 16f, 3f, 0.9f); // blood dripping off the top fang

        // Lever socket on the right side.
        Solid(c.Capsule(284, SocketY, SocketX, SocketY, 4.5f), BlackIron, 2f, 1f, 0.6f);
        Solid(c.Circle(SocketX, SocketY, 7.5f), BlackIron, 3f, 1.05f, 0.8f);
        FlatPaint(c.Circle(SocketX, SocketY, 3f), Dark, 0);
        Glowing(c.Circle(SocketX, SocketY, 1.4f), HellFire, 1f);

        // Magma climbing up the bottom: base line + tongues; everything painted below it is magma.
        var tongues = new[] { (36f, 10f, 24f), (74f, 7f, 16f), (110f, 12f, 30f), (150f, 6f, 12f),
                              (192f, 9f, 28f), (232f, 12f, 20f), (276f, 8f, 26f) };
        Mask region = new(W, H);
        for (int x = 0; x < W; x++)
        {
            float edge = 184f + 2f * Mathf.Sin(x * 0.31f) + 1.5f * Mathf.Sin(x * 0.11f + 1f);
            foreach (var (tx, tw, th) in tongues)
            {
                float u = (x + 0.5f - tx) / tw;
                if (Mathf.Abs(u) < 1f)
                    edge -= th * Mathf.Sqrt(1f - u * u);
            }
            for (int y = Mathf.Max(0, Mathf.FloorToInt(edge)); y < H; y++)
                region.M[y * W + x] = true;
        }
        Mask opaque = new(W, H);
        for (int y = 0; y < H; y++)
        for (int x = 0; x < W; x++)
            opaque.M[y * W + x] = c.Opaque(x, y);
        Mask lava = region.Intersect(opaque).Minus(c.Rect(WinX0 - 9, 0, WinX1 + 8, WinY1 + 8));
        c.Flat(lava, Blood, 2);
        Mark(lava, false, true);

        // Skulls half sunk in the magma.
        Mask above = c.Rect(0, 0, W, 200);
        Skull(64f, 199f, 1.3f, above);
        Skull(160f, 201f, 1.5f, above);
        Skull(258f, 198f, 1.25f, above);
    }

    /// <summary>Grim skull; clip (optional) keeps only the part inside it (sunk in magma).</summary>
    private static void Skull(float cx, float cy, float s, Mask clip)
    {
        Mask Clip(Mask m) => clip != null ? m.Intersect(clip) : m;
        var cranium = c.Ellipse(cx, cy - 1.5f * s, 7.2f * s, 6.8f * s);
        var jaw = c.Poly(cx - 4.6f * s, cy + 2.5f * s, cx + 4.6f * s, cy + 2.5f * s, cx + 3.4f * s, cy + 8f * s, cx - 3.4f * s, cy + 8f * s);
        Solid(Clip(cranium.Union(jaw)), Bone, 3f * s, 0.9f, 0.8f);
        foreach (float d in new[] { -1f, 1f })
        {
            FlatPaint(Clip(c.Ellipse(cx + 2.9f * d * s, cy - 0.6f * s, 2.1f * s, 2.3f * s, -12f * d)), Dark, 0);
            Glowing(Clip(c.Circle(cx + 2.9f * d * s, cy - 0.4f * s, 0.8f * s)), HellFire, 1f);
        }
        FlatPaint(Clip(c.Poly(cx, cy + 1.8f * s, cx - 1.2f * s, cy + 3.8f * s, cx + 1.2f * s, cy + 3.8f * s)), Dark, 0);
    }

    // ---------- lever ----------

    private static void PaintLever()
    {
        float cx = LeverW / 2f;
        // Crown of thorns behind the knob.
        for (int k = 0; k < 8; k++)
        {
            float a = k / 8f * Mathf.PI * 2f + 0.2f;
            Vector2 dir = V(Mathf.Cos(a), Mathf.Sin(a));
            Vector2 n = V(-dir.y, dir.x) * 2.6f;
            Vector2 b = V(cx, 18) + dir * 9f;
            Solid(c.Poly(b.x + n.x, b.y + n.y, b.x - n.x, b.y - n.y, b.x + dir.x * 8f, b.y + dir.y * 8f), Horn, 1.2f, 1.1f, 0.4f);
        }
        // Shaft with spikes.
        Solid(c.Capsule(cx, LeverPivotY, cx, 26, 2.8f, 2.2f), HellIron, 2.5f, 1.1f, 0.8f);
        foreach (var (y, d) in new[] { (92f, -1f), (74f, 1f), (56f, -1f), (40f, 1f) })
            Solid(c.Poly(cx + 2f * d, y - 3, cx + 2f * d, y + 3, cx + 8f * d, y - 4), Horn, 1.2f, 1.1f, 0.4f);
        Solid(c.Circle(cx, LeverPivotY, 5f), BlackIron, 2.5f, 1.1f, 0.5f);
        // Blood orb knob with a glowing heart.
        Solid(c.Circle(cx, 18, 11f), Blood, 9f, 1.05f, 0.8f);
        Glowing(c.Circle(cx + 1, 19, 5f), HellFire, 5f);
        c.Dot(Mathf.RoundToInt(cx - 5), 12, Blood, Blood.Top);
        c.Dot(Mathf.RoundToInt(cx - 4), 12, Blood, Blood.Top);
        c.Dot(Mathf.RoundToInt(cx - 5), 13, Blood, Blood.Top - 1);
        // Drip down the shaft.
        Solid(c.Capsule(cx + 1, 28, cx + 1, 38, 1f, 1.3f).Union(c.Circle(cx + 1, 39, 1.8f)), Blood, 1.2f, 1.15f, 0.3f, shadow: false);
    }

    // ---------- io ----------

    private static Color[] FlipRows(Color[] top, int w, int h)
    {
        var o = new Color[top.Length];
        for (int y = 0; y < h; y++)
            System.Array.Copy(top, y * w, o, (h - 1 - y) * w, w);
        return o;
    }

    private static void SaveFx()
    {
        var px = new Color[W * H];
        for (int i = 0; i < px.Length; i++)
            px[i] = new Color(emit[i] ? 1f : 0f, magma[i] ? 1f : 0f, 0f, 1f);
        SaveData(FxPath, W, H, FlipRows(px, W, H), FilterMode.Point);
    }

    /// <summary>Blur the masks (two box passes, radius 5 art px), half resolution, bilinear.</summary>
    private static void SaveGlow()
    {
        float[] e = Blur(Blur(ToFloat(emit), 5), 5), m = Blur(Blur(ToFloat(magma), 5), 5);
        int w = W / 2, h = H / 2;
        var px = new Color[w * h];
        for (int y = 0; y < h; y++)
        for (int x = 0; x < w; x++)
        {
            int i = y * 2 * W + x * 2;
            float ev = (e[i] + e[i + 1] + e[i + W] + e[i + W + 1]) * 0.25f;
            float mv = (m[i] + m[i + 1] + m[i + W] + m[i + W + 1]) * 0.25f;
            px[y * w + x] = new Color(Mathf.Clamp01(ev * 3.5f), Mathf.Clamp01(mv * 1.25f), 0f, 1f);
        }
        SaveData(GlowPath, w, h, FlipRows(px, w, h), FilterMode.Bilinear);
    }

    private static float[] ToFloat(bool[] b)
    {
        var f = new float[b.Length];
        for (int i = 0; i < b.Length; i++) f[i] = b[i] ? 1f : 0f;
        return f;
    }

    private static float[] Blur(float[] src, int r)
    {
        var tmp = new float[src.Length];
        var dst = new float[src.Length];
        float inv = 1f / (2 * r + 1);
        for (int y = 0; y < H; y++)
        for (int x = 0; x < W; x++)
        {
            float s = 0f;
            for (int k = -r; k <= r; k++) s += src[y * W + Mathf.Clamp(x + k, 0, W - 1)];
            tmp[y * W + x] = s * inv;
        }
        for (int y = 0; y < H; y++)
        for (int x = 0; x < W; x++)
        {
            float s = 0f;
            for (int k = -r; k <= r; k++) s += tmp[Mathf.Clamp(y + k, 0, H - 1) * W + x];
            dst[y * W + x] = s * inv;
        }
        return dst;
    }

    private static void SaveSprite(string path, int w, int h, Color[] pixels)
    {
        WritePng(path, w, h, pixels);
        var imp = (TextureImporter)AssetImporter.GetAtPath(path);
        imp.textureType = TextureImporterType.Sprite;
        imp.spriteImportMode = SpriteImportMode.Single;
        imp.alphaIsTransparency = true;
        imp.filterMode = FilterMode.Point;
        imp.mipmapEnabled = false;
        imp.wrapMode = TextureWrapMode.Clamp;
        imp.textureCompression = TextureImporterCompression.Uncompressed;
        imp.spritePixelsPerUnit = 100f;
        imp.SaveAndReimport();
    }

    private static void SaveData(string path, int w, int h, Color[] pixels, FilterMode filter)
    {
        WritePng(path, w, h, pixels);
        var imp = (TextureImporter)AssetImporter.GetAtPath(path);
        imp.textureType = TextureImporterType.Default;
        imp.sRGBTexture = false;
        imp.alphaSource = TextureImporterAlphaSource.None;
        imp.filterMode = filter;
        imp.mipmapEnabled = false;
        imp.wrapMode = TextureWrapMode.Clamp;
        imp.textureCompression = TextureImporterCompression.Uncompressed;
        imp.npotScale = TextureImporterNPOTScale.None;
        imp.SaveAndReimport();
    }

    private static void WritePng(string path, int w, int h, Color[] pixels)
    {
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.SetPixels(pixels);
        tex.Apply();
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(path);
    }
}
