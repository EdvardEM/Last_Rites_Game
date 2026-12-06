using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using static PixelIconCanvas;

/// <summary>
/// Bakes the 128 x 128 grim pixel-art icons for every weapon, relic and artifact (PixelIconCanvas: lit shapes,
/// dark palette ramps, dithering, outlines), plus the white inner glow ring of the HUD slots (tinted by rarity in
/// the HUD). The slot frames themselves come from GothicUiGenerator.BakeSlotFrames (lit iron + brass, like the
/// health bar; user 2026-12-06).
/// Icons go to Art/UI/Icons/{Weapons,Relics,Artifacts}/Icon_&lt;asset name&gt;.png and are assigned to the
/// matching WeaponData / RelicData / ArtifactData.icon. Rewritten on every bake (pure code, no hand edits).
/// Menu: Tools/Survivors/Bake Item Icons.
/// </summary>
public static class ItemIconGenerator
{
    public const string Root = "Assets/_Project/Art/UI/Icons";
    public const string FrameWeaponPath = Root + "/Frames/T_SlotFrame_Weapon.png";
    public const string FrameArtifactPath = Root + "/Frames/T_SlotFrame_Artifact.png";
    public const string FrameGlowPath = Root + "/Frames/T_SlotFrame_Glow.png";
    public const string IconBackingPath = Root + "/Frames/T_IconBacking.png";
    public const string IconShadowPath = Root + "/Frames/T_IconShadow.png";
    private const int Size = 128;

    private static Vector2 V(float x, float y) => new(x, y);

    /// <summary>Asset name -> drawing.</summary>
    private static readonly Dictionary<string, Action<PixelIconCanvas>> Weapons = new()
    {
        { "Scythe", Scythe }, { "Crossbow", Crossbow }, { "StainedGlassShards", GlassShards }, { "CenserBomb", CenserBomb },
        { "CandleWisps", CandleWisps }, { "BloodChalice", BloodChalice }, { "UnholyPentagram", Pentagram }, { "CursedGrimoire", CursedGrimoire },
    };
    private static readonly Dictionary<string, Action<PixelIconCanvas>> Relics = new()
    {
        { "MulticastMadness", Multicast }, { "GrimoireOfForbiddenKnowledge", ForbiddenGrimoire }, { "UnlimitedPotential", SoulFlask },
        { "EnhancedWeaponry", CrossedBlades }, { "BootsOfSwiftness", WingedBoot }, { "MarkOfTheAbyss", AbyssEye }, { "LuckyDevil", DevilDice },
        { "VitalitysEmbrace", EmbracedHeart }, { "GildedFortune", GildedPurse },
    };
    private static readonly Dictionary<string, Action<PixelIconCanvas>> Artifacts = new()
    {
        { "ArtifactOfRuin", Ruin }, { "ArtifactOfKnowledge", Knowledge }, { "ArtifactOfExpansion", Expansion }, { "ArtifactOfAgility", Agility },
        { "ArtifactOfVitality", Vitality }, { "ArtifactOfCreation", Creation }, { "ArtifactOfSlaying", Slaying }, { "ArtifactOfHaste", Haste },
        { "ArtifactOfForce", Force }, { "ArtifactOfEternity", Eternity },
    };

    [MenuItem("Tools/Survivors/Bake Item Icons")]
    public static void BakeAll()
    {
        Bake<WeaponData>("Assets/_Project/ScriptableObjects/Weapons", "Weapons", Weapons, (d, s) => d.icon = s);
        Bake<RelicData>("Assets/_Project/ScriptableObjects/Relics", "Relics", Relics, (d, s) => d.icon = s);
        Bake<ArtifactData>("Assets/_Project/ScriptableObjects/Artifacts", "Artifacts", Artifacts, (d, s) => d.icon = s);
        BakeCharacters();
        BakeFrames();
        AssetDatabase.SaveAssets();
        Debug.Log("Item icons baked: " + Root);
    }

    private static void Bake<T>(string dataFolder, string sub, Dictionary<string, Action<PixelIconCanvas>> draws, Action<T, Sprite> assign)
        where T : ScriptableObject
    {
        string folder = $"{Root}/{sub}";
        EnsureFolders(folder);
        foreach (var kv in draws)
        {
            string path = $"{folder}/Icon_{kv.Key}.png";
            int seed = 17;
            foreach (char ch in kv.Key)
                seed = (seed * 31 + ch) & 0xffff; // stable across runs (string.GetHashCode is not)
            var c = new PixelIconCanvas(Size, Size, seed);
            kv.Value(c);
            Write(path, c.ToTexturePixels(), Size, Size);
            Sprite sprite = ImportSprite(path, true);
            var data = AssetDatabase.LoadAssetAtPath<T>($"{dataFolder}/{kv.Key}.asset");
            if (data == null)
            {
                Debug.LogWarning($"Item icons: no {typeof(T).Name} at {dataFolder}/{kv.Key}.asset");
                continue;
            }
            assign(data, sprite);
            EditorUtility.SetDirty(data);
        }
    }

    public const string ReaperIconPath = Root + "/Characters/Icon_Reaper.png";

    /// <summary>Playable characters (character select screen). No data asset yet: just the sprite.</summary>
    public static void BakeCharacters()
    {
        EnsureFolders(Root + "/Characters");
        var c = new PixelIconCanvas(Size, Size, 4242);
        Reaper(c);
        Write(ReaperIconPath, c.ToTexturePixels(), Size, Size);
        ImportSprite(ReaperIconPath, true);
    }

    public static void EnsureFolders(string folder)
    {
        string[] parts = folder.Split('/');
        string cur = parts[0];
        for (int i = 1; i < parts.Length; i++)
        {
            string next = cur + "/" + parts[i];
            if (!AssetDatabase.IsValidFolder(next))
                AssetDatabase.CreateFolder(cur, parts[i]);
            cur = next;
        }
    }

    private static void Write(string path, Color[] px, int w, int h)
    {
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.SetPixels(px);
        tex.Apply();
        File.WriteAllBytes(path, tex.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(tex);
    }

    /// <summary>Sprite import: point filter, uncompressed, alpha. Icons get mips so a 64 px HUD slot stays clean.</summary>
    private static Sprite ImportSprite(string path, bool mips, Vector4 border = default)
    {
        AssetDatabase.ImportAsset(path);
        var imp = (TextureImporter)AssetImporter.GetAtPath(path);
        imp.textureType = TextureImporterType.Sprite;
        imp.spriteImportMode = SpriteImportMode.Single;
        imp.alphaIsTransparency = true;
        imp.filterMode = FilterMode.Point;
        imp.mipmapEnabled = mips;
        imp.wrapMode = TextureWrapMode.Clamp;
        imp.textureCompression = TextureImporterCompression.Uncompressed;
        imp.spriteBorder = border;
        imp.spritePixelsPerUnit = 100f;
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    // ======================================================================================
    // Weapons
    // ======================================================================================

    private static void Scythe(PixelIconCanvas c)
    {
        c.Glow(46, 30, 46, 30, new Color(0.45f, 0.02f, 0.04f), 0.55f);
        // Shaft (bottom-left to top-right) with leather wraps, iron pommel.
        c.Shape(c.Capsule(30, 118, 94, 14, 4.6f, 4f), Wood, 4f);
        c.Scratch(29, 112, 90, 18, -1);
        foreach (float t in new[] { 0.5f, 0.72f })
        {
            Vector2 a = Vector2.Lerp(V(30, 118), V(94, 14), t), b = Vector2.Lerp(V(30, 118), V(94, 14), t + 0.08f);
            c.Shape(c.Capsule(a.x, a.y, b.x, b.y, 5.6f), Leather, 3f);
            for (int k = 1; k < 4; k++)
            {
                Vector2 m = Vector2.Lerp(a, b, k / 4f);
                c.Scratch(m.x - 5, m.y - 3, m.x + 4, m.y + 3, -2);
            }
        }
        c.Shape(c.Circle(28, 120, 6.5f), Iron, 5f);
        // Blade: long hooked crescent sweeping left, blood on the edge.
        var blade = c.Between(V(97, 10), V(58, -6), V(8, 34), V(91, 26), V(56, 12));
        c.Shape(blade, Steel, 3f, 0.95f);
        for (int i = 0; i < 24; i++) // bright cutting edge along the inner curve
        {
            Vector2 p = Bez(V(91, 26), V(56, 12), V(8, 34), i / 24f), q = Bez(V(91, 26), V(56, 12), V(8, 34), (i + 1) / 24f);
            c.Scratch(p.x, p.y - 1, q.x, q.y - 1, +3);
        }
        c.Shape(c.Poly(60, 14, 74, 14, 82, 22, 70, 22, 58, 21), Blood, 2f);
        c.Shape(c.Capsule(42, 22, 41, 32, 2.2f, 1.2f), Blood, 1.5f);
        c.Shape(c.Capsule(62, 20, 63, 34, 2.4f, 1.4f), Blood, 1.5f);
        c.Shape(c.Circle(63, 37, 2f), Blood, 1.5f);
        // Iron collar where the blade meets the shaft.
        c.Shape(c.Capsule(86, 24, 98, 10, 7f, 6f), Iron, 3f);
        c.Shape(c.Circle(92, 17, 2.6f), Gold, 2f);
    }

    private static void Crossbow(PixelIconCanvas c)
    {
        // Stock pointing up-right.
        c.Shape(c.Poly(14, 112, 30, 98, 82, 44, 90, 52, 40, 108, 24, 122), Wood, 5f);
        c.Scratch(22, 112, 82, 50, -1);
        c.Shape(c.Capsule(42, 94, 48, 104, 3f), Iron, 2f); // trigger
        // Prod (bow limbs) across the front, bowed forward.
        c.Shape(c.Curve(V(46, 20), V(100, 18), V(110, 76), 4.5f, 2.5f), Iron, 3f);
        c.Shape(c.Curve(V(46, 20), V(56, 16), V(64, 14), 3.2f, 2f), Iron, 3f);
        // String to the latch.
        c.Line(45, 21, 60, 66, Bone, 2);
        c.Line(110, 76, 63, 69, Bone, 2);
        // Loaded bolt: shaft, iron head, red fletching.
        c.Shape(c.Capsule(58, 72, 104, 24, 2.4f), Wood, 2f);
        c.Shape(c.Poly(100, 22, 116, 10, 108, 30), Steel, 2f);
        c.Shape(c.Poly(56, 76, 50, 70, 58, 64, 62, 70), Blood, 2f);
        // Iron fittings + latch.
        c.Shape(c.Capsule(76, 46, 86, 56, 6f), Iron, 3f);
        c.Shape(c.Circle(62, 68, 4f), Iron, 3f);
        foreach (var p in new[] { V(34, 104), V(56, 82), V(81, 51) })
            c.Shape(c.Circle(p.x, p.y, 2f), Gold, 1.5f, shadow: false);
    }

    private static void GlassShards(PixelIconCanvas c)
    {
        c.Glow(48, 50, 40, 46, new Color(0.6f, 0.05f, 0.1f), 0.5f);
        c.Glow(88, 66, 34, 40, new Color(0.1f, 0.35f, 0.8f), 0.5f);
        void Shard(Mask m, Ramp r, float sx0, float sy0, float sx1, float sy1, float[] leads)
        {
            c.Shape(m, r, 2.5f, 1.05f, 1.2f);
            c.Scratch(sx0, sy0, sx1, sy1, +3);
            c.Scratch(sx0 + 2, sy0, sx1 + 2, sy1, +2);
            for (int i = 0; i + 3 < leads.Length; i += 4)
                c.Scratch(leads[i], leads[i + 1], leads[i + 2], leads[i + 3], -6);
        }
        Shard(c.Poly(30, 18, 62, 8, 72, 46, 50, 94, 24, 62), GlassRed, 36, 24, 50, 70, new float[] { 30, 40, 70, 30, 40, 80, 66, 56 });
        Shard(c.Poly(72, 38, 106, 28, 116, 70, 86, 104, 66, 76), GlassAzure, 80, 42, 92, 84, new float[] { 72, 60, 112, 50, 78, 86, 110, 80 });
        Shard(c.Poly(30, 94, 60, 86, 68, 116, 38, 122), GlassViolet, 36, 96, 46, 116, new float[] { 34, 108, 64, 100 });
        c.Sparks(16, 6, 120, 122, 14, Soul, 3);
    }

    private static void CenserBomb(PixelIconCanvas c)
    {
        c.Glow(64, 28, 50, 30, new Color(0.25f, 0.2f, 0.28f), 0.7f); // smoke
        c.Glow(64, 70, 46, 40, new Color(0.7f, 0.18f, 0.03f), 0.45f);
        // Chain links up to the top.
        for (int i = 0; i < 5; i++)
        {
            float y = 4 + i * 6.4f;
            if (i % 2 == 0) c.Shape(c.Ring(64, y + 3, 3f, 4f, 1.6f), Iron, 1.5f);
            else c.Shape(c.Rect(63, y, 65, y + 6), Iron, 1f);
        }
        // Lid dome + finial cross.
        c.Shape(c.Ellipse(64, 50, 28, 20).Intersect(c.Rect(0, 0, 128, 52)), Gold, 9f, 0.9f);
        c.Shape(c.Rect(62, 26, 66, 36), Gold, 1.5f);
        c.Shape(c.Rect(58, 29, 70, 32), Gold, 1.5f);
        // Bowl (sphere) with an iron band, pierced holes glowing with fire, glowing cracks.
        c.Shape(c.Ellipse(64, 72, 34, 28).Minus(c.Rect(0, 0, 128, 52)), Gold, 12f, 0.85f);
        c.Shape(c.Ellipse(64, 54, 34, 5), Iron, 2f);
        foreach (var p in new[] { V(44, 66), V(58, 70), V(72, 70), V(86, 66), V(50, 82), V(64, 86), V(78, 82) })
        {
            c.Flat(c.Ellipse(p.x, p.y, 3.4f, 4.2f), Flame, 0);
            c.Shape(c.Ellipse(p.x, p.y + 0.6f, 2f, 2.4f), Flame, 2f);
        }
        c.Scratch(40, 76, 48, 90, -3);
        c.Scratch(84, 74, 90, 86, -3);
        c.Shape(c.Ellipse(64, 101, 15, 5), Iron, 2f);
        c.Sparks(30, 8, 100, 48, 12, Flame, 5);
    }

    private static void CandleWisps(PixelIconCanvas c)
    {
        c.Glow(62, 40, 54, 40, new Color(0.15f, 0.45f, 0.85f), 0.45f);
        c.Glow(64, 112, 52, 14, new Color(0.15f, 0.1f, 0.08f), 0.8f); // wax puddle shadow
        void Candle(float x, float top, float bottom, float r, int seed)
        {
            c.Shape(c.Capsule(x, top, x, bottom, r, r + 1f), Wax, r * 0.8f);
            var rng = new System.Random(seed);
            for (int k = 0; k < 3; k++) // wax drips down the side
            {
                float dx = (float)(rng.NextDouble() * 2 - 1) * (r - 2);
                float len = 6 + (float)rng.NextDouble() * (bottom - top) * 0.45f;
                c.Shape(c.Capsule(x + dx, top + 2, x + dx, top + 2 + len, 2.2f, 1.6f), Wax, 1.8f, shadow: false);
            }
            c.Line(x, top - 6, x, top + 1, Iron, 0); // wick
            // Soul flame: azure teardrop with a hot core.
            c.Shape(c.Between(V(x - 6, top - 6), V(x - 6, top - 14), V(x + 1, top - 26), V(x + 6, top - 6), V(x + 6, top - 16)), Soul, 4f);
            c.Shape(c.Ellipse(x, top - 9, 2.5f, 4f), Flame, 2f, shadow: false);
        }
        c.Shape(c.Ellipse(64, 112, 46, 9), Wax, 4f, 0.8f);
        Candle(38, 72, 110, 9, 1);
        Candle(66, 54, 112, 11, 2);
        Candle(94, 80, 110, 8, 3);
        // Wisps drifting up.
        foreach (var (x, y, s) in new[] { (26f, 30f, 1f), (104f, 36f, 0.8f), (82f, 14f, 0.6f) })
            c.Shape(c.Between(V(x - 5 * s, y + 4 * s), V(x - 6 * s, y - 4 * s), V(x + 3 * s, y - 14 * s), V(x + 5 * s, y + 4 * s), V(x + 6 * s, y - 6 * s)), Soul, 4f * s, shadow: false);
        c.Sparks(14, 6, 114, 60, 10, Soul, 7);
    }

    private static void BloodChalice(PixelIconCanvas c)
    {
        c.Glow(64, 40, 50, 36, new Color(0.5f, 0.02f, 0.05f), 0.5f);
        c.Shape(c.Ellipse(64, 112, 40, 9), Blood, 3f, 0.8f); // pool
        // Base, stem, knot.
        c.Shape(c.Poly(38, 112, 50, 100, 78, 100, 90, 112), Gold, 4f);
        c.Shape(c.Ellipse(64, 112, 27, 6), Gold, 4f);
        c.Shape(c.Capsule(64, 70, 64, 100, 5f, 6.5f), Gold, 5f);
        c.Shape(c.Ellipse(64, 84, 10, 6), Gold, 5f);
        c.Shape(c.Circle(64, 84, 2.6f), GlassRed, 2f, shadow: false);
        // Bowl.
        c.Shape(c.Poly(26, 30, 102, 30, 94, 54, 78, 70, 50, 70, 34, 54), Gold, 10f);
        c.Shape(c.Ellipse(64, 30, 38, 9), Gold, 3f);
        foreach (var p in new[] { V(46, 46), V(64, 50), V(82, 46) })
            c.Shape(c.Circle(p.x, p.y, 3.4f), GlassRed, 2.5f);
        c.Scratch(32, 38, 96, 38, -2);
        // Blood brim + overflow.
        c.Shape(c.Ellipse(64, 30, 33, 6.5f), Blood, 3f, 1.1f);
        c.Scratch(44, 28, 70, 26, +2);
        c.Shape(c.Capsule(34, 32, 30, 50, 3.4f, 2.2f), Blood, 2f);
        c.Shape(c.Circle(30, 53, 2.6f), Blood, 2f);
        c.Shape(c.Capsule(92, 34, 90, 62, 3.2f, 2f), Blood, 2f);
        c.Shape(c.Capsule(70, 70, 69, 98, 2.4f, 2.8f), Blood, 2f);
        c.Shape(c.Capsule(58, 34, 56, 44, 2.4f, 1.6f), Blood, 2f);
    }

    private static void Pentagram(PixelIconCanvas c)
    {
        c.Glow(64, 66, 62, 48, new Color(0.7f, 0.03f, 0.03f), 0.6f);
        const float cx = 64, cy = 68, rx = 52, ry = 38;
        c.Shape(c.Ellipse(cx, cy, rx + 6, ry + 6), Stone, 8f, 0.85f, 1.4f);
        for (int k = 0; k < 7; k++) // cracks
        {
            float a = k * 51f * Mathf.Deg2Rad;
            c.Scratch(cx + Mathf.Cos(a) * 10, cy + Mathf.Sin(a) * 8, cx + Mathf.Cos(a + 0.3f) * rx, cy + Mathf.Sin(a + 0.3f) * ry, -2);
        }
        c.Shape(c.Ring(cx, cy, rx - 2, ry - 2, 3f), Rune, 2f, shadow: false);
        c.Shape(c.Ring(cx, cy, rx - 8, ry - 8, 1.6f), Rune, 1f, shadow: false);
        // Inverted star: points down.
        var pts = new Vector2[5];
        for (int i = 0; i < 5; i++)
        {
            float a = (90f + i * 72f) * Mathf.Deg2Rad;
            pts[i] = V(cx + Mathf.Cos(a) * (rx - 4), cy + Mathf.Sin(a) * (ry - 4));
        }
        for (int i = 0; i < 5; i++)
        {
            Vector2 a = pts[i], b = pts[(i + 2) % 5];
            c.Shape(c.Capsule(a.x, a.y, b.x, b.y, 1.7f), Rune, 1.5f, shadow: false);
        }
        var rng = new System.Random(5);
        for (int k = 0; k < 14; k++) // runes between the rings
        {
            float a = k / 14f * Mathf.PI * 2f;
            float x = cx + Mathf.Cos(a) * (rx - 5), y = cy + Mathf.Sin(a) * (ry - 5);
            c.Line(x - 1, y - 1, x + 1 + rng.Next(2), y + 1, Rune, 4);
        }
        // Two black candles on the upper points.
        foreach (var p in new[] { pts[1], pts[4] })
        {
            c.Shape(c.Capsule(p.x, p.y - 14, p.x, p.y, 4f), BlackWax, 3f);
            c.Shape(c.Between(V(p.x - 3, p.y - 15), V(p.x - 3, p.y - 20), V(p.x, p.y - 26), V(p.x + 3, p.y - 15), V(p.x + 3, p.y - 21)), Flame, 3f, shadow: false);
        }
    }

    private static void CursedGrimoire(PixelIconCanvas c)
    {
        c.Glow(66, 66, 56, 56, new Color(0.45f, 0.02f, 0.05f), 0.45f);
        // Page block (right + bottom edges) under the cover.
        c.Shape(c.Poly(94, 18, 106, 26, 118, 104, 108, 98), Parchment, 2f);
        c.Shape(c.Poly(34, 110, 108, 98, 118, 104, 42, 118), Parchment, 2f);
        for (int k = 0; k < 4; k++)
        {
            c.Scratch(98 + k * 2.5f, 24 + k, 110 + k * 2, 100, -2);
            c.Scratch(40, 113 + k * 1.2f, 112, 101 + k * 1.2f, -2);
        }
        // Cover + spine.
        c.Shape(c.Poly(20, 24, 96, 14, 108, 98, 32, 112), DarkLeather, 6f, 1f, 1.2f);
        c.Shape(c.Capsule(22, 26, 32, 110, 5f), DarkLeather, 4f, 0.8f);
        // Iron corners.
        c.Shape(c.Poly(20, 24, 36, 22, 22, 40), Iron, 2f);
        c.Shape(c.Poly(96, 14, 98, 30, 82, 16), Iron, 2f);
        c.Shape(c.Poly(108, 98, 92, 100, 106, 84), Iron, 2f);
        c.Shape(c.Poly(32, 112, 30, 96, 46, 110), Iron, 2f);
        // Eye on the cover.
        c.Shape(c.Ellipse(64, 58, 20, 11, -8f), Bone, 6f);
        c.Shape(c.Circle(64, 58, 8f), Rune, 4f, shadow: false);
        c.Flat(c.Ellipse(64, 58, 1.6f, 6.5f), Abyss, 0);
        c.Scratch(46, 62, 40, 70, -3);
        c.Scratch(82, 54, 90, 46, -3);
        // Chains across + padlock.
        foreach (var (x0, y0, x1, y1) in new[] { (24f, 40f, 104f, 86f), (100f, 24f, 34f, 98f) })
            for (int i = 0; i <= 10; i++)
            {
                Vector2 p = Vector2.Lerp(V(x0, y0), V(x1, y1), i / 10f);
                c.Shape(i % 2 == 0 ? c.Ring(p.x, p.y, 3.6f, 2.6f, 1.5f) : c.Ellipse(p.x, p.y, 2.2f, 3.4f), Iron, 1.2f);
            }
        c.Shape(c.Ring(66, 84, 6f, 6f, 2f).Intersect(c.Rect(0, 0, 128, 86)), Iron, 1.5f);
        c.Shape(c.Rect(57, 86, 75, 102), Iron, 3f);
        c.Flat(c.Rect(65, 91, 67, 96), Abyss, 0);
        c.Sparks(40, 30, 92, 80, 6, Rune, 9);
    }

    // ======================================================================================
    // Relics
    // ======================================================================================

    private static void Multicast(PixelIconCanvas c)
    {
        c.Glow(64, 52, 56, 50, new Color(0.35f, 0.1f, 0.6f), 0.5f);
        // Ghost echo of the orb (dithered), up-right.
        c.Shape(c.Ring(84, 34, 24, 24, 3f), GlassViolet, 2f, 1.5f, shadow: false);
        c.Shape(c.Circle(84, 34, 21).Checker(), GlassViolet, 14f, 1.6f, shadow: false);
        // Claw stand.
        c.Shape(c.Poly(48, 118, 80, 118, 72, 104, 56, 104), Iron, 4f);
        c.Shape(c.Capsule(64, 104, 64, 86, 5f), Iron, 3f);
        // Orb.
        c.Shape(c.Circle(58, 60, 28), GlassViolet, 22f, 1.05f, 1.2f);
        c.Shape(c.Ellipse(48, 48, 7, 4, -35f), GlassViolet, 3f, 1.5f, shadow: false);
        // Two smaller spell sparks circling inside: the double cast.
        c.Shape(c.Circle(54, 64, 6f), Rune, 4f, shadow: false);
        c.Shape(c.Circle(68, 56, 4.5f), Rune, 3f, shadow: false);
        // Claws gripping the orb.
        foreach (var (a, b, d) in new[] { (V(46, 98), V(32, 80), V(36, 64)), (V(64, 96), V(64, 90), V(58, 86)), (V(82, 98), V(92, 82), V(86, 68)) })
            c.Shape(c.Curve(a, b, d, 4f, 1.4f), Iron, 2.5f);
        c.Sparks(70, 6, 120, 70, 10, Soul, 11);
    }

    private static void ForbiddenGrimoire(PixelIconCanvas c)
    {
        c.Glow(64, 36, 50, 34, new Color(0.35f, 0.12f, 0.75f), 0.65f);
        // Open book: cover, two fanned pages.
        c.Shape(c.Poly(8, 82, 62, 98, 66, 98, 120, 82, 116, 104, 64, 120, 12, 104), DarkLeather, 4f);
        c.Shape(c.Poly(14, 74, 62, 88, 62, 110, 18, 96), Parchment, 6f, 1f, 1.1f);
        c.Shape(c.Poly(66, 88, 114, 74, 110, 96, 66, 110), Parchment, 6f, 1f, 1.1f);
        for (int k = 0; k < 5; k++) // text lines
        {
            c.Scratch(22, 80 + k * 4, 56, 90 + k * 4, -2);
            c.Scratch(72, 90 + k * 4, 106, 80 + k * 4, -2);
        }
        // Blood seeping from the gutter.
        c.Shape(c.Capsule(64, 104, 63, 122, 2.6f, 1.8f), Blood, 2f);
        c.Shape(c.Poly(54, 92, 74, 92, 70, 100, 58, 100), Blood, 2f);
        // Sigil rising from the pages: violet eye in a ring, with glyph lines.
        c.Shape(c.Ring(64, 40, 22, 22, 2.4f), GlassViolet, 2f, 1.6f, shadow: false);
        c.Shape(c.Ellipse(64, 40, 12, 7), Bone, 4f, shadow: false);
        c.Shape(c.Circle(64, 40, 5f), Rune, 3f, shadow: false);
        c.Flat(c.Ellipse(64, 40, 1.2f, 4f), Abyss, 0);
        for (int k = 0; k < 8; k++)
        {
            float a = k / 8f * Mathf.PI * 2f;
            c.Line(64 + Mathf.Cos(a) * 26, 40 + Mathf.Sin(a) * 26, 64 + Mathf.Cos(a) * 31, 40 + Mathf.Sin(a) * 31, GlassViolet, 5);
        }
        c.Shape(c.Curve(V(52, 86), V(40, 70), V(50, 58), 2f, 1f), GlassViolet, 2f, 1.4f, shadow: false);
        c.Shape(c.Curve(V(76, 86), V(90, 72), V(80, 58), 2f, 1f), GlassViolet, 2f, 1.4f, shadow: false);
        c.Sparks(20, 6, 108, 70, 12, Soul, 13);
    }

    private static void SoulFlask(PixelIconCanvas c)
    {
        c.Glow(64, 74, 50, 46, new Color(0.15f, 0.5f, 0.95f), 0.55f);
        // Flask glass, souls inside, neck, cork + wax seal.
        c.Shape(c.Circle(64, 80, 36), GlassAzure, 26f, 0.55f, 0.8f);
        c.Shape(c.Ellipse(64, 86, 30, 26).Intersect(c.Rect(0, 74, 128, 128)), Soul, 14f, shadow: false);
        foreach (var (x, y, s) in new[] { (52f, 92f, 1f), (74f, 84f, 0.8f), (62f, 104f, 0.7f) })
            c.Shape(c.Between(V(x - 5 * s, y + 4 * s), V(x - 6 * s, y - 4 * s), V(x + 2 * s, y - 14 * s), V(x + 5 * s, y + 4 * s), V(x + 6 * s, y - 6 * s)), Soul, 3f, 1f, shadow: false);
        c.Tone(c.Ellipse(64, 78, 30, 4), -2); // liquid surface line
        c.Shape(c.Ellipse(48, 66, 6, 10, 30f), GlassAzure, 3f, 1.8f, shadow: false); // glint
        c.Shape(c.Rect(54, 22, 74, 50), GlassAzure, 4f, 0.6f);
        c.Shape(c.Ellipse(64, 50, 12, 3.5f), GlassAzure, 2f, 0.8f, shadow: false);
        c.Shape(c.Rect(52, 10, 76, 24), Wood, 3f);
        c.Shape(c.Ellipse(64, 22, 16, 6).Union(c.Capsule(56, 24, 54, 34, 3f, 2f)), Blood, 3f);
        c.Shape(c.Circle(64, 23, 4f), Blood, 2f, 1.3f, shadow: false);
        c.Sparks(24, 30, 104, 120, 12, Soul, 15);
    }

    private static void CrossedBlades(PixelIconCanvas c)
    {
        c.Glow(64, 56, 54, 50, new Color(0.5f, 0.03f, 0.05f), 0.45f);
        void Blade(Vector2 hilt, Vector2 tip, float w, Ramp guard)
        {
            Vector2 d = (tip - hilt).normalized, n = new(-d.y, d.x);
            Vector2 baseL = hilt + d * 8 - n * w, baseR = hilt + d * 8 + n * w;
            c.Shape(c.Poly(baseL.x, baseL.y, tip.x, tip.y, baseR.x, baseR.y), Steel, 2.5f);
            Vector2 mid = hilt + d * 8;
            c.Scratch(mid.x, mid.y, tip.x - d.x * 4, tip.y - d.y * 4, -2); // fuller
            c.Scratch(mid.x + n.x * (w - 1), mid.y + n.y * (w - 1), tip.x, tip.y, +2);
            Vector2 gA = hilt + d * 7 - n * (w + 8), gB = hilt + d * 7 + n * (w + 8);
            c.Shape(c.Capsule(gA.x, gA.y, gB.x, gB.y, 3f), guard, 2f);
            Vector2 pommel = hilt - d * 12;
            c.Shape(c.Capsule(hilt.x + d.x * 5, hilt.y + d.y * 5, pommel.x, pommel.y, 3f), Leather, 2f);
            c.Shape(c.Circle(pommel.x, pommel.y, 4.4f), guard, 3f);
        }
        Blade(V(28, 108), V(96, 10), 6f, Gold);
        Blade(V(100, 108), V(32, 10), 6f, Iron);
        Blade(V(64, 116), V(64, 6), 7f, Gold);
        c.Scratch(60, 30, 68, 30, -3);
        c.Shape(c.Poly(58, 46, 70, 46, 64, 56), Blood, 1.5f, shadow: false);
        c.Sparks(14, 8, 114, 60, 8, HellFire, 17);
    }

    private static void WingedBoot(PixelIconCanvas c)
    {
        // Speed streaks behind (left).
        for (int k = 0; k < 4; k++)
            c.Line(6, 60 + k * 10, 26 + k * 4, 60 + k * 10, Iron, 3 - (k & 1));
        // Bat wing from the heel.
        c.Shape(c.Poly(34, 54, 16, 16, 34, 30, 44, 18, 54, 36, 62, 30, 58, 58), Membrane, 3f, 1.1f, 1f);
        c.Shape(c.Curve(V(52, 56), V(36, 34), V(16, 16), 2.2f, 1f), Iron, 1.5f);
        c.Shape(c.Curve(V(54, 56), V(48, 30), V(44, 18), 2f, 1f), Iron, 1.5f);
        c.Shape(c.Curve(V(56, 56), V(60, 40), V(62, 30), 1.8f, 1f), Iron, 1.5f);
        // Boot: shaft + foot pointing right, folded cuff, sole, buckles, spur.
        c.Shape(c.Poly(42, 26, 74, 24, 76, 76, 108, 86, 116, 100, 112, 108, 40, 108, 44, 72), Leather, 7f);
        c.Shape(c.Poly(38, 20, 78, 18, 80, 34, 40, 36), DarkLeather, 4f);
        c.Shape(c.Rect(38, 106, 114, 114), Iron, 2f);
        c.Shape(c.Poly(30, 104, 40, 104, 40, 114, 32, 114), Iron, 2f);
        foreach (float y in new[] { 48f, 64f })
        {
            c.Shape(c.Rect(42, y, 76, y + 4), DarkLeather, 1.5f);
            c.Shape(c.Rect(60, y - 1, 66, y + 5), Gold, 1.5f);
        }
        c.Shape(c.Capsule(38, 98, 24, 102, 1.8f), Iron, 1f);
        c.Shape(c.Circle(22, 102, 4f), Iron, 2f);
        c.Scratch(80, 82, 106, 92, -2);
    }

    private static void AbyssEye(PixelIconCanvas c)
    {
        c.Glow(64, 64, 62, 62, new Color(0.3f, 0.05f, 0.45f), 0.55f);
        // Abyss vortex: swirl arms around the eye.
        c.Shape(c.Circle(64, 64, 50), Abyss, 30f, 1f, 1.4f);
        for (int arm = 0; arm < 5; arm++)
            for (int i = 0; i < 40; i++)
            {
                float t = i / 40f;
                float a = arm * 72f * Mathf.Deg2Rad + t * 4.2f;
                float r = 12 + t * 38;
                float a2 = a + 0.1f, r2 = r + 1;
                c.Scratch(64 + Mathf.Cos(a) * r, 64 + Mathf.Sin(a) * r, 64 + Mathf.Cos(a2) * r2, 64 + Mathf.Sin(a2) * r2, t < 0.5f ? 3 : 2);
            }
        // Tendrils reaching out.
        foreach (var (a, b, d) in new[] { (V(40, 86), V(20, 102), V(10, 120)), (V(88, 88), V(104, 108), V(118, 112)), (V(44, 40), V(22, 26), V(14, 8)) })
            c.Shape(c.Curve(a, b, d, 4f, 1f), Abyss, 2.5f, 1.4f);
        // The eye: blood-red sclera, hellfire iris, slit pupil, lids.
        c.Shape(c.Between(V(30, 64), V(64, 30), V(98, 64), V(30, 64), V(64, 98)), Flesh, 10f);
        c.Shape(c.Circle(64, 64, 15f), HellFire, 9f, shadow: false);
        c.Flat(c.Ellipse(64, 64, 3f, 13f), Abyss, 0);
        c.Shape(c.Ellipse(58, 56, 3, 2), Bone, 1f, 1.6f, shadow: false);
        c.Scratch(36, 60, 50, 52, -3);
        c.Scratch(92, 70, 80, 78, -3);
        c.Sparks(8, 8, 120, 120, 14, GlassViolet, 19);
    }

    private static void DevilDice(PixelIconCanvas c)
    {
        c.Glow(64, 70, 56, 46, new Color(0.5f, 0.04f, 0.04f), 0.4f);
        // Isometric bone die: top / left / right faces with their own light, red pips.
        void Die(float cx, float cy, float s, int topPips, int leftPips, int rightPips, bool horns)
        {
            Vector2 t = V(cx, cy - s), l = V(cx - s, cy - s * 0.5f), r = V(cx + s, cy - s * 0.5f), m = V(cx, cy);
            Vector2 bl = V(cx - s, cy + s * 0.5f), br = V(cx + s, cy + s * 0.5f), b = V(cx, cy + s);
            c.Shape(c.Poly(t.x, t.y, r.x, r.y, m.x, m.y, l.x, l.y), Bone, 3f, 1.25f);
            c.Shape(c.Poly(l.x, l.y, m.x, m.y, b.x, b.y, bl.x, bl.y), Bone, 3f, 0.8f);
            c.Shape(c.Poly(m.x, m.y, r.x, r.y, br.x, br.y, b.x, b.y), Bone, 3f, 0.5f);
            void Pips(Vector2 o, Vector2 u, Vector2 v, int n)
            {
                var spots = n switch
                {
                    1 => new[] { V(0.5f, 0.5f) },
                    2 => new[] { V(0.25f, 0.25f), V(0.75f, 0.75f) },
                    3 => new[] { V(0.25f, 0.25f), V(0.5f, 0.5f), V(0.75f, 0.75f) },
                    4 => new[] { V(0.27f, 0.27f), V(0.73f, 0.27f), V(0.27f, 0.73f), V(0.73f, 0.73f) },
                    5 => new[] { V(0.25f, 0.25f), V(0.75f, 0.25f), V(0.5f, 0.5f), V(0.25f, 0.75f), V(0.75f, 0.75f) },
                    _ => new[] { V(0.27f, 0.2f), V(0.73f, 0.2f), V(0.27f, 0.5f), V(0.73f, 0.5f), V(0.27f, 0.8f), V(0.73f, 0.8f) },
                };
                foreach (var sp in spots)
                {
                    Vector2 p = o + u * sp.x + v * sp.y;
                    c.Shape(c.Circle(p.x, p.y, n == 1 ? s * 0.2f : s * 0.1f), Blood, 1.5f, 1.2f, shadow: false);
                }
            }
            Pips(l, t - l, m - l, topPips);
            Pips(l, m - l, bl - l, leftPips);
            Pips(m, r - m, b - m, rightPips);
            if (horns)
                foreach (float side in new[] { -1f, 1f })
                {
                    Vector2 h = Vector2.Lerp(t, side < 0 ? l : r, 0.45f);
                    c.Shape(c.Curve(h, h + V(side * 6, -12), h + V(side * 2, -22), 4f, 0.8f), Iron, 2f);
                }
        }
        Die(44, 82, 28, 1, 3, 5, false);
        Die(86, 58, 24, 6, 2, 4, true);
        c.Sparks(10, 6, 118, 40, 8, HellFire, 21);
    }

    /// <summary>Vitality's Embrace: two bony hands cradle a glowing heart-shaped blood crystal, healing glints rise.</summary>
    private static void EmbracedHeart(PixelIconCanvas c)
    {
        c.Glow(64, 56, 58, 52, new Color(0.7f, 0.05f, 0.06f), 0.6f);
        // Heart crystal: two lobes + point, glossy facets, bright core.
        Mask heart = c.Circle(50, 46, 17).Union(c.Circle(78, 46, 17)).Union(c.Poly(34, 52, 94, 52, 64, 92));
        c.Shape(heart, GlassRed, 16f, 1.05f, 0.6f);
        c.Shape(c.Circle(62, 58, 9), HellFire, 9f, shadow: false); // life ember inside
        c.Scratch(64, 34, 64, 90, -2);  // facet lines
        c.Scratch(40, 50, 64, 64, -1);
        c.Scratch(88, 50, 64, 64, -1);
        c.Shape(c.Ellipse(46, 40, 6, 4, -30f), GlassRed, 2f, 1.8f, shadow: false); // glint
        // Hands from the bottom corners, fingers curling up around the heart.
        foreach (float side in new[] { -1f, 1f })
        {
            float X(float x) => 64 + side * (x - 64);
            c.Shape(c.Capsule(X(10), 126, X(34), 100, 6f, 5f), Bone, 4f, 0.9f);            // forearm
            c.Shape(c.Ellipse(X(40), 94, 14, 9, side * -25f), Bone, 6f, 0.95f);              // palm
            for (int k = 0; k < 4; k++)
            {
                float y0 = 96 - k * 9;
                Vector2 a = V(X(30 + k * 2), y0), m = V(X(22 + k * 3), y0 - 10), b = V(X(34 + k * 5), y0 - 18);
                c.Shape(c.Curve(a, m, b, 3.2f, 2.2f), Bone, 2f, 1f);
                c.Dot(Mathf.RoundToInt(b.x), Mathf.RoundToInt(b.y), Iron, 1);                // dark nail tip
            }
            c.Shape(c.Curve(V(X(46), 100), V(X(56), 98), V(X(58), 86), 3f, 2.2f), Bone, 2f, 1.05f); // thumb
            c.Scratch(X(34), 106, X(44), 100, -2);                                             // knuckle crease
        }
        // Healing glints: small crosses drifting up.
        foreach (var (x, y, r) in new[] { (64f, 12f, 5f), (32f, 22f, 4f), (98f, 20f, 4f), (20f, 46f, 3f), (110f, 44f, 3f) })
        {
            c.Line(x - r, y, x + r, y, Rune, 4);
            c.Line(x, y - r, x, y + r, Rune, 4);
            c.Dot(Mathf.RoundToInt(x), Mathf.RoundToInt(y), Rune, Rune.Top);
        }
        c.Sparks(22, 6, 106, 40, 8, Rune, 23);
    }

    /// <summary>Gilded Fortune: a cinched leather purse with a gold skull clasp, spilling gold coins.</summary>
    private static void GildedPurse(PixelIconCanvas c)
    {
        c.Glow(64, 74, 60, 50, new Color(0.75f, 0.5f, 0.08f), 0.5f);
        void Coin(float cx, float cy, float rx, float ry, float rot, bool skull)
        {
            c.Shape(c.Ellipse(cx, cy, rx, ry, rot), Gold, Mathf.Min(rx, ry) * 0.5f, 1.05f, 0.5f);
            c.Shape(c.Ellipse(cx, cy, rx * 0.7f, ry * 0.7f, rot), Gold, Mathf.Min(rx, ry) * 0.6f, 0.85f, 0.4f, shadow: false);
            if (skull && rx > 8f)
            {
                c.Flat(c.Ellipse(cx - rx * 0.22f, cy - ry * 0.1f, rx * 0.12f, ry * 0.14f), Gold, 1);
                c.Flat(c.Ellipse(cx + rx * 0.22f, cy - ry * 0.1f, rx * 0.12f, ry * 0.14f), Gold, 1);
                c.Scratch(cx - rx * 0.25f, cy + ry * 0.3f, cx + rx * 0.25f, cy + ry * 0.3f, -2);
            }
            c.Scratch(cx - rx * 0.5f, cy - ry * 0.55f, cx - rx * 0.1f, cy - ry * 0.75f, +2); // rim glint
        }
        // Falling coins behind.
        Coin(26, 30, 9, 4, -25f, false);
        Coin(100, 22, 8, 8, 0f, false);
        Coin(108, 52, 4, 9, 10f, false);
        // Purse: round body, cinched neck, flared ruffle, cord + gold skull clasp.
        c.Shape(c.Ellipse(60, 86, 36, 32), DarkLeather, 18f, 1f, 1.2f);
        c.Shape(c.Poly(42, 54, 78, 54, 72, 64, 48, 64), DarkLeather, 3f, 0.9f);
        c.Shape(c.Poly(34, 46, 46, 38, 60, 44, 74, 36, 88, 46, 80, 58, 40, 58), Leather, 4f, 1.1f);
        c.Shape(c.Capsule(42, 60, 80, 60, 3.2f), Gold, 2f, 1f);
        c.Shape(c.Curve(V(78, 62), V(88, 72), V(84, 84), 2f, 1.5f), Gold, 1.5f);        // dangling cord
        c.Scratch(40, 76, 52, 108, -2);                                                    // folds
        c.Scratch(76, 74, 72, 110, -2);
        c.Shape(c.Ellipse(60, 80, 10, 9), Gold, 5f, 1.05f);                                // skull clasp
        c.Shape(c.Rect(55, 86, 65, 91), Gold, 2f, 0.95f, shadow: false);
        c.Flat(c.Ellipse(56, 79, 2.6f, 3f), Abyss, 0);
        c.Flat(c.Ellipse(64, 79, 2.6f, 3f), Abyss, 0);
        c.Dot(56, 79, HellFire, 4);
        c.Dot(64, 79, HellFire, 4);
        c.Scratch(57, 89, 63, 89, -3);
        // Coins spilled in front: stack + loose coins.
        for (int k = 0; k < 4; k++)
            c.Shape(c.Ellipse(98, 112 - k * 6, 14, 5), Gold, 3f, 1f - k * 0.04f);
        Coin(98, 90, 14, 5, 0f, false);
        Coin(30, 104, 15, 15, 0f, true);
        Coin(60, 118, 11, 5, 8f, false);
        c.Sparks(10, 6, 118, 60, 10, Flame, 29);
    }

    // ======================================================================================
    // Characters
    // ======================================================================================

    /// <summary>
    /// The Reaper (user 2026-12-06): floating hooded wraith in a black robe with crimson trim, glowing red eyes in a
    /// dark hood, bony hands on a two-handed scythe, tattered hem with no legs, dark wisps under it.
    /// </summary>
    private static void Reaper(PixelIconCanvas c)
    {
        c.Glow(62, 60, 60, 58, new Color(0.55f, 0.03f, 0.04f), 0.55f);
        c.Glow(60, 120, 34, 7, new Color(0.08f, 0.02f, 0.05f), 0.6f); // floating shadow

        // Scythe shaft behind the right hand, blade at the top right sweeping left.
        c.Shape(c.Capsule(30, 122, 98, 12, 2.6f, 2.2f), Wood, 2f, 1.05f);
        c.Scratch(34, 116, 94, 18, +1);
        c.Shape(c.Capsule(96, 16, 100, 8, 4f), Iron, 2f, 1.1f);                       // collar
        c.Shape(c.Between(V(98, 8), V(80, -4), V(40, 18), V(98, 18), V(78, 10), 40), Steel, 3f, 1.1f);
        c.Shape(c.Between(V(96, 16), V(78, 9), V(40, 18), V(98, 19), V(78, 13), 30), Blood, 1.5f, 1.15f, 0.3f, shadow: false); // bloody edge
        c.Scratch(92, 8, 52, 14, +2);                                                   // edge glint

        // Robe: hood peak, shoulders, body tapering to a tattered hem (no legs).
        var robe = c.Poly(60, 18, 76, 30, 88, 52, 96, 66, 92, 84, 86, 100, 82, 112, 74, 106, 68, 116, 60, 108,
                          52, 116, 46, 106, 38, 112, 34, 98, 28, 82, 26, 66, 34, 52, 44, 30);
        c.Shape(robe, BlackWax, 9f, 1.1f, 1.2f);
        c.Scratch(48, 70, 42, 104, -1);                                                 // folds
        c.Scratch(70, 72, 76, 104, -1);
        c.Scratch(60, 74, 60, 108, -1);
        // Crimson trim: hood rim + sash.
        c.Shape(c.Ring(60, 44, 17, 19, 3f), Blood, 1.5f, 1f);                       // hood rim
        c.Shape(c.Curve(V(34, 84), V(60, 92), V(90, 82), 2.6f, 2.6f), Blood, 1.5f, 0.95f);
        c.Shape(c.Poly(60, 90, 66, 92, 64, 110, 58, 106), Blood, 1.2f, 0.9f);           // sash tail
        // Hood opening: deep shadow, burning eyes.
        c.Flat(c.Ellipse(60, 44, 13, 15), Abyss, 0);
        c.Flat(c.Ellipse(60, 40, 10, 9), Abyss, 1);
        c.Flat(c.Ellipse(54.5f, 44, 3.4f, 2f, -18f), Rune, 3);                         // deep red eyes
        c.Flat(c.Ellipse(65.5f, 44, 3.4f, 2f, 18f), Rune, 3);
        c.Dot(54, 44, Rune, 4);
        c.Dot(66, 44, Rune, 4);
        // Sleeves + bony hands on the shaft.
        c.Shape(c.Capsule(36, 66, 44, 96, 7f, 6f), BlackWax, 5f, 1f);
        c.Shape(c.Capsule(86, 64, 78, 50, 6.5f, 5.5f), BlackWax, 5f, 1.05f);
        c.Shape(c.Curve(V(38, 92), V(44, 96), V(50, 92), 3.4f, 3f), Bone, 2.5f, 1f);   // lower hand
        c.Shape(c.Curve(V(72, 50), V(78, 52), V(82, 46), 3.2f, 2.8f), Bone, 2.5f, 1.05f); // upper hand
        c.Scratch(41, 92, 47, 94, -2);
        c.Scratch(75, 49, 80, 48, -2);
        // Dark wisps under the hem + soul embers.
        foreach (var (x, y) in new[] { (40f, 118f), (54f, 122f), (68f, 120f), (82f, 116f) })
            c.Shape(c.Capsule(x, y - 6, x + 2, y + 4, 2.4f, 0.8f), Abyss, 2f, 1.2f, shadow: false);
        c.Sparks(16, 8, 110, 50, 8, HellFire, 37);
    }

    // ======================================================================================
    // Artifacts
    // ======================================================================================

    private static void Ruin(PixelIconCanvas c)
    {
        c.Glow(70, 50, 52, 46, new Color(0.55f, 0.06f, 0.02f), 0.5f);
        // Snapped greatsword: hilt bottom-left, jagged break, broken tip lying apart.
        c.Shape(c.Poly(36, 78, 52, 94, 88, 58, 82, 52, 92, 44, 80, 42, 76, 36), Steel, 3f, 0.95f);
        c.Shape(c.Poly(92, 30, 122, 4, 110, 34, 100, 42, 104, 34, 96, 38), Steel, 3f, 0.9f);
        c.Scratch(44, 86, 80, 48, -2);
        c.Scratch(50, 88, 86, 52, +2);
        c.Scratch(100, 36, 118, 8, +2);
        // Glowing cracks spreading from the break.
        c.Shape(c.Capsule(84, 50, 70, 60, 1.1f), HellFire, 1f, shadow: false);
        c.Shape(c.Capsule(78, 46, 66, 50, 0.9f), HellFire, 1f, shadow: false);
        c.Shape(c.Capsule(76, 56, 72, 70, 0.9f), HellFire, 1f, shadow: false);
        c.Shape(c.Capsule(28, 72, 58, 102, 4f), Gold, 3f); // crossguard
        c.Shape(c.Circle(24, 70, 5f), Gold, 3f);
        c.Shape(c.Circle(60, 106, 5f), Gold, 3f);
        c.Shape(c.Capsule(42, 88, 26, 104, 4f), Leather, 2.5f); // grip
        for (int k = 0; k < 4; k++)
            c.Scratch(40 - k * 4, 86 + k * 4, 44 - k * 4, 94 + k * 4, -2);
        c.Shape(c.Circle(22, 108, 6f), Gold, 4f);
        c.Shape(c.Circle(22, 108, 2.4f), GlassRed, 1.5f, shadow: false);
        // Blood on the blade.
        c.Shape(c.Poly(60, 72, 72, 62, 76, 66, 64, 76), Blood, 1.5f);
        c.Shape(c.Capsule(66, 74, 66, 84, 1.8f, 1f), Blood, 1.5f);
        c.Sparks(80, 30, 120, 70, 12, HellFire, 23);
    }

    private static void Knowledge(PixelIconCanvas c)
    {
        c.Glow(64, 34, 52, 36, new Color(0.15f, 0.45f, 0.9f), 0.55f);
        // Skull.
        c.Shape(c.Ellipse(64, 70, 34, 30), Bone, 18f);
        c.Shape(c.Poly(44, 86, 84, 86, 80, 112, 48, 112), Bone, 6f);
        c.Flat(c.Ellipse(50, 76, 9, 10), Abyss, 1);
        c.Flat(c.Ellipse(78, 76, 9, 10), Abyss, 1);
        c.Shape(c.Circle(50, 78, 3f), Soul, 2f, shadow: false);
        c.Shape(c.Circle(78, 78, 3f), Soul, 2f, shadow: false);
        c.Flat(c.Poly(64, 86, 59, 96, 69, 96), Abyss, 1);
        for (int k = 0; k < 6; k++)
            c.Scratch(51 + k * 5, 104, 51 + k * 5, 111, -3);
        c.Scratch(46, 104, 82, 104, -2);
        c.Scratch(70, 44, 84, 58, -3); // crack
        c.Scratch(84, 58, 82, 66, -3);
        // Soul flames rising from the open crown.
        c.Shape(c.Between(V(48, 46), V(42, 26), V(60, 6), V(80, 46), V(78, 20)), Soul, 8f, shadow: false);
        c.Shape(c.Between(V(54, 46), V(52, 30), V(64, 18), V(72, 46), V(72, 30)), Soul, 5f, 1.2f, shadow: false);
        c.Sparks(20, 4, 108, 50, 14, Soul, 25);
    }

    private static void Expansion(PixelIconCanvas c)
    {
        c.Glow(64, 64, 62, 62, new Color(0.55f, 0.05f, 0.05f), 0.5f);
        // Concentric stone rings, fading out (outer ones dithered).
        c.Shape(c.Ring(64, 64, 60, 60, 4f).Checker(), Stone, 2f, 0.7f, shadow: false);
        c.Shape(c.Ring(64, 64, 50, 50, 5f), Stone, 3f, 0.85f);
        c.Shape(c.Ring(64, 64, 38, 38, 6f), Iron, 3f);
        for (int k = 0; k < 8; k++) // arrows pushing outward
        {
            float a = k * 45f * Mathf.Deg2Rad;
            Vector2 d = V(Mathf.Cos(a), Mathf.Sin(a)), n = V(-d.y, d.x);
            Vector2 tip = V(64, 64) + d * 56, b0 = V(64, 64) + d * 47 - n * 5, b1 = V(64, 64) + d * 47 + n * 5;
            c.Shape(c.Poly(tip.x, tip.y, b0.x, b0.y, b1.x, b1.y), Rune, 1.5f, shadow: false);
        }
        // Core orb.
        c.Shape(c.Circle(64, 64, 22), HellFire, 14f);
        c.Shape(c.Circle(64, 64, 12), Flame, 8f, shadow: false);
        c.Shape(c.Ellipse(58, 58, 4, 2.5f, -30f), Flame, 1f, 1.5f, shadow: false);
    }

    private static void Agility(PixelIconCanvas c)
    {
        c.Glow(64, 64, 50, 58, new Color(0.5f, 0.05f, 0.05f), 0.4f);
        // Hourglass: glass bulbs, red sand pouring, bone frame.
        c.Shape(c.Between(V(36, 20), V(40, 50), V(64, 62), V(92, 20), V(88, 50)), GlassAzure, 10f, 0.55f, 0.8f);
        c.Shape(c.Between(V(36, 108), V(40, 78), V(64, 66), V(92, 108), V(88, 78)), GlassAzure, 10f, 0.55f, 0.8f);
        c.Shape(c.Between(V(46, 40), V(54, 52), V(64, 60), V(82, 40), V(74, 52)), Blood, 4f, shadow: false);
        c.Shape(c.Poly(42, 108, 52, 94, 64, 84, 76, 94, 86, 108), Blood, 6f, shadow: false);
        c.Shape(c.Rect(63, 60, 65, 92), Blood, 1f, 1.3f, shadow: false);
        c.Shape(c.Ellipse(46, 32, 3, 8, 20f), GlassAzure, 2f, 1.8f, shadow: false);
        c.Shape(c.Rect(26, 10, 102, 20), Bone, 3f);
        c.Shape(c.Rect(26, 108, 102, 118), Bone, 3f);
        foreach (float x in new[] { 30f, 98f })
            c.Shape(c.Capsule(x, 18, x, 110, 3.4f), Bone, 2.5f);
        foreach (var p in new[] { V(30, 15), V(98, 15), V(30, 113), V(98, 113) })
            c.Shape(c.Circle(p.x, p.y, 4.4f), Iron, 3f);
        // Speed wings at the sides.
        foreach (float s in new[] { -1f, 1f })
        {
            float x = 64 + s * 40;
            c.Shape(c.Poly(x, 56, x + s * 20, 38, x + s * 16, 52, x + s * 22, 56, x + s * 14, 64, x, 70), Membrane, 2f, 1.2f);
        }
    }

    private static void Vitality(PixelIconCanvas c)
    {
        c.Glow(64, 66, 58, 54, new Color(0.65f, 0.03f, 0.04f), 0.6f);
        // Anatomical heart: chambers, aorta + vessels, thorny vine wrapped around.
        c.Shape(c.Capsule(56, 36, 50, 14, 7f, 6f), Flesh, 5f);
        c.Shape(c.Curve(V(66, 36), V(70, 10), V(86, 14), 6f, 5f), Flesh, 5f);
        c.Shape(c.Capsule(78, 40, 94, 26, 4.4f), GlassViolet, 3f, 0.8f);
        c.Shape(c.Poly(30, 56, 46, 34, 70, 32, 94, 44, 100, 66, 86, 96, 64, 118, 46, 104, 32, 82), Flesh, 18f, 1f, 1.1f);
        c.Shape(c.Ellipse(80, 72, 16, 24, -20f), Flesh, 12f, 0.9f);
        c.Scratch(60, 40, 52, 104, -2);
        c.Scratch(70, 52, 88, 90, -2);
        c.Shape(c.Ellipse(48, 52, 6, 4, -30f), Flesh, 2f, 1.5f, shadow: false);
        // Thorn vine.
        var vine = new[] { V(18, 70), V(40, 60), V(64, 74), V(88, 58), V(112, 70) };
        for (int i = 0; i < vine.Length - 1; i++)
        {
            Vector2 a = vine[i], b = vine[i + 1], m = (a + b) * 0.5f + V(0, i % 2 == 0 ? 8 : -8);
            c.Shape(c.Curve(a, m, b, 2.6f, 2.6f), Iron, 2f);
            Vector2 t = Bez(a, m, b, 0.5f);
            c.Shape(c.Poly(t.x - 2, t.y, t.x + 2, t.y, t.x + 1, t.y + (i % 2 == 0 ? 8 : -8)), Iron, 1f);
        }
        c.Shape(c.Capsule(44, 100, 42, 116, 2.4f, 1.4f), Blood, 1.5f);
    }

    private static void Creation(PixelIconCanvas c)
    {
        c.Glow(64, 40, 50, 40, new Color(0.9f, 0.4f, 0.08f), 0.55f);
        // Demon egg: dark scaled shell, glowing cracks, light bursting from the split top, two sparks born.
        c.Shape(c.Ellipse(64, 76, 34, 44), DarkLeather, 22f, 1.1f, 1.4f);
        for (int row = 0; row < 7; row++) // scale rows
            for (int k = 0; k < 6; k++)
            {
                float x = 38 + k * 10 + (row % 2) * 5, y = 50 + row * 9;
                c.Scratch(x - 4, y, x, y + 4, -2);
                c.Scratch(x, y + 4, x + 4, y, -2);
            }
        c.Shape(c.Capsule(50, 54, 60, 74, 1.3f), HellFire, 1f, shadow: false);
        c.Shape(c.Capsule(60, 74, 54, 90, 1.1f), HellFire, 1f, shadow: false);
        c.Shape(c.Capsule(76, 50, 82, 70, 1.1f), HellFire, 1f, shadow: false);
        // Jagged open top with light.
        c.Flat(c.Poly(40, 46, 48, 36, 54, 44, 62, 32, 70, 42, 78, 34, 88, 46, 80, 50, 48, 50), Abyss, 1);
        c.Shape(c.Ellipse(64, 44, 18, 5), Flame, 4f, shadow: false);
        c.Shape(c.Between(V(54, 42), V(50, 26), V(60, 8), V(74, 42), V(74, 24)), Flame, 6f, shadow: false);
        c.Shape(c.Circle(42, 18, 5f), HellFire, 4f, shadow: false);
        c.Shape(c.Circle(86, 14, 5f), HellFire, 4f, shadow: false);
        c.Sparks(26, 4, 102, 40, 12, Flame, 27);
        c.Shape(c.Ellipse(64, 118, 30, 5), Stone, 2f, 0.7f);
    }

    private static void Slaying(PixelIconCanvas c)
    {
        c.Glow(64, 70, 54, 46, new Color(0.55f, 0.03f, 0.04f), 0.5f);
        // Horned demon skull, a dagger driven down through the crown.
        foreach (float s in new[] { -1f, 1f })
            c.Shape(c.Between(V(64 + s * 22, 54), V(64 + s * 50, 50), V(64 + s * 52, 10), V(64 + s * 30, 62), V(64 + s * 56, 44)), Iron, 4f);
        c.Shape(c.Ellipse(64, 72, 32, 28), Bone, 16f);
        c.Shape(c.Poly(42, 84, 86, 84, 80, 112, 48, 112), Bone, 6f);
        c.Flat(c.Poly(40, 70, 58, 74, 56, 84, 44, 82), Abyss, 1);
        c.Flat(c.Poly(88, 70, 70, 74, 72, 84, 84, 82), Abyss, 1);
        c.Shape(c.Circle(50, 78, 2.6f), HellFire, 2f, shadow: false);
        c.Shape(c.Circle(78, 78, 2.6f), HellFire, 2f, shadow: false);
        c.Flat(c.Poly(64, 86, 59, 96, 69, 96), Abyss, 1);
        for (int k = 0; k < 6; k++) // fangs
            c.Shape(c.Poly(48 + k * 6, 104, 54 + k * 6, 104, 51 + k * 6, 114), Bone, 1f, 1.2f);
        // Dagger: blade into the skull, crossguard + grip above.
        c.Shape(c.Poly(60, 22, 68, 22, 64, 66), Steel, 2f);
        c.Scratch(64, 24, 64, 60, -2);
        c.Shape(c.Capsule(50, 22, 78, 22, 3.2f), Gold, 2f);
        c.Shape(c.Capsule(64, 20, 64, 6, 3.4f), Leather, 2f);
        c.Shape(c.Circle(64, 5, 3.8f), Gold, 2f);
        c.Shape(c.Capsule(64, 52, 63, 76, 1.8f, 1.2f), Blood, 1.5f);
        c.Scratch(52, 50, 58, 60, -3); // crack around the wound
        c.Scratch(76, 50, 70, 60, -3);
    }

    private static void Haste(PixelIconCanvas c)
    {
        c.Glow(84, 44, 46, 40, new Color(0.55f, 0.06f, 0.04f), 0.45f);
        // Speed streaks trailing behind.
        for (int k = 0; k < 5; k++)
        {
            float o = (k - 2) * 7;
            c.Line(8 + k * 3, 112 + o * 0.3f - k, 38 + k * 4, 82 + o - k, Iron, 4 - (k & 1));
        }
        // Black arrow flying up-right: shaft, barbed iron head, crimson fletching, small wings.
        c.Shape(c.Capsule(26, 102, 96, 32, 2.6f), Wood, 2f, 0.8f);
        c.Shape(c.Poly(90, 26, 120, 8, 102, 38, 98, 30), Steel, 2.5f);
        c.Scratch(96, 30, 116, 12, +2);
        c.Shape(c.Poly(88, 30, 96, 22, 100, 34), Steel, 1.5f);
        foreach (float s in new[] { -1f, 1f })
            c.Shape(c.Poly(30, 98, 18 + s * 6, 98 - s * 10 - 6, 40 + s * 6, 82 - s * 2, 44, 88), Blood, 2f);
        c.Shape(c.Poly(56, 70, 44, 52, 54, 52, 62, 46, 66, 62), Membrane, 2f, 1.1f);
        c.Shape(c.Poly(68, 60, 78, 40, 76, 52, 88, 50, 74, 66), Membrane, 2f, 1.1f);
        c.Sparks(70, 4, 122, 50, 10, HellFire, 29);
    }

    private static void Force(PixelIconCanvas c)
    {
        c.Glow(92, 64, 40, 50, new Color(0.6f, 0.06f, 0.03f), 0.55f);
        // Shockwave arcs bursting off the knuckles, fading outward (outer one dithered).
        c.Shape(c.Curve(V(112, 22), V(130, 64), V(112, 106), 3f, 3f).Checker(), Rune, 1f, 0.8f, shadow: false);
        c.Shape(c.Curve(V(102, 30), V(120, 64), V(102, 98), 3.6f, 3.6f), Rune, 1.5f, shadow: false);
        c.Shape(c.Curve(V(94, 40), V(106, 64), V(94, 88), 3f, 3f), HellFire, 1.5f, shadow: false);
        // Motion streaks behind the arm.
        for (int k = 0; k < 4; k++)
            c.Line(2, 52 + k * 8, 12 - (k & 1) * 4, 52 + k * 8, Iron, 3);
        // Forearm cuff: blackened iron, gold bands, red gem.
        c.Shape(c.Poly(10, 50, 42, 44, 46, 88, 12, 82), Iron, 4f);
        c.Shape(c.Capsule(16, 50, 18, 82, 2.6f), Gold, 2f);
        c.Shape(c.Capsule(36, 46, 39, 86, 2.6f), Gold, 2f);
        c.Shape(c.Ellipse(27, 66, 5, 6), GlassRed, 2.5f);
        c.Scratch(20, 58, 32, 56, -2);
        // Clenched gauntlet: back plate, four knuckle plates with spikes, thumb wrapped under.
        c.Shape(c.Poly(40, 42, 76, 38, 86, 46, 86, 86, 74, 94, 40, 90), Steel, 6f);
        for (int k = 0; k < 4; k++)
        {
            float y = 46 + k * 12;
            c.Shape(c.Poly(84, y - 3, 98, y + 1, 84, y + 5), Iron, 1.5f);
            c.Shape(c.Ellipse(82, y + 1, 6.5f, 5.5f), Steel, 4f);
            if (k < 3)
                c.Scratch(58, y + 7, 80, y + 7, -2);
        }
        c.Shape(c.Capsule(48, 90, 74, 84, 6f, 5f), Steel, 4f);
        c.Scratch(52, 86, 70, 82, +2);
        c.Scratch(46, 48, 70, 44, +2);
        c.Sparks(96, 14, 126, 112, 14, HellFire, 31);
    }

    private static void Eternity(PixelIconCanvas c)
    {
        c.Glow(64, 66, 56, 56, new Color(0.35f, 0.08f, 0.55f), 0.5f);
        // Ouroboros: black serpent ring with a crimson belly and iron spine spikes, biting its own tail at the top.
        for (int k = 0; k < 14; k++) // spine spikes on the outer edge
        {
            float a = (k / 14f) * Mathf.PI * 2f + 0.2f;
            Vector2 d = V(Mathf.Cos(a), Mathf.Sin(a)), t = V(-d.y, d.x);
            Vector2 b = V(64, 68) + d * 46;
            if (b.y < 34 && b.x < 92)
                continue; // no spikes under the head
            Vector2 tip = b + d * 9, b0 = b - t * 4, b1 = b + t * 4;
            c.Shape(c.Poly(tip.x, tip.y, b0.x, b0.y, b1.x, b1.y), Iron, 1.5f);
        }
        var body = c.Ring(64, 68, 40, 40, 11f).Minus(c.Rect(34, 14, 62, 38));
        c.Shape(body, DarkLeather, 6f, 1.2f, 1.2f);
        c.Shape(c.Ring(64, 68, 32, 32, 2.5f).Minus(c.Rect(34, 14, 66, 44)), Blood, 1.5f, shadow: false); // belly
        for (int k = 0; k < 30; k++) // scale chevrons
        {
            float a = (k / 30f) * Mathf.PI * 2f;
            Vector2 d = V(Mathf.Cos(a), Mathf.Sin(a)), t = V(-d.y, d.x);
            Vector2 p = V(64, 68) + d * 41;
            if (p.y < 40 && p.x < 64)
                continue;
            c.Scratch(p.x - t.x * 3 - d.x * 3, p.y - t.y * 3 - d.y * 3, p.x, p.y, +2);
            c.Scratch(p.x, p.y, p.x + t.x * 3 - d.x * 3, p.y + t.y * 3 - d.y * 3, +2);
        }
        c.Shape(c.Capsule(36, 40, 50, 30, 5f, 2.2f), DarkLeather, 3f, 1.2f); // tail tip into the jaws
        // Head: long snout pointing left, jaws open around the tail, burning eye, swept-back horns.
        c.Shape(c.Curve(V(82, 16), V(92, 6), V(104, 8), 3f, 1f), Iron, 2f);
        c.Shape(c.Curve(V(76, 14), V(80, 4), V(90, 0), 2.6f, 1f), Iron, 2f);
        c.Shape(c.Poly(40, 22, 54, 14, 74, 10, 90, 16, 94, 30, 76, 30, 56, 28), DarkLeather, 5f, 1.2f);
        c.Shape(c.Poly(42, 38, 58, 34, 80, 34, 92, 36, 82, 44, 58, 42), DarkLeather, 3f, 1f);
        c.Flat(c.Poly(42, 30, 60, 29, 80, 32, 60, 35, 44, 36), Abyss, 1); // open mouth
        for (int k = 0; k < 4; k++) // fangs
        {
            float x = 46 + k * 7;
            c.Shape(c.Poly(x, 28, x + 3, 28, x + 1.5f, 33), Bone, 1f, 1.2f);
            c.Shape(c.Poly(x + 2, 36, x + 5, 36, x + 3.5f, 31), Bone, 1f, 1.2f);
        }
        c.Scratch(52, 18, 74, 14, +2);
        c.Shape(c.Ellipse(78, 20, 4f, 2.8f, -15f), HellFire, 2f, shadow: false);
        // Undying soul flame in the middle, on a small iron dish.
        c.Shape(c.Between(V(52, 92), V(46, 72), V(62, 46), V(76, 92), V(82, 70)), Soul, 8f, shadow: false);
        c.Shape(c.Between(V(56, 90), V(54, 76), V(66, 58), V(72, 90), V(74, 76)), Soul, 5f, 1.3f, shadow: false);
        c.Shape(c.Capsule(70, 60, 76, 50, 2f, 0.6f), Soul, 2f, shadow: false); // flicker tongue
        c.Shape(c.Ellipse(64, 94, 14, 4.5f), Iron, 2.5f);
        c.Shape(c.Capsule(64, 96, 64, 102, 2.4f, 3.6f), Iron, 2f);
        c.Sparks(42, 44, 88, 76, 12, Soul, 33);
    }

    // ======================================================================================
    // HUD slot frames (96 x 96)
    // ======================================================================================

    private static void BakeFrames()
    {
        EnsureFolders(Root + "/Frames");
        // Weapon + artifact slot frames: lit iron + brass in the health bar's style (user 2026-12-06).
        GothicUiGenerator.BakeSlotFrames();

        // Inner glow: white, soft, fading inward from the window edge (tinted by rarity in the HUD). Smooth +
        // 192 px like the lit slot frames (user 2026-12-06: slots uniform with the health bar); window = 25..167.
        const int gs = 192;
        var g = new Color[gs * gs];
        for (int y = 0; y < gs; y++)
        for (int x = 0; x < gs; x++)
        {
            float cx = Mathf.Abs(x + 0.5f - gs * 0.5f) - 62f, cy = Mathf.Abs(y + 0.5f - gs * 0.5f) - 62f;
            float outside = new Vector2(Mathf.Max(cx, 0f), Mathf.Max(cy, 0f)).magnitude + Mathf.Min(Mathf.Max(cx, cy), 0f) - 9f;
            float d = -outside; // px inside the rounded window
            float al = d < -0.5f ? 0f : Mathf.Clamp01(1f - d / 26f);
            al = al * al * Mathf.Clamp01(d + 1f);
            g[y * gs + x] = new Color(1f, 1f, 1f, al * 0.6f);
        }
        Write(FrameGlowPath, g, gs, gs);
        ImportSprite(FrameGlowPath, false);
        var gti = (TextureImporter)AssetImporter.GetAtPath(FrameGlowPath);
        gti.filterMode = FilterMode.Bilinear;
        gti.SaveAndReimport();

        // Dark soft disc behind big icons (level-up cards, relic chest): icons pop off the bright fluid.
        const int bs = 64;
        var back = new Color[bs * bs];
        for (int y = 0; y < bs; y++)
        for (int x = 0; x < bs; x++)
        {
            float d = new Vector2(x + 0.5f - bs * 0.5f, y + 0.5f - bs * 0.5f).magnitude / (bs * 0.5f);
            float al = Mathf.Clamp01((1f - d) * 1.8f);
            back[y * bs + x] = new Color(0.03f, 0.01f, 0.025f, al * al * 0.92f);
        }
        Write(IconBackingPath, back, bs, bs);
        ImportSprite(IconBackingPath, true);
        var bti = (TextureImporter)AssetImporter.GetAtPath(IconBackingPath);
        bti.filterMode = FilterMode.Bilinear;
        bti.SaveAndReimport();

        // Shadow under the bare relic icons (HUD bottom row): flat dark core out to ~65 %, soft edge.
        var shadow = new Color[bs * bs];
        for (int y = 0; y < bs; y++)
        for (int x = 0; x < bs; x++)
        {
            float d = new Vector2(x + 0.5f - bs * 0.5f, y + 0.5f - bs * 0.5f).magnitude / (bs * 0.5f);
            float al = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.6f, 1f, d));
            shadow[y * bs + x] = new Color(0.02f, 0.008f, 0.015f, al * 0.8f);
        }
        Write(IconShadowPath, shadow, bs, bs);
        ImportSprite(IconShadowPath, true);
        var sti = (TextureImporter)AssetImporter.GetAtPath(IconShadowPath);
        sti.filterMode = FilterMode.Bilinear;
        sti.SaveAndReimport();
    }

}
