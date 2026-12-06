using System.IO;
using UnityEditor;
using UnityEngine;
using static ProceduralNoise;

/// <summary>
/// Bakes the gothic HUD frames with one lit signed-distance-field renderer (shapes -> height field lit from the
/// top-left: bevels, grooves, domes; hammered + rusted iron, brass, bone, gems):
/// - T_UI_HealthFrame (1024 x 192, shown 512 x 96): iron band with brass rivets, finial spikes, a pointed end
///   cap and, on the left, a bone skull over a spiked iron star (user 2026-12-06, was a flower medallion with a
///   gem). The eye sockets are dark: the Survivors/UI/MagmaEyes overlay (HealthBar/SkullEyes) fills them with
///   flowing magma. The bar window is transparent: the blood shader shows through.
/// - Weapon / artifact HUD slot frames (192 x 192, shown 96 x 96: same texel density as the bar), same iron +
///   brass + engraved line as the bar, dark recess, crimson (weapon) or violet (artifact, brass corner plates) gem
///   (user 2026-12-06: slots uniform with the health bar). ItemIconGenerator calls BakeSlotFrames.
/// Menu: Tools/Survivors/Bake Gothic UI.
/// Bar layout in texture pixels (y up). Window = x 170..980, y 58..134 -> UI x 85..490, y 29..67.
/// </summary>
public static class GothicUiGenerator
{
    private const string Folder = "Assets/_Project/UI/Textures";
    public const string FramePath = Folder + "/T_UI_HealthFrame.png";
    private const int W = 1024, H = 192;
    private const int SlotSize = 192;

    /// <summary>Skull eye sockets on the bar texture (px, y up): centre, radii, tilt. Read by the MagmaEyes material.</summary>
    public static readonly Vector2 EyeL = new(73f, 98f), EyeR = new(119f, 98f);
    public const float EyeRx = 17f, EyeRy = 12f, EyeTilt = 16f; // degrees: inner corners down (angry)

    private enum Mat { Iron, Brass, Gem, GemViolet, Bone, Socket, Recess }

    private delegate void Sampler(float x, float y, out float h, out float a, out Mat m);

    [MenuItem("Tools/Survivors/Bake Gothic UI")]
    public static void Bake()
    {
        Render(FramePath, W, H, SampleBar);
        BakeSlotFrames();
        BuildSkullEyes();
        Debug.Log("Gothic UI baked: " + FramePath + " + slot frames + skull eyes");
    }

    public const string EyesMaterialPath = "Assets/_Project/Materials/UI/M_UI_SkullEyes.mat";

    /// <summary>
    /// HUD/HealthBar/SkullEyes: Image stretched over the frame with Survivors/UI/MagmaEyes (material made once, socket
    /// geometry re-applied every run from EyeL / EyeR). Sits right above the Frame, under the HP label.
    /// </summary>
    public static void BuildSkullEyes()
    {
        var mat = AssetDatabase.LoadAssetAtPath<Material>(EyesMaterialPath);
        if (mat == null)
        {
            ItemIconGenerator.EnsureFolders(Root(EyesMaterialPath));
            mat = new Material(Shader.Find("Survivors/UI/MagmaEyes")) { name = "M_UI_SkullEyes" };
            AssetDatabase.CreateAsset(mat, EyesMaterialPath);
        }
        mat.SetVector("_TexSize", new Vector4(W, H, 0f, 0f));
        mat.SetVector("_EyeL", new Vector4(EyeL.x, EyeL.y, EyeRx, EyeRy));
        mat.SetVector("_EyeR", new Vector4(EyeR.x, EyeR.y, EyeRx, EyeRy));
        mat.SetFloat("_Tilt", EyeTilt);
        EditorUtility.SetDirty(mat);
        AssetDatabase.SaveAssets();

        var bar = Object.FindAnyObjectByType<HealthBar>(FindObjectsInactive.Include);
        if (bar == null)
        {
            Debug.LogWarning("Gothic UI: no HealthBar in the open scene, skull eyes not added.");
            return;
        }
        Transform frame = bar.transform.Find("Frame");
        Transform t = bar.transform.Find("SkullEyes");
        var go = t != null ? t.gameObject : new GameObject("SkullEyes", typeof(RectTransform));
        go.transform.SetParent(bar.transform, false);
        go.layer = bar.gameObject.layer;
        var img = go.GetComponent<UnityEngine.UI.Image>();
        if (img == null)
            img = go.AddComponent<UnityEngine.UI.Image>();
        img.sprite = null;
        img.material = mat;
        img.color = Color.white;
        img.raycastTarget = false;
        var rt = (RectTransform)go.transform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        rt.localScale = Vector3.one;
        if (frame != null)
            go.transform.SetSiblingIndex(frame.GetSiblingIndex() + 1);
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(bar.gameObject.scene);
    }

    /// <summary>Weapon + artifact HUD slot frames in the bar's style (paths owned by ItemIconGenerator).</summary>
    public static void BakeSlotFrames()
    {
        ItemIconGenerator.EnsureFolders(Root(ItemIconGenerator.FrameWeaponPath));
        Render(ItemIconGenerator.FrameWeaponPath, SlotSize, SlotSize,
               (float x, float y, out float h, out float a, out Mat m) => SampleSlot(x, y, false, out h, out a, out m));
        Render(ItemIconGenerator.FrameArtifactPath, SlotSize, SlotSize,
               (float x, float y, out float h, out float a, out Mat m) => SampleSlot(x, y, true, out h, out a, out m));
    }

    private static string Root(string path) => path.Substring(0, path.LastIndexOf('/'));

    private static void Render(string path, int w, int hgt, Sampler sample)
    {
        var height = new float[w * hgt];
        var cover = new float[w * hgt];
        var mat = new Mat[w * hgt];

        for (int y = 0; y < hgt; y++)
        for (int x = 0; x < w; x++)
        {
            sample(x + 0.5f, y + 0.5f, out float h, out float a, out Mat m);
            int i = y * w + x;
            height[i] = h;
            cover[i] = a;
            mat[i] = m;
        }

        var px = new Color32[w * hgt];
        Vector3 light = new Vector3(-0.5f, 0.65f, 0.6f).normalized;
        Vector3 half = (light + Vector3.forward).normalized;
        const float heightScale = 7f;
        for (int y = 0; y < hgt; y++)
        for (int x = 0; x < w; x++)
        {
            int i = y * w + x;
            if (cover[i] <= 0f)
            {
                px[i] = new Color32(0, 0, 0, 0);
                continue;
            }
            float dx = height[y * w + Mathf.Min(x + 1, w - 1)] - height[y * w + Mathf.Max(x - 1, 0)];
            float dy = height[Mathf.Min(y + 1, hgt - 1) * w + x] - height[Mathf.Max(y - 1, 0) * w + x];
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
                case Mat.GemViolet:
                    albedo = new Color(0.28f, 0.06f, 0.42f);
                    specStrength = 1.1f; specPower = 40f;
                    break;
                case Mat.Bone:
                    albedo = new Color(0.6f, 0.53f, 0.42f) * Mathf.Lerp(0.78f, 1.08f, hammer) * Mathf.Lerp(0.92f, 1.04f, grain);
                    float grime = Smooth(0.55f, 0.75f, Fbm3(p * 1.4f + new Vector3(9f, 2f, 0f), 4, 29));
                    albedo = Color.Lerp(albedo, new Color(0.3f, 0.2f, 0.15f), grime * 0.55f);
                    specStrength = 0.22f; specPower = 10f;
                    break;
                case Mat.Socket:
                    albedo = new Color(0.03f, 0.008f, 0.008f);
                    specStrength = 0f; specPower = 1f;
                    break;
                case Mat.Recess:
                    albedo = new Color(0.045f, 0.035f, 0.045f) * Mathf.Lerp(0.75f, 1.15f, hammer);
                    specStrength = 0f; specPower = 1f;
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
            if (mat[i] == Mat.Gem || mat[i] == Mat.GemViolet)
            {
                // Inner glow: the dome top (height > 1.55) burns brightest.
                float core = Mathf.Clamp01((height[i] - 1.55f) * 2.2f);
                c += (mat[i] == Mat.Gem ? new Color(0.7f, 0.03f, 0.03f) : new Color(0.45f, 0.1f, 0.75f)) * core * 0.6f;
            }
            c.a = cover[i];
            px[i] = c;
        }

        Directory.CreateDirectory(Path.GetDirectoryName(path));
        var tex = new Texture2D(w, hgt, TextureFormat.RGBA32, false);
        tex.SetPixels32(px);
        tex.Apply();
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(path);

        var imp = (TextureImporter)AssetImporter.GetAtPath(path);
        imp.textureType = TextureImporterType.Sprite;
        imp.spriteImportMode = SpriteImportMode.Single;
        imp.alphaIsTransparency = true;
        imp.mipmapEnabled = false;
        imp.filterMode = FilterMode.Bilinear;
        imp.textureCompression = TextureImporterCompression.Uncompressed;
        imp.wrapMode = TextureWrapMode.Clamp;
        imp.SaveAndReimport();
    }

    /// <summary>Height (0..~1.6), coverage (0..1) and material at one texture pixel.</summary>
    private static void SampleBar(float x, float y, out float h, out float a, out Mat m)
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

        // Spiked iron star behind the skull.
        Vector2 c = p - new Vector2(96f, 96f);
        float sdStarA = (Mathf.Abs(c.x) + Mathf.Abs(c.y) - 92f) * 0.7071f;
        float u = (c.x + c.y) * 0.7071f, v = (c.x - c.y) * 0.7071f;
        float sdStarB = (Mathf.Abs(u) + Mathf.Abs(v) - 84f) * 0.7071f;
        float sdStar = Mathf.Min(sdStarA, sdStarB) + chip;
        float hStar = 0.75f * Bevel(-sdStar, 5f);

        // Skull over the star (user 2026-12-06): cranium + cheekbones + jaw, angry brows, dark eye sockets (the
        // MagmaEyes overlay fills them), nose hole, teeth, a crack.
        float sdCran = (p - new Vector2(96f, 110f)).magnitude - 60f;
        float sdCheek = SdRoundBox(p - new Vector2(96f, 74f), new Vector2(46f, 23f), 16f);
        float sdJaw = SdRoundBox(p - new Vector2(96f, 44f), new Vector2(31f, 18f), 11f);
        float sdSkull = SmoothMin(SmoothMin(sdCran, sdCheek, 12f), sdJaw, 6f) + chip * 0.4f;
        float hSkull = 1.2f * Bevel(-sdSkull, 12f);
        float dc = (p - new Vector2(96f, 110f)).magnitude / 60f;
        hSkull += 0.3f * Mathf.Sqrt(Mathf.Max(0f, 1f - dc * dc));                          // domed cranium
        // Temples: slight hollows beside the eyes.
        hSkull -= 0.18f * Mathf.Max(0f, 1f - (p - new Vector2(46f, 92f)).magnitude / 13f);
        hSkull -= 0.18f * Mathf.Max(0f, 1f - (p - new Vector2(146f, 92f)).magnitude / 13f);
        // Angry brow ridges.
        float sdBrow = Mathf.Min(SdCapsule(p, new Vector2(50f, 122f), new Vector2(89f, 110f), 5.5f),
                                 SdCapsule(p, new Vector2(103f, 110f), new Vector2(142f, 122f), 5.5f));
        hSkull += 0.3f * Bevel(-sdBrow, 4f) * (sdSkull < 0f ? 1f : 0f);
        // Eye sockets.
        float sdEye = Mathf.Min(SdEllipse(p, EyeL, EyeRx, EyeRy, -EyeTilt), SdEllipse(p, EyeR, EyeRx, EyeRy, EyeTilt));
        bool socket = sdSkull < 0f && sdEye < -1.5f;
        if (sdSkull < 0f && sdEye < 3f)
            hSkull -= 0.9f * Bevel(3f - sdEye, 6f);
        // Nose hole.
        float sdNose = SdConvex(p, new[] { new Vector2(88f, 82f), new Vector2(104f, 82f), new Vector2(96f, 66f) });
        if (sdNose < 2f)
            hSkull -= 0.7f * Bevel(2f - sdNose, 3f);
        socket |= sdSkull < 0f && sdNose < -1f;
        // Teeth: grooves across the jaw + the mouth line.
        if (sdJaw < -2f && p.y < 58f)
        {
            float tx = Mathf.Repeat(p.x - 68f, 8f);
            float groove = 1f - Smooth(0f, 1.5f, Mathf.Abs(tx - 4f));
            hSkull -= 0.45f * groove;
        }
        hSkull -= 0.5f * (1f - Smooth(0f, 2f, Mathf.Abs(p.y - 57f))) * (sdJaw < -1f && Mathf.Abs(p.x - 96f) < 30f ? 1f : 0f);
        // Crack over the cranium.
        float sdCrack = Mathf.Min(SdCapsule(p, new Vector2(106f, 166f), new Vector2(115f, 148f), 1.3f),
                        Mathf.Min(SdCapsule(p, new Vector2(115f, 148f), new Vector2(108f, 135f), 1.3f),
                                  SdCapsule(p, new Vector2(108f, 135f), new Vector2(120f, 124f), 1.1f)));
        hSkull -= 0.6f * (1f - Smooth(0f, 1.5f, sdCrack)) * (sdSkull < -3f ? 1f : 0f);
        if (socket)
            hSkull = Mathf.Min(hSkull, 0.25f);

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

        if (sdSkull < 0f)
            hStar = 0f; // the skull hides the star centre
        h = Mathf.Max(Mathf.Max(hBand, hCap), Mathf.Max(hFin, Mathf.Max(hStar, sdSkull < 0f ? Mathf.Max(hSkull, 0.05f) : 0f)));
        if (rivet && sdBand < 0f)
            h = Mathf.Max(h, hRivet);

        float minSd = Mathf.Min(Mathf.Min(sdBand, sdCap), Mathf.Min(sdFin, Mathf.Min(sdStar, sdSkull)));
        a = Mathf.Clamp01(0.5f - minSd);

        if (sdSkull < 0f && h <= Mathf.Max(hSkull, 0.05f) + 0.001f && !(rivet && sdBand < 0f && hRivet > h - 0.001f))
            m = socket ? Mat.Socket : Mat.Bone;
        else if ((rivet && sdBand < 0f) || (endBrass && hCap >= h - 0.001f))
            m = Mat.Brass;
    }

    /// <summary>
    /// HUD slot frame (192 x 192, y up): the bar's hammered iron band around a 142 px window with an engraved line and
    /// a raised inner lip, brass rivets, a gem in a brass bezel at the bottom (crimson weapon / violet artifact),
    /// artifact = brass corner plates. Window = dark recess (opaque: the icon sits on it); the HUD glow ring overlays it.
    /// </summary>
    private static void SampleSlot(float x, float y, bool artifact, out float h, out float a, out Mat m)
    {
        var p = new Vector2(x, y);
        Vector2 c = p - new Vector2(96f, 96f);
        m = Mat.Iron;
        float chip = (Fbm3(new Vector3(x * 0.09f, y * 0.09f, artifact ? 9f : 7f), 3, 61) - 0.5f) * 4f;

        float sdOuter = SdRoundBox(c, new Vector2(89f, 89f), 16f) + chip;
        float sdWin = SdRoundBox(c, new Vector2(71f, 71f), 9f);
        float sdBand = Mathf.Max(sdOuter, -sdWin);
        float hBand = Bevel(-sdBand, 7f);
        float engrave = 1f - Smooth(0f, 1.5f, Mathf.Abs(sdOuter + 8f));
        hBand -= 0.35f * engrave * (sdWin > 6f ? 1f : 0f);
        hBand += 0.2f * (1f - Smooth(0f, 2f, Mathf.Abs(sdWin - 3f))) * (sdBand < 0f ? 1f : 0f); // inner lip

        // Artifact: brass corner plates.
        float sdCorner = float.MaxValue;
        if (artifact)
            foreach (float sx in new[] { -1f, 1f })
            foreach (float sy in new[] { -1f, 1f })
                sdCorner = Mathf.Min(sdCorner, SdRoundBox(c - new Vector2(sx * 74f, sy * 74f), new Vector2(15f, 15f), 5f));
        sdCorner = Mathf.Max(sdCorner, sdOuter);
        float hCorner = 1.05f * Bevel(-sdCorner, 3f);

        // Rivets: corners + edge middles (bottom middle holds the gem).
        float hRivet = 0f;
        bool rivet = false;
        foreach (Vector2 r in new[] { new Vector2(-80f, -80f), new Vector2(80f, -80f), new Vector2(-80f, 80f), new Vector2(80f, 80f),
                                      new Vector2(0f, 80f), new Vector2(-80f, 0f), new Vector2(80f, 0f) })
        {
            float d = (c - r).magnitude;
            if (d < 5.5f)
            {
                hRivet = 1.15f + 0.45f * Mathf.Sqrt(Mathf.Max(0f, 1f - (d / 5.5f) * (d / 5.5f)));
                rivet = true;
            }
        }

        // Gem in a brass bezel, bottom middle of the band.
        float gd = (p - new Vector2(96f, 16f)).magnitude;
        float sdBezel = gd - 11f;
        float hBezel = 1.1f * Bevel(-sdBezel, 3f);
        bool gem = gd < 7f;
        float hGem = gem ? 1.55f + 0.5f * Mathf.Sqrt(Mathf.Max(0f, 1f - (gd / 7f) * (gd / 7f))) : 0f;

        // Recess: dark, darker toward the frame (inner shadow).
        bool recess = sdWin < 0f;
        float hRecess = 0.3f * Bevel(-sdWin, 22f);

        h = recess ? hRecess : hBand;
        if (hCorner > h) { h = hCorner; m = Mat.Brass; }
        if (sdBezel < 0f && hBezel > h) { h = hBezel; m = Mat.Brass; }
        if (gem) { h = hGem; m = artifact ? Mat.GemViolet : Mat.Gem; }
        if (rivet && !recess && hRivet > h) { h = hRivet; m = Mat.Brass; }
        if (recess && m == Mat.Iron)
            m = Mat.Recess;
        a = Mathf.Clamp01(0.5f - Mathf.Min(sdOuter, sdBezel));
    }

    private static float SmoothMin(float a, float b, float k)
    {
        float t = Mathf.Clamp01(0.5f + 0.5f * (b - a) / k);
        return Mathf.Lerp(b, a, t) - k * t * (1f - t);
    }

    private static float SdCapsule(Vector2 p, Vector2 a, Vector2 b, float r)
    {
        Vector2 pa = p - a, ba = b - a;
        float t = Mathf.Clamp01(Vector2.Dot(pa, ba) / Mathf.Max(1e-4f, ba.sqrMagnitude));
        return (pa - ba * t).magnitude - r;
    }

    /// <summary>Approximate distance to a rotated ellipse (degrees, counter-clockwise, y up).</summary>
    private static float SdEllipse(Vector2 p, Vector2 centre, float rx, float ry, float rotDeg)
    {
        Vector2 d = p - centre;
        float a = rotDeg * Mathf.Deg2Rad, cs = Mathf.Cos(a), sn = Mathf.Sin(a);
        var q = new Vector2(cs * d.x + sn * d.y, -sn * d.x + cs * d.y);
        return (new Vector2(q.x / rx, q.y / ry).magnitude - 1f) * Mathf.Min(rx, ry);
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
