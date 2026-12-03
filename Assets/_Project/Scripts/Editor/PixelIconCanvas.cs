using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Editor-only pixel-art painter for the item icons (ItemIconGenerator). Every shape is a mask that gets lit like a
/// small 3D form: a capped distance field inside the mask is the height (round = bevel width in px), its gradient
/// the normal, light from the top-left. The light level picks a colour from the shape's ramp (dark -> light) with
/// 4 x 4 ordered dithering, so every shape is shaded with a few hand-picked colours (grim, low-key ramps).
/// New shapes drop a small shadow on what is already painted (bottom-right), lower shapes get a dark inner edge
/// where a later shape overlaps them, and the whole silhouette gets a 1 px near-black outline. Glow / smoke goes
/// into a separate soft layer composited behind the shapes. y runs down (row 0 = top), like a paint program.
/// </summary>
public sealed class PixelIconCanvas
{
    public sealed class Ramp
    {
        public readonly Color[] C;
        public readonly bool Emissive;   // ignores light: glows from inside (flames, runes)
        public Ramp(bool emissive, params string[] hex)
        {
            Emissive = emissive;
            C = new Color[hex.Length];
            for (int i = 0; i < hex.Length; i++)
                ColorUtility.TryParseHtmlString("#" + hex[i], out C[i]);
        }
        public Ramp(params string[] hex) : this(false, hex) { }
        public int Top => C.Length - 1;
    }

    // ---------- Grim palette ----------
    public static readonly Ramp Iron = new("09080b", "18161b", "29262d", "3d3942", "57525c", "7c7781", "a8a3ab");
    public static readonly Ramp Steel = new("0c0d11", "1c1f26", "30343e", "4a505c", "6d7480", "9aa2ad", "d0d6dd");
    public static readonly Ramp Wood = new("0e0806", "201209", "341d10", "4b2b17", "653c21", "80512f");
    public static readonly Ramp Leather = new("0c0707", "1b0e0d", "2d1714", "42221c", "5a3126", "714231");
    public static readonly Ramp DarkLeather = new("080406", "13080c", "220d14", "34121c", "4a1825", "60212f");
    public static readonly Ramp Bone = new("150f0a", "30251a", "524331", "7a6a50", "a29275", "c8bc9c", "e7dfc6");
    public static readonly Ramp Gold = new("140b04", "2f1e08", "50360d", "7a5415", "a37624", "cca043", "f0d483");
    public static readonly Ramp Blood = new("0f0103", "2a0307", "4c060d", "740b15", "a1141c", "cc2a26", "f0644a");
    public static readonly Ramp Stone = new("0c0b0d", "1b191d", "2c2930", "403c45", "57535d", "726e79");
    public static readonly Ramp Parchment = new("1e160d", "3a2d1c", "5b4a31", "7f6c4b", "a39068", "c4b48a");
    public static readonly Ramp Wax = new("1a1510", "3a3226", "5f5541", "8a7f66", "b4a98d", "d9d0b6");
    public static readonly Ramp BlackWax = new("060506", "100d10", "1c171c", "2a232a", "3b3239");
    public static readonly Ramp Flesh = new("140305", "330910", "56101a", "7d1a24", "a62a2e", "cc4a3e", "ea7a5e");
    public static readonly Ramp Membrane = new("0d0204", "22050a", "3a0a12", "551019", "6f1820");
    public static readonly Ramp GlassRed = new("1a0206", "3e050d", "6b0a17", "9c1424", "cc2c34", "f07060", "ffd0b8");
    public static readonly Ramp GlassAzure = new("040b1c", "0a1c3d", "123463", "1e558f", "3482bb", "62b3dd", "b8ecfa");
    public static readonly Ramp GlassViolet = new("0d0518", "1d0b34", "321456", "4c2179", "6b369d", "9561c2", "d0b0ee");
    public static readonly Ramp Flame = new(true, "3a0703", "7a1904", "b8390a", "e0701a", "f5ae3a", "ffe48a", "fffbe0");
    public static readonly Ramp HellFire = new(true, "2a0205", "5c0508", "960c10", "cc1e16", "f04a26", "ff8a4a", "ffd2a0");
    public static readonly Ramp Soul = new(true, "06142a", "0e2f5c", "1b5a95", "3590c8", "6cc4ec", "b8ecff", "f2fdff");
    public static readonly Ramp Rune = new(true, "300306", "680810", "a8141a", "e02a22", "ff6a40", "ffc090");
    public static readonly Ramp Abyss = new("030205", "0a0610", "150c1e", "22122f", "331a44", "482459");

    public static readonly Color OutlineColor = new(0.025f, 0.012f, 0.02f, 1f);
    private static readonly Vector3 Light = new Vector3(-0.55f, -0.62f, 0.56f).normalized;
    private static readonly float[] Bayer =
    {
        0f, 8f, 2f, 10f, 12f, 4f, 14f, 6f, 3f, 11f, 1f, 9f, 15f, 7f, 13f, 5f,
    };

    public readonly int W, H;
    private readonly Ramp[] ramp;
    private readonly int[] tone;
    private readonly int[] layer;
    private readonly Color[] fixedColor; // detail pixels painted with an explicit colour (a = 0: none)
    private readonly Color[] glow;       // soft layer behind the shapes
    private int layerCount;
    private readonly int seed;

    public PixelIconCanvas(int w, int h, int seed)
    {
        W = w;
        H = h;
        this.seed = seed;
        ramp = new Ramp[w * h];
        tone = new int[w * h];
        layer = new int[w * h];
        fixedColor = new Color[w * h];
        glow = new Color[w * h];
    }

    public bool Opaque(int x, int y) => x >= 0 && y >= 0 && x < W && y < H && ramp[y * W + x] != null;

    // ---------- Masks ----------

    public sealed class Mask
    {
        public readonly bool[] M;
        public readonly int W, H;
        public Mask(int w, int h) { W = w; H = h; M = new bool[w * h]; }
        public bool this[int x, int y] => x >= 0 && y >= 0 && x < W && y < H && M[y * W + x];

        public Mask Union(Mask o)
        {
            var r = new Mask(W, H);
            for (int i = 0; i < M.Length; i++) r.M[i] = M[i] || o.M[i];
            return r;
        }

        public Mask Minus(Mask o)
        {
            var r = new Mask(W, H);
            for (int i = 0; i < M.Length; i++) r.M[i] = M[i] && !o.M[i];
            return r;
        }

        public Mask Intersect(Mask o)
        {
            var r = new Mask(W, H);
            for (int i = 0; i < M.Length; i++) r.M[i] = M[i] && o.M[i];
            return r;
        }

        /// <summary>Checkerboard-thinned copy (dithered half transparency: ghosts, echoes).</summary>
        public Mask Checker(int phase = 0)
        {
            var r = new Mask(W, H);
            for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
                r.M[y * W + x] = M[y * W + x] && ((x + y + phase) & 1) == 0;
            return r;
        }
    }

    private Mask Fill(Func<float, float, bool> inside)
    {
        var m = new Mask(W, H);
        for (int y = 0; y < H; y++)
        for (int x = 0; x < W; x++)
            m.M[y * W + x] = inside(x + 0.5f, y + 0.5f);
        return m;
    }

    public Mask Poly(params Vector2[] p) => Fill((px, py) =>
    {
        bool inside = false;
        for (int i = 0, j = p.Length - 1; i < p.Length; j = i++)
            if ((p[i].y > py) != (p[j].y > py) && px < (p[j].x - p[i].x) * (py - p[i].y) / (p[j].y - p[i].y) + p[i].x)
                inside = !inside;
        return inside;
    });

    public Mask Poly(params float[] xy)
    {
        var p = new Vector2[xy.Length / 2];
        for (int i = 0; i < p.Length; i++)
            p[i] = new Vector2(xy[i * 2], xy[i * 2 + 1]);
        return Poly(p);
    }

    public Mask Ellipse(float cx, float cy, float rx, float ry, float rotDeg = 0f)
    {
        float c = Mathf.Cos(rotDeg * Mathf.Deg2Rad), s = Mathf.Sin(rotDeg * Mathf.Deg2Rad);
        return Fill((px, py) =>
        {
            float dx = px - cx, dy = py - cy;
            float u = (dx * c + dy * s) / rx, v = (-dx * s + dy * c) / ry;
            return u * u + v * v <= 1f;
        });
    }

    public Mask Circle(float cx, float cy, float r) => Ellipse(cx, cy, r, r);

    public Mask Ring(float cx, float cy, float rx, float ry, float thickness) =>
        Ellipse(cx, cy, rx, ry).Minus(Ellipse(cx, cy, Mathf.Max(0.1f, rx - thickness), Mathf.Max(0.1f, ry - thickness)));

    public Mask Rect(float x0, float y0, float x1, float y1) => Fill((px, py) => px >= x0 && px <= x1 && py >= y0 && py <= y1);

    /// <summary>Thick line, radius r0 at a tapering to r1 at b, round caps.</summary>
    public Mask Capsule(float ax, float ay, float bx, float by, float r0, float r1 = -1f)
    {
        if (r1 < 0f) r1 = r0;
        var a = new Vector2(ax, ay);
        var d = new Vector2(bx - ax, by - ay);
        float len2 = Mathf.Max(1e-4f, d.sqrMagnitude);
        return Fill((px, py) =>
        {
            var p = new Vector2(px, py);
            float t = Mathf.Clamp01(Vector2.Dot(p - a, d) / len2);
            return (p - (a + d * t)).magnitude <= Mathf.Lerp(r0, r1, t);
        });
    }

    public static Vector2 Bez(Vector2 a, Vector2 b, Vector2 c, float t) =>
        (1f - t) * (1f - t) * a + 2f * (1f - t) * t * b + t * t * c;

    /// <summary>Thick quadratic curve (tapering radius).</summary>
    public Mask Curve(Vector2 a, Vector2 ctrl, Vector2 b, float r0, float r1, int steps = 24)
    {
        Mask m = new(W, H);
        for (int i = 0; i < steps; i++)
        {
            Vector2 p = Bez(a, ctrl, b, i / (float)steps), q = Bez(a, ctrl, b, (i + 1) / (float)steps);
            float ra = Mathf.Lerp(r0, r1, i / (float)steps), rb = Mathf.Lerp(r0, r1, (i + 1) / (float)steps);
            m = m.Union(Capsule(p.x, p.y, q.x, q.y, ra, rb));
        }
        return m;
    }

    /// <summary>Filled area between two quadratic curves that share their end point (blades, horns, flames).</summary>
    public Mask Between(Vector2 a0, Vector2 c0, Vector2 b, Vector2 a1, Vector2 c1, int steps = 32)
    {
        var pts = new List<Vector2>();
        for (int i = 0; i <= steps; i++) pts.Add(Bez(a0, c0, b, i / (float)steps));
        for (int i = steps; i >= 0; i--) pts.Add(Bez(a1, c1, b, i / (float)steps));
        return Poly(pts.ToArray());
    }

    // ---------- Painting ----------

    /// <summary>
    /// Paint a lit shape. round = bevel width (px): small = flat face with a bevelled rim, large = pillow / sphere.
    /// light: 1 = normal, &lt;1 darker overall, &gt;1 brighter. grain = surface noise in ramp steps.
    /// </summary>
    public void Shape(Mask mask, Ramp r, float round = 4f, float light = 1f, float grain = 0.6f, bool shadow = true,
                      int noiseScale = 3)
    {
        int id = ++layerCount;
        float[] h = Height(mask, Mathf.Max(0.5f, round));
        if (shadow)
            DropShadow(mask);
        for (int y = 0; y < H; y++)
        for (int x = 0; x < W; x++)
        {
            int i = y * W + x;
            if (!mask.M[i])
                continue;
            float v;
            if (r.Emissive)
            {
                // Glows from the middle: brightest where the shape is thickest.
                v = 0.25f + 0.75f * h[i];
            }
            else
            {
                float hl = x > 0 ? h[i - 1] : 0f, hr = x < W - 1 ? h[i + 1] : 0f;
                float hu = y > 0 ? h[i - W] : 0f, hd = y < H - 1 ? h[i + W] : 0f;
                float s = Mathf.Max(0.5f, round) * 0.5f;
                var n = new Vector3((hl - hr) * s, (hu - hd) * s, 1f).normalized;
                float lambert = Mathf.Max(0f, Vector3.Dot(n, Light));
                v = 0.12f + 0.88f * Mathf.Pow(lambert, 1.35f);
                v *= light;
            }
            v += (Noise(x / (float)noiseScale, y / (float)noiseScale, id) - 0.5f) * grain / r.Top;
            float t = Mathf.Clamp01(v) * r.Top + (Bayer[(x & 3) + (y & 3) * 4] / 16f - 0.47f) * 0.9f;
            ramp[i] = r;
            tone[i] = Mathf.Clamp(Mathf.RoundToInt(t), 0, r.Top);
            layer[i] = id;
            fixedColor[i].a = 0f;
        }
        InnerEdges(id, mask);
    }

    /// <summary>Flat fill with one ramp tone (no lighting), e.g. dark holes, pupils.</summary>
    public void Flat(Mask mask, Ramp r, int toneIndex, bool shadow = false)
    {
        int id = ++layerCount;
        if (shadow)
            DropShadow(mask);
        for (int i = 0; i < mask.M.Length; i++)
        {
            if (!mask.M[i])
                continue;
            ramp[i] = r;
            tone[i] = Mathf.Clamp(toneIndex, 0, r.Top);
            layer[i] = id;
            fixedColor[i].a = 0f;
        }
    }

    /// <summary>Shift tones (+ lighter / - darker) inside a mask, only on painted pixels (highlights, grooves).</summary>
    public void Tone(Mask mask, int delta)
    {
        for (int i = 0; i < mask.M.Length; i++)
            if (mask.M[i] && ramp[i] != null)
                tone[i] = Mathf.Clamp(tone[i] + delta, 0, ramp[i].Top);
    }

    /// <summary>1 px line that shifts tones on painted pixels (engravings, cracks, wood grain, edge glints).</summary>
    public void Scratch(float x0, float y0, float x1, float y1, int delta)
    {
        foreach (var (x, y) in LinePixels(x0, y0, x1, y1))
        {
            int i = y * W + x;
            if (x >= 0 && y >= 0 && x < W && y < H && ramp[i] != null)
                tone[i] = Mathf.Clamp(tone[i] + delta, 0, ramp[i].Top);
        }
    }

    /// <summary>1 px line in a ramp tone, painted even over empty pixels (strings, chains, runes).</summary>
    public void Line(float x0, float y0, float x1, float y1, Ramp r, int toneIndex)
    {
        int id = ++layerCount;
        foreach (var (x, y) in LinePixels(x0, y0, x1, y1))
            SetPixel(x, y, r, toneIndex, id);
    }

    public void Dot(int x, int y, Ramp r, int toneIndex) => SetPixel(x, y, r, toneIndex, ++layerCount);

    private void SetPixel(int x, int y, Ramp r, int toneIndex, int id)
    {
        if (x < 0 || y < 0 || x >= W || y >= H)
            return;
        int i = y * W + x;
        ramp[i] = r;
        tone[i] = Mathf.Clamp(toneIndex, 0, r.Top);
        layer[i] = id;
        fixedColor[i].a = 0f;
    }

    /// <summary>Soft glow / smoke behind the shapes: alpha in 4 dithered steps, strongest at the centre.</summary>
    public void Glow(float cx, float cy, float rx, float ry, Color c, float strength = 0.7f)
    {
        for (int y = 0; y < H; y++)
        for (int x = 0; x < W; x++)
        {
            float dx = (x + 0.5f - cx) / rx, dy = (y + 0.5f - cy) / ry;
            float d = Mathf.Sqrt(dx * dx + dy * dy);
            if (d >= 1f)
                continue;
            float a = (1f - d) * (1f - d) * strength;
            a = Mathf.Floor(a * 5f + Bayer[(x & 3) + (y & 3) * 4] / 16f) / 5f;
            if (a <= 0f)
                continue;
            int i = y * W + x;
            if (a > glow[i].a)
                glow[i] = new Color(c.r, c.g, c.b, Mathf.Min(0.85f, a));
        }
    }

    /// <summary>Random emissive sparks / embers in a box (single pixels, some with a dimmer neighbour).</summary>
    public void Sparks(float x0, float y0, float x1, float y1, int count, Ramp r, int seedOffset = 0)
    {
        var rng = new System.Random(seed * 31 + seedOffset);
        for (int k = 0; k < count; k++)
        {
            int x = Mathf.RoundToInt(Mathf.Lerp(x0, x1, (float)rng.NextDouble()));
            int y = Mathf.RoundToInt(Mathf.Lerp(y0, y1, (float)rng.NextDouble()));
            int t = r.Top - rng.Next(3);
            Dot(x, y, r, t);
            if (rng.NextDouble() < 0.5)
                Dot(x, y + 1, r, t - 2);
        }
    }

    // ---------- Internals ----------

    /// <summary>Capped distance-to-edge (chamfer 3-4), eased: 0 at the rim, 1 from `round` px inwards.</summary>
    private float[] Height(Mask mask, float round)
    {
        const int big = 1 << 20;
        var d = new int[W * H];
        for (int i = 0; i < d.Length; i++)
            d[i] = mask.M[i] ? big : 0;
        for (int y = 0; y < H; y++)
        for (int x = 0; x < W; x++)
        {
            int i = y * W + x;
            if (d[i] == 0) continue;
            int v = d[i];
            v = Mathf.Min(v, (x > 0 ? d[i - 1] : 0) + 3);
            v = Mathf.Min(v, (y > 0 ? d[i - W] : 0) + 3);
            v = Mathf.Min(v, (x > 0 && y > 0 ? d[i - W - 1] : 0) + 4);
            v = Mathf.Min(v, (x < W - 1 && y > 0 ? d[i - W + 1] : 0) + 4);
            d[i] = v;
        }
        for (int y = H - 1; y >= 0; y--)
        for (int x = W - 1; x >= 0; x--)
        {
            int i = y * W + x;
            if (d[i] == 0) continue;
            int v = d[i];
            v = Mathf.Min(v, (x < W - 1 ? d[i + 1] : 0) + 3);
            v = Mathf.Min(v, (y < H - 1 ? d[i + W] : 0) + 3);
            v = Mathf.Min(v, (x < W - 1 && y < H - 1 ? d[i + W + 1] : 0) + 4);
            v = Mathf.Min(v, (x > 0 && y < H - 1 ? d[i + W - 1] : 0) + 4);
            d[i] = v;
        }
        var h = new float[W * H];
        for (int i = 0; i < h.Length; i++)
        {
            if (d[i] == 0) continue;
            float t = Mathf.Clamp01(d[i] / 3f / round);
            h[i] = 1f - (1f - t) * (1f - t);
        }
        return h;
    }

    /// <summary>The new shape darkens what lies 2 px down-right of its silhouette (light from the top-left).</summary>
    private void DropShadow(Mask mask)
    {
        for (int y = 0; y < H; y++)
        for (int x = 0; x < W; x++)
        {
            int i = y * W + x;
            if (ramp[i] == null || mask.M[i])
                continue;
            if (mask[x - 2, y - 2] || mask[x - 1, y - 2] || mask[x - 2, y - 1])
                tone[i] = Mathf.Max(0, tone[i] - 2);
        }
    }

    /// <summary>Lower layers get their darkest-but-one tone right where this shape covers them.</summary>
    private void InnerEdges(int id, Mask mask)
    {
        for (int y = 0; y < H; y++)
        for (int x = 0; x < W; x++)
        {
            int i = y * W + x;
            if (ramp[i] == null || mask.M[i] || layer[i] >= id)
                continue;
            if (mask[x - 1, y] || mask[x + 1, y] || mask[x, y - 1] || mask[x, y + 1])
                tone[i] = Mathf.Min(tone[i], 1);
        }
    }

    private static IEnumerable<(int, int)> LinePixels(float x0, float y0, float x1, float y1)
    {
        int steps = Mathf.CeilToInt(Mathf.Max(Mathf.Abs(x1 - x0), Mathf.Abs(y1 - y0))) + 1;
        int lx = int.MinValue, ly = int.MinValue;
        for (int s = 0; s <= steps; s++)
        {
            float t = s / (float)steps;
            int x = Mathf.FloorToInt(Mathf.Lerp(x0, x1, t)), y = Mathf.FloorToInt(Mathf.Lerp(y0, y1, t));
            if (x == lx && y == ly) continue;
            lx = x; ly = y;
            yield return (x, y);
        }
    }

    private float Noise(float x, float y, int salt)
    {
        int xi = Mathf.FloorToInt(x), yi = Mathf.FloorToInt(y);
        float fx = x - xi, fy = y - yi;
        fx = fx * fx * (3f - 2f * fx);
        fy = fy * fy * (3f - 2f * fy);
        float a = ProceduralNoise.Hash(xi, yi, seed + salt), b = ProceduralNoise.Hash(xi + 1, yi, seed + salt);
        float c = ProceduralNoise.Hash(xi, yi + 1, seed + salt), d = ProceduralNoise.Hash(xi + 1, yi + 1, seed + salt);
        return Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fy);
    }

    /// <summary>Final image: glow behind, shapes, 1 px outline around the silhouette. Row 0 = top.</summary>
    public Color[] Compose(bool outline = true)
    {
        var px = new Color[W * H];
        for (int i = 0; i < px.Length; i++)
            px[i] = ramp[i] != null ? ramp[i].C[tone[i]] : glow[i];
        if (outline)
        {
            var add = new bool[W * H];
            for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                int i = y * W + x;
                if (ramp[i] != null)
                    continue;
                if (Opaque(x - 1, y) || Opaque(x + 1, y) || Opaque(x, y - 1) || Opaque(x, y + 1))
                    add[i] = true;
            }
            for (int i = 0; i < px.Length; i++)
                if (add[i])
                    px[i] = OutlineColor;
        }
        return px;
    }

    /// <summary>Compose and flip into Unity's bottom-up pixel order.</summary>
    public Color[] ToTexturePixels(bool outline = true)
    {
        Color[] top = Compose(outline);
        var o = new Color[top.Length];
        for (int y = 0; y < H; y++)
            Array.Copy(top, y * W, o, (H - 1 - y) * W, W);
        return o;
    }
}
