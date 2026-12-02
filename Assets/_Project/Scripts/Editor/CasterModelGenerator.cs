using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using static CharacterGenUtil;

/// <summary>
/// Menu Tools/Survivors/Build Caster. Hexfire Caster look "Wax Abbess" (user 2026-12-02): a tall demon nun
/// made of melted candle wax. Pale drippy wax habit, black scapular down the front and a black veil over head and back, a melted wax
/// face with hollow eye sockets and ember pupils, a crown of candles on the veil and candles on both
/// shoulders, long thin wax arms in bell sleeves with long fingers.
/// Cast: both hands rise forward, a flame grows between them (Body/ArmR/HandFlame) and every candle
/// flares (CasterEnemy flares _EmissionColor on castGlow renderers). The fireball leaves from the hands
/// (Muzzle moved there).
/// Rig (paths relative to Model, the Animator): Body, Body/Head, Body/ArmL, Body/ArmR, Body/ArmR/HandFlame.
/// Clips: Idle (sway), Walk (glide, no legs under the habit), Cast (one-shot wind-up, played over the
/// telegraph through "CastRate"). Controller: "Locomotion" 1D blend Idle -> Walk on "Speed" with state
/// speed "Rate" (EnemyLocomotionAnimator); "Cast" from Any State while bool "Cast" is set.
/// Output in Assets/_Project/Art/Characters/Abbess. Meshes, textures, clips, controller and prefab are
/// updated in place; materials are made once (hand tuning wins).
/// </summary>
public static class CasterModelGenerator
{
    private const string Folder = "Assets/_Project/Art/Characters/Abbess";
    private const string PrefabPath = "Assets/_Project/Prefabs/Enemies/Caster.prefab";
    private const string ControllerPath = Folder + "/Abbess.controller";
    private const int EnemyLayer = 9;
    private const float FullSpeed = 3f;                     // Caster moveSpeed
    private const float CastLength = 0.5f;                  // = telegraph time at CastRate 1
    private static readonly Color FlameEmission = new(4f, 4f, 4f);
    private const float FlameBoost = 3f;

    // Rest pose. Model space: hem on the ground at y 0, +z forward.
    private static readonly Vector3 BodyPivot = Vector3.zero;          // sways from the hem like a bell
    private static readonly Vector3 HeadPos = new(0f, 1.43f, 0.01f);
    private static readonly Vector3 ArmLPos = new(-0.2f, 1.33f, 0f);
    private static readonly Vector3 ArmRPos = new(0.2f, 1.33f, 0f);
    private static readonly Vector3 ArmLRest = new(-12f, 0f, -10f);
    private static readonly Vector3 ArmRRest = new(-12f, 0f, 10f);
    private static readonly Vector3 ArmLCast = new(-108f, 16f, 0f);
    private static readonly Vector3 ArmRCast = new(-108f, -16f, 0f);
    private static readonly Vector3 PalmPos = new(0f, -0.5f, 0.02f);    // arm space
    private static readonly Vector3 HandFlamePos = new(-0.04f, -0.56f, 0.04f);
    private static readonly Vector3 Hidden = Vector3.one * 0.001f;

    // Habit: (radius, height), 9 sides, one face forward.
    private static readonly Vector2[] HabitProfile =
    {
        new(0.36f, 0f), new(0.34f, 0.12f), new(0.3f, 0.4f), new(0.24f, 0.75f), new(0.19f, 0.92f), new(0.21f, 1.04f),
        new(0.22f, 1.18f), new(0.21f, 1.3f), new(0.15f, 1.38f), new(0.06f, 1.43f), new(0f, 1.44f),
    };
    private const int HabitSides = 9;
    private static float HabitOff => 90f - 180f / HabitSides;

    private static readonly Vector2[] HeadProfile =
    {
        new(0f, 1.42f), new(0.065f, 1.44f), new(0.095f, 1.5f), new(0.1f, 1.58f), new(0.085f, 1.65f), new(0.045f, 1.69f), new(0f, 1.7f),
    };
    private const int HeadSides = 7;
    private static float HeadOff => 90f - 180f / HeadSides;

    [MenuItem("Tools/Survivors/Build Caster")]
    public static void Build()
    {
        EnsureFolder(Folder);
        var wax = LitOnce(Folder, "M_Abbess_Wax", Tex(Folder, "T_Abbess_Wax", WaxPixel), 0.25f);
        var cloth = LitOnce(Folder, "M_Abbess_Cloth", Tex(Folder, "T_Abbess_Cloth", ClothPixel));
        var iron = LitOnce(Folder, "M_Abbess_Iron", Tex(Folder, "T_Abbess_Iron", IronPixel));
        var flame = EmissiveOnce(Folder, "M_Abbess_Flame", Tex(Folder, "T_Abbess_Flame", FlamePixel), FlameEmission);
        var hollow = UnlitOnce(Folder, "M_Abbess_Hollow", Color.black);

        var body = SaveMesh(Folder, "Abbess_Body", BuildBody());
        var head = SaveMesh(Folder, "Abbess_Head", BuildHead());
        var armL = SaveMesh(Folder, "Abbess_ArmL", BuildArm(false));
        var armR = SaveMesh(Folder, "Abbess_ArmR", BuildArm(true));
        var handFlame = SaveMesh(Folder, "Abbess_HandFlame", BuildHandFlame());

        var idle = SaveClip(Folder, "Abbess_Idle", 2.6f, 24, true, IdlePose);
        var walk = SaveClip(Folder, "Abbess_Walk", 0.9f, 24, true, WalkPose);
        var cast = SaveClip(Folder, "Abbess_Cast", CastLength, 20, false, CastPose);
        var controller = BuildController(idle, walk, cast);

        GameObject root = PrefabUtility.LoadPrefabContents(PrefabPath);
        try
        {
            // Old placeholder: capsule body, sphere eyes, sphere hands.
            foreach (string old in new[] { "Body", "Eye", "Eye", "Hand0", "Hand1" })
            {
                Transform t = root.transform.Find(old);
                if (t != null)
                    Object.DestroyImmediate(t.gameObject);
            }

            Transform model = root.transform.Find("Model");
            if (model == null)
            {
                model = new GameObject("Model").transform;
                model.SetParent(root.transform, false);
            }
            model.localPosition = Vector3.zero;
            model.localRotation = Quaternion.identity;
            model.localScale = Vector3.one;
            var animator = model.GetComponent<Animator>();
            if (animator == null)
                animator = model.gameObject.AddComponent<Animator>();
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.CullCompletely;
            var loco = model.GetComponent<EnemyLocomotionAnimator>();
            if (loco == null)
                loco = model.gameObject.AddComponent<EnemyLocomotionAnimator>();
            var locoSo = new SerializedObject(loco);
            locoSo.FindProperty("fullSpeed").floatValue = FullSpeed;
            locoSo.ApplyModifiedPropertiesWithoutUndo();

            var bodyT = Part("Body", model, BodyPivot, Vector3.zero, body, wax, cloth, iron, flame);
            var headT = Part("Head", bodyT, HeadPos, Vector3.zero, head, wax, cloth, iron, flame, hollow);
            Part("ArmL", bodyT, ArmLPos, ArmLRest, armL, wax, hollow);
            var armRT = Part("ArmR", bodyT, ArmRPos, ArmRRest, armR, wax, hollow);
            var flameT = Part("HandFlame", armRT, HandFlamePos, Vector3.zero, handFlame, flame);
            flameT.localScale = Hidden;
            foreach (Renderer r in new Renderer[] { flameT.GetComponent<Renderer>() })
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            foreach (Transform t in model.GetComponentsInChildren<Transform>(true))
                t.gameObject.layer = EnemyLayer;

            // Fireball leaves from between the raised hands.
            Transform muzzle = root.transform.Find("Muzzle");
            if (muzzle != null)
                muzzle.localPosition = ArmRPos + Quaternion.Euler(ArmRCast) * HandFlamePos;

            var caster = root.GetComponent<CasterEnemy>();
            var so = new SerializedObject(caster);
            so.FindProperty("hands").arraySize = 0;
            SerializedProperty glow = so.FindProperty("castGlow");
            var glowRenderers = new Renderer[] { bodyT.GetComponent<Renderer>(), headT.GetComponent<Renderer>(), flameT.GetComponent<Renderer>() };
            glow.arraySize = glowRenderers.Length;
            for (int i = 0; i < glowRenderers.Length; i++)
                glow.GetArrayElementAtIndex(i).objectReferenceValue = glowRenderers[i];
            so.FindProperty("flameColor").colorValue = FlameEmission;
            so.FindProperty("flameBoost").floatValue = FlameBoost;
            so.FindProperty("castClipLength").floatValue = CastLength;
            SerializedProperty flash = so.FindProperty("hitFlashColor");
            if (flash.colorValue == Color.white)
                flash.colorValue = new Color(4f, 4f, 4f, 1f); // textured: plain white barely shows
            so.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
        AssetDatabase.SaveAssets();
        Debug.Log("Caster (Wax Abbess) built: " + Folder + " on " + PrefabPath);
    }

    // ---------- Shape helpers (model space) ----------

    private static float ProfileRadius(Vector2[] profile, float y)
    {
        if (y <= profile[0].y)
            return profile[0].x;
        for (int i = 0; i < profile.Length - 1; i++)
            if (y <= profile[i + 1].y)
                return Mathf.Lerp(profile[i].x, profile[i + 1].x, Mathf.InverseLerp(profile[i].y, profile[i + 1].y, y));
        return 0f;
    }

    private static Vector3 LatheDir(float deg) => new(Mathf.Cos(deg * Mathf.Deg2Rad), 0f, Mathf.Sin(deg * Mathf.Deg2Rad));

    /// <summary>Point on a faceted lathe surface at lathe angle <paramref name="deg"/> (90 = front), lifted off it.</summary>
    private static Vector3 Surface(Vector2[] profile, int sides, float off, float deg, float y, float lift)
    {
        float step = 360f / sides;
        float rel = Mathf.Repeat(deg - off, step) - step * 0.5f;
        float d = ProfileRadius(profile, y) * Mathf.Cos(step * 0.5f * Mathf.Deg2Rad) / Mathf.Cos(rel * Mathf.Deg2Rad);
        return LatheDir(deg) * (d + lift) + Vector3.up * y;
    }

    private static Vector3 HabitPoint(float deg, float y, float lift) => Surface(HabitProfile, HabitSides, HabitOff, deg, y, lift);

    /// <summary>Tapering wax drip running down from <paramref name="top"/> along <paramref name="down"/>, facing <paramref name="outward"/>.</summary>
    private static void Drip(LowPolyMesh m, int sub, Vector3 top, Vector3 down, Vector3 outward, float length, float width)
    {
        Vector3 side = Vector3.Cross(outward, down).normalized * (width * 0.5f);
        Vector3 mid = top + down.normalized * (length * 0.65f);
        Vector3 tip = top + down.normalized * length;
        m.Quad(sub, mid - side * 0.8f, mid + side * 0.8f, top + side, top - side, outward);
        m.Triangle(sub, mid - side * 0.8f, mid + side * 0.8f, tip, outward);
        // Round blob at the tip.
        m.Box(sub, tip - down.normalized * width * 0.3f, Vector3.one * width * 1.1f, Quaternion.LookRotation(outward));
    }

    /// <summary>Small four-sided flame: bottom tip, ring, tall top tip.</summary>
    private static void Flame(LowPolyMesh m, int sub, Matrix4x4 frame, float r, float bottom, float ring, float top)
    {
        var ringPts = new Vector3[4];
        for (int i = 0; i < 4; i++)
        {
            float a = (45f + i * 90f) * Mathf.Deg2Rad;
            ringPts[i] = frame.MultiplyPoint3x4(new Vector3(Mathf.Cos(a) * r, ring, Mathf.Sin(a) * r));
        }
        Vector3 lo = frame.MultiplyPoint3x4(Vector3.up * bottom), hi = frame.MultiplyPoint3x4(Vector3.up * top);
        Vector3 c = frame.MultiplyPoint3x4(Vector3.up * ring);
        for (int i = 0; i < 4; i++)
        {
            Vector3 a = ringPts[i], b = ringPts[(i + 1) % 4];
            Vector3 outward = (a + b) * 0.5f - c;
            m.Triangle(sub, a, b, hi, outward);
            m.Triangle(sub, b, a, lo, outward);
        }
    }

    /// <summary>Candle on a little iron dish, standing along the frame's +y, with a drip and a flame on top.</summary>
    private static void Candle(LowPolyMesh m, Matrix4x4 frame, float height, int waxSub, int ironSub, int flameSub, System.Random rng)
    {
        m.Lathe(ironSub, new[] { V(0f, -0.005f), V(0.048f, 0f), V(0.052f, 0.012f), V(0.03f, 0.016f) }, 6, frame, 0f);
        m.Lathe(waxSub, new[] { V(0.027f, 0.012f), V(0.027f, height), V(0.02f, height + 0.008f), V(0f, height + 0.01f) }, 6, frame, 0f);
        float a = (float)rng.NextDouble() * 360f;
        Vector3 dir = new(Mathf.Cos(a * Mathf.Deg2Rad), 0f, Mathf.Sin(a * Mathf.Deg2Rad));
        Drip(m, waxSub, frame.MultiplyPoint3x4(dir * 0.029f + Vector3.up * height), frame.MultiplyVector(Vector3.down),
             frame.MultiplyVector(dir), height * (0.35f + 0.4f * (float)rng.NextDouble()), 0.014f);
        m.Box(ironSub, frame.MultiplyPoint3x4(Vector3.up * (height + 0.018f)), new Vector3(0.006f, 0.02f, 0.006f), Quaternion.LookRotation(frame.MultiplyVector(Vector3.forward), frame.MultiplyVector(Vector3.up)));
        Flame(m, flameSub, frame, 0.02f, height + 0.014f, height + 0.04f, height + 0.11f);
    }

    // ---------- Meshes ----------

    private static Mesh BuildBody()
    {
        var m = new LowPolyMesh(4); // 0 wax, 1 cloth, 2 iron, 3 flame
        var id = Matrix4x4.identity;
        var rng = new System.Random(5);
        m.Lathe(0, HabitProfile, HabitSides, id, HabitOff);

        // Front of the habit: extra wax shapes (part of the same wax).
        foreach (float side in new[] { -1f, 1f })
        {
            Vector3 dir = new Vector3(side * 0.18f, -0.22f, 1f).normalized;
            var frame = Matrix4x4.TRS(new Vector3(side * 0.1f, 1.17f, 0.08f), Quaternion.FromToRotation(Vector3.up, dir), Vector3.one);
            m.Lathe(0, new[] { V(0.14f, 0f), V(0.15f, 0.08f), V(0.13f, 0.17f), V(0.08f, 0.245f), V(0f, 0.275f) }, 8, frame, 0f);
        }

        // Black scapular down the front (to the hem) + cord belt at the waist.
        float[] ys = { 1.0f, 0.92f, 0.75f, 0.4f, 0.12f, 0.03f };
        for (int i = 0; i < ys.Length - 1; i++)
        {
            float y0 = ys[i + 1], y1 = ys[i];
            Vector3 bl = HabitPoint(101f, y0, 0.012f), br = HabitPoint(79f, y0, 0.012f);
            Vector3 tl = HabitPoint(101f, y1, 0.012f), tr = HabitPoint(79f, y1, 0.012f);
            m.Quad(1, bl, br, tr, tl, Vector3.forward);
        }
        float waist = 0.92f;
        m.Lathe(1, new[] { V(ProfileRadius(HabitProfile, waist - 0.03f) + 0.016f, waist - 0.03f), V(ProfileRadius(HabitProfile, waist + 0.03f) + 0.016f, waist + 0.03f) },
                HabitSides, id, HabitOff);
        m.Box(2, HabitPoint(90f, waist, 0.03f) + Vector3.down * 0.02f, new Vector3(0.045f, 0.06f, 0.02f), Quaternion.identity); // iron clasp

        // Wax drips running down the habit.
        for (int i = 0; i < 14; i++)
        {
            float a = (float)rng.NextDouble() * 360f;
            if (Mathf.Abs(Mathf.DeltaAngle(a, 90f)) < 14f)
                a += 30f; // keep the scapular clean
            float y = 0.35f + (float)rng.NextDouble() * 0.85f;
            Vector3 top = HabitPoint(a, y, 0.008f);
            Drip(m, 0, top, Vector3.down, LatheDir(a), 0.08f + (float)rng.NextDouble() * 0.2f, 0.028f + (float)rng.NextDouble() * 0.015f);
        }
        // Lumpy wax pooled at the hem.
        for (int i = 0; i < 9; i++)
        {
            float a = HabitOff + i * 40f + (float)rng.NextDouble() * 20f;
            Vector3 p = HabitPoint(a, 0.03f, 0.02f);
            m.Box(0, p, new Vector3(0.12f, 0.06f, 0.08f) * (0.7f + 0.5f * (float)rng.NextDouble()), Quaternion.LookRotation(LatheDir(a)));
        }

        // Two candles on each shoulder.
        foreach (float side in new[] { -1f, 1f })
        {
            Candle(m, Matrix4x4.TRS(new Vector3(side * 0.17f, 1.37f, -0.04f), Quaternion.Euler(-8f, 0f, -side * 14f), Vector3.one), 0.16f, 0, 2, 3, rng);
            Candle(m, Matrix4x4.TRS(new Vector3(side * 0.12f, 1.4f, 0.05f), Quaternion.Euler(6f, 0f, -side * 8f), Vector3.one), 0.1f, 0, 2, 3, rng);
        }

        m.Deform(0, p => p - BodyPivot);
        return ToMesh(m);
    }

    private static Mesh BuildHead()
    {
        var m = new LowPolyMesh(5); // 0 wax, 1 cloth, 2 iron, 3 flame, 4 hollow
        var id = Matrix4x4.identity;
        var rng = new System.Random(11);
        m.Lathe(0, HeadProfile, HeadSides, id, HeadOff);

        // Melted face: hollow sockets (one sagging lower), ember pupils, drooping mouth.
        float FrontZ(float y) => ProfileRadius(HeadProfile, y) * Mathf.Cos(Mathf.PI / HeadSides);
        foreach (var (ex, ey, sag) in new[] { (-0.04f, 1.585f, 0f), (0.042f, 1.57f, 0.012f) })
        {
            float z = FrontZ(ey) + 0.003f;
            Vector3 c = new(ex, ey, z);
            m.Fan(4, c, new[]
            {
                c + new Vector3(0f, 0.022f, 0f), c + new Vector3(0.024f, 0.002f, 0f),
                c + new Vector3(0.004f, -0.02f - sag, 0f), c + new Vector3(-0.022f, 0f, 0f),
            }, Vector3.forward);
            Vector3 p = c + new Vector3(0f, -0.002f, 0.002f);
            m.Fan(3, p, new[]
            {
                p + new Vector3(0f, 0.007f, 0f), p + new Vector3(0.007f, 0f, 0f), p + new Vector3(0f, -0.007f, 0f), p + new Vector3(-0.007f, 0f, 0f),
            }, Vector3.forward);
            Drip(m, 0, c + new Vector3(0.002f, -0.022f - sag, 0.002f), Vector3.down, Vector3.forward, 0.04f, 0.012f); // wax tear
        }
        {
            float y = 1.5f, z = FrontZ(y) + 0.003f;
            m.Fan(4, new Vector3(0f, y, z), new[]
            {
                new Vector3(-0.03f, y + 0.006f, z), new Vector3(0f, y + 0.01f, z), new Vector3(0.032f, y + 0.002f, z),
                new Vector3(0.012f, y - 0.022f, z), new Vector3(-0.014f, y - 0.012f, z),
            }, Vector3.forward);
        }

        // Black veil: open at the front, over the crown, down the back past the shoulders. Two-sided.
        Vector2[] veil = { V(0.03f, 1.75f), V(0.12f, 1.735f), V(0.135f, 1.64f), V(0.135f, 1.5f), V(0.175f, 1.4f), V(0.25f, 1.25f), V(0.28f, 1.02f) };
        const int cols = 10;
        const float half = 55f; // half of the front opening (deg)
        Vector3 P(int row, int col, float scale)
        {
            float a = 90f + half + (360f - 2f * half) * col / cols;
            return LatheDir(a) * (veil[row].x * scale) + Vector3.up * veil[row].y + Vector3.forward * 0.01f;
        }
        for (int row = 0; row < veil.Length - 1; row++)
        for (int col = 0; col < cols; col++)
        {
            float am = 90f + half + (360f - 2f * half) * (col + 0.5f) / cols;
            Vector3 outward = LatheDir(am) + Vector3.up * (row == 0 ? 2f : 0f);
            m.Quad(1, P(row + 1, col, 1f), P(row + 1, col + 1, 1f), P(row, col + 1, 1f), P(row, col, 1f), outward);
            m.Quad(1, P(row + 1, col + 1, 0.96f), P(row + 1, col, 0.96f), P(row, col, 0.96f), P(row, col + 1, 0.96f), -outward);
        }
        // Closed crown cap.
        var cap = new Vector3[cols + 1];
        for (int col = 0; col <= cols; col++)
            cap[col] = P(0, col, 1f);
        for (int col = 0; col < cols; col++)
            m.Triangle(1, new Vector3(0f, 1.755f, 0.01f), cap[col], cap[col + 1], Vector3.up);

        // Iron crown ring with five candles of different heights, leaning outward.
        var ringFrame = Matrix4x4.Translate(new Vector3(0f, 1.71f, 0.01f));
        m.Lathe(2, new[] { V(0.13f, 0f), V(0.145f, 0.015f), V(0.145f, 0.045f), V(0.13f, 0.055f) }, 8, ringFrame, 0f);
        float[] angles = { 90f, 30f, 150f, -30f, 210f };
        float[] heights = { 0.2f, 0.15f, 0.16f, 0.12f, 0.13f };
        for (int i = 0; i < angles.Length; i++)
        {
            Vector3 dir = LatheDir(angles[i]);
            Vector3 basePos = new Vector3(0f, 1.765f, 0.01f) + dir * 0.1f;
            Quaternion tilt = Quaternion.FromToRotation(Vector3.up, (Vector3.up + dir * 0.25f).normalized);
            Candle(m, Matrix4x4.TRS(basePos, tilt, Vector3.one), heights[i], 0, 2, 3, rng);
        }
        // Wax running from the crown over the veil.
        for (int i = 0; i < 6; i++)
        {
            float a = 120f + i * 55f;
            Vector3 top = LatheDir(a) * 0.14f + Vector3.up * 1.69f + Vector3.forward * 0.01f;
            Drip(m, 0, top + LatheDir(a) * 0.004f, Vector3.down, LatheDir(a), 0.06f + 0.05f * (i % 3), 0.022f);
        }

        m.Deform(0, p => p - (BodyPivot + HeadPos));
        return ToMesh(m);
    }

    /// <summary>Arm space: shoulder at the origin, arm hangs along -y. Wax bell sleeve, long thin fingers.</summary>
    private static Mesh BuildArm(bool right)
    {
        var m = new LowPolyMesh(2); // 0 wax, 1 hollow
        var id = Matrix4x4.identity;
        m.Lathe(0, new[] { V(0f, 0.05f), V(0.06f, 0.03f), V(0.065f, -0.1f), V(0.09f, -0.33f), V(0.12f, -0.42f) }, 7, id, 0f);
        m.Lathe(1, new[] { V(0.115f, -0.42f), V(0f, -0.37f) }, 7, id, 0f);
        m.Lathe(0, new[] { V(0.03f, -0.38f), V(0.032f, -0.46f) }, 5, id, 0f); // wrist
        m.Box(0, PalmPos, new Vector3(0.065f, 0.08f, 0.028f), Quaternion.identity);
        for (int f = 0; f < 4; f++)
        {
            float fx = (f - 1.5f) * 0.017f;
            float len = f == 0 || f == 3 ? 0.085f : 0.11f;
            var q = Quaternion.Euler(-18f - f * 3f, 0f, 0f);
            m.Box(0, PalmPos + new Vector3(fx, -0.04f, 0.004f) + q * new Vector3(0f, -len * 0.5f, 0f), new Vector3(0.012f, len, 0.012f), q);
        }
        m.Box(0, PalmPos + new Vector3(right ? -0.04f : 0.04f, -0.01f, 0.018f), new Vector3(0.012f, 0.06f, 0.012f),
              Quaternion.Euler(-35f, 0f, right ? 35f : -35f)); // thumb
        return ToMesh(m);
    }

    /// <summary>The fireball growing between the hands (scaled up by the Cast clip).</summary>
    private static Mesh BuildHandFlame()
    {
        var m = new LowPolyMesh(1);
        Flame(m, 0, Matrix4x4.Rotate(Quaternion.Euler(90f, 0f, 0f)), 0.06f, -0.05f, 0.02f, 0.13f);
        Flame(m, 0, Matrix4x4.identity, 0.045f, -0.04f, 0f, 0.12f);
        return ToMesh(m);
    }

    // ---------- Animation ----------

    private static void IdlePose(float u, ClipSampler s)
    {
        float ph = u * Mathf.PI * 2f, sn = Mathf.Sin(ph);
        s.Pos("Body", BodyPivot + Vector3.up * (0.006f * Mathf.Sin(2f * ph)));
        s.Rot("Body", new Vector3(1f * Mathf.Sin(ph + 1f), 2f * Mathf.Sin(ph + 0.3f), 2f * sn));
        s.Rot("Body/Head", new Vector3(3f * Mathf.Sin(ph + 1.5f), 6f * sn, 3f * Mathf.Sin(ph + 0.5f)));
        s.Rot("Body/ArmL", ArmLRest + new Vector3(4f * Mathf.Sin(ph + 0.7f), 0f, -2f * sn));
        s.Rot("Body/ArmR", ArmRRest + new Vector3(4f * Mathf.Sin(ph + 2.1f), 0f, 2f * sn));
        s.Scale("Body/ArmR/HandFlame", Hidden);
    }

    /// <summary>Glide: no legs under the habit, the bell of the habit rocks, slight forward lean, arms drift.</summary>
    private static void WalkPose(float u, ClipSampler s)
    {
        float ph = u * Mathf.PI * 2f, sn = Mathf.Sin(ph), s2 = Mathf.Sin(2f * ph);
        s.Pos("Body", BodyPivot + Vector3.up * (0.02f * (0.5f + 0.5f * s2)));
        s.Rot("Body", new Vector3(5f + 1.5f * s2, 3f * sn, 3.5f * sn));
        s.Rot("Body/Head", new Vector3(-3f + 2f * s2, -3f * sn, -2.5f * sn));
        s.Rot("Body/ArmL", ArmLRest + new Vector3(10f * sn, 0f, -3f));
        s.Rot("Body/ArmR", ArmRRest + new Vector3(-10f * sn, 0f, 3f));
        s.Scale("Body/ArmR/HandFlame", Hidden);
    }

    /// <summary>Wind-up over the telegraph: hands rise forward, flame grows between them, she leans back and trembles.</summary>
    private static void CastPose(float u, ClipSampler s)
    {
        float e = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(u / 0.6f));
        float shake = Mathf.Sin(u * 70f) * e;
        s.Pos("Body", BodyPivot);
        s.Rot("Body", new Vector3(-4f * e, 0f, 1.2f * shake));
        s.Rot("Body/Head", new Vector3(-10f * e + 1.5f * shake, 0f, 0f));
        s.Rot("Body/ArmL", Vector3.Lerp(ArmLRest, ArmLCast, e) + new Vector3(2f * shake, 0f, 0f));
        s.Rot("Body/ArmR", Vector3.Lerp(ArmRRest, ArmRCast, e) + new Vector3(-2f * shake, 0f, 0f));
        float grow = Mathf.Pow(Mathf.Clamp01(u / 0.9f), 1.5f);
        s.Scale("Body/ArmR/HandFlame", Vector3.one * Mathf.Max(0.001f, grow * (1f + 0.12f * Mathf.Sin(u * 45f))));
    }

    private static AnimatorController BuildController(AnimationClip idle, AnimationClip walk, AnimationClip cast)
    {
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        if (controller == null)
        {
            controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
        }
        else
        {
            foreach (var sub in AssetDatabase.LoadAllAssetsAtPath(ControllerPath))
                if (sub != null && sub != controller)
                    Object.DestroyImmediate(sub, true);
            controller.layers = new AnimatorControllerLayer[0];
            controller.parameters = new AnimatorControllerParameter[0];
            controller.AddLayer("Base Layer");
        }
        controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
        controller.AddParameter(new AnimatorControllerParameter { name = "Rate", type = AnimatorControllerParameterType.Float, defaultFloat = 1f });
        controller.AddParameter("Cast", AnimatorControllerParameterType.Bool);
        controller.AddParameter(new AnimatorControllerParameter { name = "CastRate", type = AnimatorControllerParameterType.Float, defaultFloat = 1f });

        AnimatorState loco = controller.CreateBlendTreeInController("Locomotion", out BlendTree tree, 0);
        tree.name = "Idle-Walk";
        tree.blendType = BlendTreeType.Simple1D;
        tree.blendParameter = "Speed";
        tree.useAutomaticThresholds = false;
        tree.AddChild(idle, 0f);
        tree.AddChild(walk, 1f);
        loco.speedParameter = "Rate";
        loco.speedParameterActive = true;

        AnimatorStateMachine sm = controller.layers[0].stateMachine;
        sm.defaultState = loco;
        AnimatorState castState = sm.AddState("Cast");
        castState.motion = cast;
        castState.speedParameter = "CastRate";
        castState.speedParameterActive = true;

        AnimatorStateTransition toCast = sm.AddAnyStateTransition(castState);
        toCast.AddCondition(AnimatorConditionMode.If, 0f, "Cast");
        toCast.hasExitTime = false;
        toCast.duration = 0.06f;
        toCast.canTransitionToSelf = false;

        AnimatorStateTransition back = castState.AddTransition(loco);
        back.AddCondition(AnimatorConditionMode.IfNot, 0f, "Cast");
        back.hasExitTime = false;
        back.duration = 0.18f;

        EditorUtility.SetDirty(controller);
        return controller;
    }

    // ---------- 16 px textures ----------

    private static Color WaxPixel(int x, int y, System.Random r)
    {
        // Ivory candle wax: soft vertical drip streaks, a few soot specks.
        var c = new Color(0.86f, 0.8f, 0.66f) * Pick(r, 0.96f, 1f, 1f, 1.03f);
        if ((x * 7 + 3) % 5 == 0) c *= 0.9f;                                     // drip streak
        if (x % 5 == 0 && y > 4) c = new Color(0.93f, 0.88f, 0.74f);              // glossy run
        if (r.NextDouble() < 0.025) c = new Color(0.25f, 0.22f, 0.2f);            // soot
        c.a = 1f;
        return c;
    }

    private static Color ClothPixel(int x, int y, System.Random r)
    {
        var c = new Color(0.1f, 0.095f, 0.105f) * Pick(r, 0.9f, 1f, 1f, 1.1f);
        if (x % 6 == 0) c *= 0.75f;                                              // fold
        if (r.NextDouble() < 0.03) c = new Color(0.3f, 0.27f, 0.22f);             // wax spatter
        c.a = 1f;
        return c;
    }

    private static Color IronPixel(int x, int y, System.Random r)
    {
        var c = new Color(0.2f, 0.2f, 0.22f) * Pick(r, 0.85f, 1f, 1.1f);
        if (y >= 13) c = new Color(0.4f, 0.4f, 0.42f);
        if (r.NextDouble() < 0.08) c = new Color(0.32f, 0.15f, 0.08f);
        c.a = 1f;
        return c;
    }

    private static Color FlamePixel(int x, int y, System.Random r)
    {
        // Emission map: orange flame with a yellow-white core band.
        var c = y < 6 ? new Color(1f, Pick(r, 0.35f, 0.45f), 0.08f) : new Color(1f, Pick(r, 0.6f, 0.72f), Pick(r, 0.2f, 0.3f));
        c.a = 1f;
        return c;
    }
}
