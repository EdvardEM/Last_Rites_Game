using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using static PixelIconCanvas;

/// <summary>
/// Grim pixel-art for the pause menu (user 2026-12-05: "grim and cracked, grey, skulls where you can"), painted in code
/// on PixelIconCanvas at half the on-screen size (shown 2x, point filter):
/// - T_PauseButton (280 x 50): chipped grey stone slab, deep cracks, carved groove, a skull at each end.
/// - T_PausePlate (220 x 60): damage-row plate, same stone, skull on the right end.
/// - T_PauseTable (297 x 313): cracked stone frame around the damage table, dark recess, skull in every corner.
/// Deterministic (fixed seeds): re-baking gives the same pixels. Called by PauseMenuBuilder.
/// Menu: Tools/Survivors/Bake Pause Menu Art.
/// </summary>
public static class PauseMenuArtGenerator
{
    public const string Folder = "Assets/_Project/Art/UI/PauseMenu";
    public const string ButtonPath = Folder + "/T_PauseButton.png";
    public const string PlatePath = Folder + "/T_PausePlate.png";
    public const string TablePath = Folder + "/T_PauseTable.png";

    /// <summary>Neutral grey stone (the shared Stone ramp leans purple).</summary>
    private static readonly Ramp Grey = new("0a0a0b", "161617", "242426", "353538", "4a4a4e", "626267", "7e7e84", "9c9ca2");
    private static readonly Ramp Dark = new("050506", "0c0c0e", "141417", "1d1d21");

    private static Vector2 V(float x, float y) => new(x, y);

    [MenuItem("Tools/Survivors/Bake Pause Menu Art")]
    public static void Bake()
    {
        ItemIconGenerator.EnsureFolders(Folder);
        Save(ButtonPath, 280, 50, 101, Button);
        Save(PlatePath, 220, 60, 202, Plate);
        Save(TablePath, 297, 313, 303, Table);
        AssetDatabase.SaveAssets();
    }

    // ---------- pieces ----------

    private static void Button(PixelIconCanvas c)
    {
        var rng = new System.Random(11);
        var slab = Slab(c, rng, 1, 1, 278, 48, 2.5f);
        c.Shape(slab, Grey, 3f, 1f, 1.4f, shadow: false);
        Groove(c, 6, 6, 273, 43);
        Cracks(c, rng, 1, 1, 278, 48, 9, 60, 220);
        foreach (float x in new[] { 24f, 256f })
        {
            Bones(c, x, 25f, 1f);
            Skull(c, x, 23f, 1.55f);
        }
    }

    private static void Plate(PixelIconCanvas c)
    {
        var rng = new System.Random(23);
        var slab = Slab(c, rng, 1, 1, 218, 58, 2f);
        c.Shape(slab, Grey, 3f, 0.82f, 1.4f, shadow: false);
        Groove(c, 5, 5, 214, 54);
        Cracks(c, rng, 1, 1, 218, 58, 7, 10, 170);
        Skull(c, 196f, 27f, 1.6f);
    }

    private static void Table(PixelIconCanvas c)
    {
        var rng = new System.Random(37);
        var slab = Slab(c, rng, 1, 1, 295, 311, 3f);
        c.Shape(slab, Grey, 5f, 0.78f, 1.6f, shadow: false);
        // Dark recess the rows sit in (border 16 px = 32 on screen).
        c.Flat(c.Rect(16, 16, 280, 296), Dark, 2);
        c.Tone(c.Rect(16, 16, 280, 17), -1);
        c.Tone(c.Rect(16, 16, 17, 296), -1);
        Groove(c, 5, 5, 290, 306);
        c.Scratch(15, 15, 281, 15, +1); // lit inner lip
        c.Scratch(15, 15, 15, 297, +1);
        Cracks(c, rng, 1, 1, 295, 311, 22, 0, 0, borderOnly: 15);
        foreach (var p in new[] { V(9, 8), V(287, 8), V(9, 303), V(287, 303) })
            Skull(c, p.x, p.y, 1.05f);
        foreach (float y in new[] { 8f, 303f })
        {
            Bones(c, 148f, y + 1f, 0.55f);
            Skull(c, 148f, y, 1.05f);
        }
    }

    // ---------- helpers ----------

    /// <summary>Rough slab outline: edges jitter inward, a few bigger chips, corners knocked off.</summary>
    private static Mask Slab(PixelIconCanvas c, System.Random rng, float x0, float y0, float x1, float y1, float chip)
    {
        var pts = new List<Vector2>();
        void Edge(Vector2 a, Vector2 b, Vector2 inward)
        {
            float len = Vector2.Distance(a, b);
            int n = Mathf.Max(2, Mathf.RoundToInt(len / 7f));
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)n;
                float d = (float)rng.NextDouble() * 1.2f;
                if (rng.NextDouble() < 0.12)
                    d += chip + (float)rng.NextDouble() * chip; // chip
                pts.Add(Vector2.Lerp(a, b, t) + inward * d);
            }
        }
        float k = chip + 1f; // knocked-off corners
        Edge(V(x0 + k, y0), V(x1 - k, y0), V(0, 1));
        Edge(V(x1, y0 + k), V(x1, y1 - k), V(-1, 0));
        Edge(V(x1 - k, y1), V(x0 + k, y1), V(0, -1));
        Edge(V(x0, y1 - k), V(x0, y0 + k), V(1, 0));
        return c.Poly(pts.ToArray());
    }

    /// <summary>Carved groove inset from the edge: dark line with a lit lip under it.</summary>
    private static void Groove(PixelIconCanvas c, float x0, float y0, float x1, float y1)
    {
        c.Scratch(x0, y0, x1, y0, -2);
        c.Scratch(x0, y0, x0, y1, -2);
        c.Scratch(x0 + 1, y1, x1, y1, -2);
        c.Scratch(x1, y0 + 1, x1, y1, -2);
        c.Scratch(x0 + 1, y0 + 1, x1 - 1, y0 + 1, +1);
        c.Scratch(x0 + 1, y0 + 1, x0 + 1, y1 - 1, +1);
    }

    /// <summary>
    /// Jagged cracks from the edges inward (dark core + chipped highlight), with forks. Cracks that would cross
    /// [quietX0, quietX1] (the text) stay short. borderOnly > 0: cracks stay in a band that wide along the edge.
    /// </summary>
    private static void Cracks(PixelIconCanvas c, System.Random rng, float x0, float y0, float x1, float y1, int count,
                               float quietX0, float quietX1, float borderOnly = 0f)
    {
        float w = x1 - x0, h = y1 - y0;
        for (int k = 0; k < count; k++)
        {
            int side = rng.Next(4);
            float u = (float)rng.NextDouble();
            Vector2 p = side switch
            {
                0 => V(x0 + u * w, y0 + 1),
                1 => V(x1 - 1, y0 + u * h),
                2 => V(x0 + u * w, y1 - 1),
                _ => V(x0 + 1, y0 + u * h),
            };
            Vector2 inward = side switch { 0 => V(0, 1), 1 => V(-1, 0), 2 => V(0, -1), _ => V(1, 0) };
            float reach = borderOnly > 0f ? borderOnly + 2f : Mathf.Min(w, h) * (0.5f + 0.5f * (float)rng.NextDouble());
            bool quiet = p.x > quietX0 - 8 && p.x < quietX1 + 8;
            if (quiet)
                reach *= 0.45f;
            Crack(c, rng, p, inward, reach, borderOnly > 0f ? 2 : 1);
        }
    }

    private static void Crack(PixelIconCanvas c, System.Random rng, Vector2 p, Vector2 dir, float reach, int forks)
    {
        float angle = Mathf.Atan2(dir.y, dir.x);
        float left = reach;
        while (left > 0f)
        {
            angle += ((float)rng.NextDouble() - 0.5f) * 1.3f;
            float step = 3f + (float)rng.NextDouble() * 4f;
            Vector2 q = p + V(Mathf.Cos(angle), Mathf.Sin(angle)) * step;
            c.Scratch(p.x, p.y, q.x, q.y, -5);
            c.Scratch(p.x + 1, p.y + 1, q.x + 1, q.y + 1, +1);
            if (forks > 0 && rng.NextDouble() < 0.18)
            {
                forks--;
                Vector2 fd = V(Mathf.Cos(angle + (rng.NextDouble() < 0.5 ? 0.9f : -0.9f)), Mathf.Sin(angle + 0.9f));
                Crack(c, rng, q, fd, left * 0.4f, 0);
            }
            p = q;
            left -= step;
        }
    }

    /// <summary>Two crossed bones behind a skull.</summary>
    private static void Bones(PixelIconCanvas c, float cx, float cy, float s)
    {
        foreach (float d in new[] { -1f, 1f })
        {
            Vector2 a = V(cx - 13 * s * d, cy - 13 * s), b = V(cx + 13 * s * d, cy + 13 * s);
            c.Shape(c.Capsule(a.x, a.y, b.x, b.y, 2f * s), Bone, 2f, 0.85f);
            c.Shape(c.Circle(a.x, a.y, 2.8f * s).Union(c.Circle(a.x + 2.5f * s * d, a.y + 1.5f * s, 2.4f * s)), Bone, 2f, 0.9f);
            c.Shape(c.Circle(b.x, b.y, 2.8f * s).Union(c.Circle(b.x - 2.5f * s * d, b.y - 1.5f * s, 2.4f * s)), Bone, 2f, 0.9f);
        }
    }

    /// <summary>Small grim skull: cranium + jaw, dark sockets with an ember glint, nose hole, teeth, a crack.</summary>
    private static void Skull(PixelIconCanvas c, float cx, float cy, float s)
    {
        var cranium = c.Ellipse(cx, cy - 1.5f * s, 7.2f * s, 6.8f * s);
        var jaw = c.Poly(cx - 4.6f * s, cy + 2.5f * s, cx + 4.6f * s, cy + 2.5f * s, cx + 3.4f * s, cy + 8f * s, cx - 3.4f * s, cy + 8f * s);
        c.Shape(cranium.Union(jaw), Bone, 3f * s, 0.95f);
        foreach (float d in new[] { -1f, 1f })
        {
            c.Flat(c.Ellipse(cx + 2.9f * d * s, cy - 0.6f * s, 2.1f * s, 2.3f * s, -12f * d), Dark, 0);
            c.Dot(Mathf.RoundToInt(cx + 2.9f * d * s), Mathf.RoundToInt(cy - 0.4f * s), HellFire, 3);
        }
        c.Flat(c.Poly(cx, cy + 1.8f * s, cx - 1.2f * s, cy + 3.8f * s, cx + 1.2f * s, cy + 3.8f * s), Dark, 0);
        for (int k = -2; k <= 2; k++)
            c.Scratch(cx + k * 1.4f * s, cy + 5.2f * s, cx + k * 1.4f * s, cy + 7.6f * s, -3);
        c.Scratch(cx - 6f * s, cy + 5.2f * s, cx + 6f * s, cy + 5.2f * s, -2);
        c.Scratch(cx + 1.5f * s, cy - 8f * s, cx + 3.5f * s, cy - 4f * s, -3);
        c.Scratch(cx + 3.5f * s, cy - 4f * s, cx + 2.5f * s, cy - 2.6f * s, -3);
    }

    // ---------- io ----------

    private static void Save(string path, int w, int h, int seed, System.Action<PixelIconCanvas> draw)
    {
        var c = new PixelIconCanvas(w, h, seed);
        draw(c);
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.SetPixels(c.ToTexturePixels());
        tex.Apply();
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(path);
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
}
