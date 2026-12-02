using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using static CharacterGenUtil;

/// <summary>
/// Menu Tools/Survivors/Build Hellknight. Hellknight look (user 2026-12-02): an evil knight in full silver plate.
/// Closed great helm with a sharp beaked visor; one bright red glowing eye shows through the narrow eye slit and
/// sheds a small particle trail that rises (Head/EyeTrail, world space). Black steel horns, crest blades, collar
/// and pauldron spikes, a tattered crimson cape. Holds a long, pointed blood lance (Lance, child of the right
/// forearm) upright at rest.
/// Charge (telegraph): grips the lance with both hands, lowers it at the player, hunches forward into a wide
/// stance, then holds that pose through the dash. HellknightEnemy flashes the eye brighter at the start
/// (per-material property block on Head/Eye) and bursts the eye trail.
/// Rig (paths relative to Model, the Animator): Hips, Hips/Torso, Hips/Torso/Head (+ Eye, EyeTrail),
/// Hips/Torso/ArmL|R (upper arm + pauldron), .../ForearmL|R (vambrace + gauntlet), Hips/Torso/ArmR/ForearmR/Lance,
/// Hips/LegL|R (thigh), .../ShinL|R, .../FootL|R. Two-segment arms + legs: every pose is given as hand / foot
/// targets in model space and solved with two-bone IK here, so both fists stay on the lance and feet stay planted.
/// Clips: Idle, Walk (march, stride matched to the agent speed), Charge (one-shot over the telegraph through
/// "ChargeRate", last frame held through the dash). Controller: "Locomotion" 1D blend Idle -> Walk on "Speed"
/// with state speed "Rate" (EnemyLocomotionAnimator); "Charge" from Any State while bool "Charge" is set.
/// Output in Assets/_Project/Art/Characters/Hellknight. Meshes, textures, clips, controller and prefab are
/// updated in place; materials are made once (hand tuning wins).
/// </summary>
public static class HellknightModelGenerator
{
    private const string Folder = "Assets/_Project/Art/Characters/Hellknight";
    private const string PrefabPath = "Assets/_Project/Prefabs/Enemies/Hellknight.prefab";
    private const string ControllerPath = Folder + "/Hellknight.controller";
    private const int EnemyLayer = 9;
    private const float FullSpeed = 3.5f;           // NavMeshAgent speed: Walk clip stride matches it at Rate 1
    private const float ChargeLength = 0.6f;        // = telegraphTime at ChargeRate 1
    private static readonly Color EyeEmission = new(6f, 0.45f, 0.25f);
    private static readonly Color SparkColor = new(3f, 0.3f, 0.18f);
    private const float EyeFlashBoost = 5f;
    private const float EyeFlashTime = 0.15f;

    // Rig (model space: feet on the ground at y 0, +z forward, +x = his right).
    private static readonly Vector3 HipsRest = new(0f, 0.95f, 0f);
    private static readonly Vector3 TorsoPos = new(0f, 0.07f, 0f);        // hips space
    private static readonly Vector3 HeadPos = new(0f, 0.5f, 0f);          // torso space
    private static readonly Vector3 ShoulderL = new(-0.27f, 0.4f, 0f);    // torso space
    private static readonly Vector3 ShoulderR = new(0.27f, 0.4f, 0f);
    private static readonly Vector3 HipJointL = new(-0.12f, -0.06f, 0f); // hips space
    private static readonly Vector3 HipJointR = new(0.12f, -0.06f, 0f);
    private const float UpperLen = 0.33f, ForeLen = 0.33f;
    private const float ThighLen = 0.44f, ShinLen = 0.44f;
    private const float AnkleH = 0.07f;
    private const float Stride = 0.4f;              // foot travel +-Stride per step
    private static float WalkLength => 4f * Stride / FullSpeed;

    // Helmet: 8 sides, flat face at the front (eye slit + beak), slightly deeper than wide.
    private static readonly Vector2[] HelmProfile =
    {
        new(0.12f, -0.03f), new(0.15f, 0.03f), new(0.155f, 0.16f), new(0.15f, 0.25f), new(0.12f, 0.31f), new(0.06f, 0.35f), new(0f, 0.36f),
    };
    private const float HelmDepth = 1.05f;
    private const float SlitLo = 0.185f, SlitHi = 0.21f;
    private static readonly Vector3 EyePos = new(0.03f, 0.1975f, 0f); // z filled in from the helmet face

    [MenuItem("Tools/Survivors/Build Hellknight")]
    public static void Build()
    {
        EnsureFolder(Folder);
        bool freshSilver = AssetDatabase.LoadAssetAtPath<Material>(Folder + "/M_Hellknight_Silver.mat") == null;
        var silver = LitOnce(Folder, "M_Hellknight_Silver", Tex(Folder, "T_Hellknight_Silver", SilverPixel), 0.6f);
        if (freshSilver)
        {
            silver.SetColor("_SpecColor", new Color(0.55f, 0.55f, 0.58f));
            EditorUtility.SetDirty(silver);
        }
        var steel = LitOnce(Folder, "M_Hellknight_Steel", Tex(Folder, "T_Hellknight_Steel", SteelPixel), 0.35f);
        var cloth = LitOnce(Folder, "M_Hellknight_Cloth", Tex(Folder, "T_Hellknight_Cloth", ClothPixel));
        var leather = LitOnce(Folder, "M_Hellknight_Leather", Tex(Folder, "T_Hellknight_Leather", LeatherPixel));
        var blood = LitOnce(Folder, "M_Hellknight_Blood", Tex(Folder, "T_Hellknight_Blood", BloodPixel), 0.65f);
        var eyeMat = EmissiveOnce(Folder, "M_Hellknight_Eye", Tex(Folder, "T_Hellknight_Eye", EyePixel), EyeEmission);
        var hollow = UnlitOnce(Folder, "M_Hellknight_Hollow", Color.black);
        var spark = SparkOnce("M_Hellknight_EyeSpark", SparkColor);

        var hipsMesh = SaveMesh(Folder, "Hellknight_Hips", BuildHips());
        var torsoMesh = SaveMesh(Folder, "Hellknight_Torso", BuildTorso());
        var headMesh = SaveMesh(Folder, "Hellknight_Head", BuildHead());
        var eyeMesh = SaveMesh(Folder, "Hellknight_Eye", BuildEye());
        var upperL = SaveMesh(Folder, "Hellknight_UpperArmL", BuildUpperArm(-1f));
        var upperR = SaveMesh(Folder, "Hellknight_UpperArmR", BuildUpperArm(1f));
        var foreMesh = SaveMesh(Folder, "Hellknight_Forearm", BuildForearm());
        var lanceMesh = SaveMesh(Folder, "Hellknight_Lance", BuildLance());
        var thighMesh = SaveMesh(Folder, "Hellknight_Thigh", BuildThigh());
        var shinMesh = SaveMesh(Folder, "Hellknight_Shin", BuildShin());
        var footMesh = SaveMesh(Folder, "Hellknight_Foot", BuildFoot());

        ikShortfall = 0f;
        var idle = Clip("Hellknight_Idle", 2.4f, 24, true, IdlePose);
        var walk = Clip("Hellknight_Walk", WalkLength, 24, true, WalkPose);
        var charge = Clip("Hellknight_Charge", ChargeLength, 24, false, ChargePose);
        var controller = BuildController(idle, walk, charge);

        GameObject root = PrefabUtility.LoadPrefabContents(PrefabPath);
        try
        {
            // Old placeholder: capsule body, sphere eyes, box pauldrons.
            foreach (string old in new[] { "Body", "Eye", "Eye", "Pauldrons" })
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

            var hipsT = Part("Hips", model, HipsRest, Vector3.zero, hipsMesh, silver, steel, cloth, leather);
            var torsoT = Part("Torso", hipsT, TorsoPos, Vector3.zero, torsoMesh, silver, steel, cloth);
            var headT = Part("Head", torsoT, HeadPos, Vector3.zero, headMesh, silver, steel, hollow);
            var eyeT = Part("Eye", headT, EyeLocal, Vector3.zero, eyeMesh, eyeMat);
            eyeT.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var trail = EyeTrail(headT, spark);

            var armL = Part("ArmL", torsoT, ShoulderL, Vector3.zero, upperL, silver, steel);
            Part("ForearmL", armL, Vector3.down * UpperLen, Vector3.zero, foreMesh, silver, steel);
            var armR = Part("ArmR", torsoT, ShoulderR, Vector3.zero, upperR, silver, steel);
            var foreR = Part("ForearmR", armR, Vector3.down * UpperLen, Vector3.zero, foreMesh, silver, steel);
            Part("Lance", foreR, Vector3.down * ForeLen, Vector3.zero, lanceMesh, steel, leather, blood);

            foreach (float side in new[] { -1f, 1f })
            {
                string s = side < 0f ? "L" : "R";
                var leg = Part("Leg" + s, hipsT, side < 0f ? HipJointL : HipJointR, Vector3.zero, thighMesh, silver, steel);
                var shin = Part("Shin" + s, leg, Vector3.down * ThighLen, Vector3.zero, shinMesh, silver, steel);
                Part("Foot" + s, shin, Vector3.down * ShinLen, Vector3.zero, footMesh, silver, steel);
            }

            // Rest pose = first Idle frame, so the prefab looks right in the editor.
            idle.SampleAnimation(model.gameObject, 0f);

            foreach (Transform t in model.GetComponentsInChildren<Transform>(true))
                t.gameObject.layer = EnemyLayer;

            var knight = root.GetComponent<HellknightEnemy>();
            var so = new SerializedObject(knight);
            so.FindProperty("eye").objectReferenceValue = eyeT.GetComponent<Renderer>();
            so.FindProperty("eyeTrail").objectReferenceValue = trail;
            so.FindProperty("eyeColor").colorValue = EyeEmission;
            so.FindProperty("eyeFlashBoost").floatValue = EyeFlashBoost;
            so.FindProperty("eyeFlashTime").floatValue = EyeFlashTime;
            so.FindProperty("chargeClipLength").floatValue = ChargeLength;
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
        if (ikShortfall > 0.005f)
            Debug.LogWarning($"Hellknight: a hand or foot target is out of reach by {ikShortfall * 100f:F1} cm (pose constants).");
        Debug.Log("Hellknight built: " + Folder + " on " + PrefabPath);
    }

    // ---------- Helpers ----------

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

    /// <summary>Cone along <paramref name="dir"/> from <paramref name="at"/>.</summary>
    private static void Spike(LowPolyMesh m, int sub, Vector3 at, Vector3 dir, float radius, float length, int sides = 4)
    {
        var frame = Matrix4x4.TRS(at, Quaternion.FromToRotation(Vector3.up, dir.normalized), Vector3.one);
        m.Lathe(sub, new[] { V(radius, -radius * 0.5f), V(radius, 0f), V(0f, length) }, sides, frame, 45f);
    }

    /// <summary>Bent tapering tube through <paramref name="pts"/> (horns).</summary>
    private static void Tube(LowPolyMesh m, int sub, Vector3[] pts, float[] radii, int sides)
    {
        for (int i = 0; i < pts.Length - 1; i++)
        {
            Vector3 d = pts[i + 1] - pts[i];
            var frame = Matrix4x4.TRS(pts[i], Quaternion.FromToRotation(Vector3.up, d.normalized), Vector3.one);
            m.Lathe(sub, new[] { V(radii[i], -0.01f), V(radii[i + 1], d.magnitude) }, sides, frame, 0f);
        }
    }

    /// <summary>Tapering drip running down from <paramref name="top"/> along <paramref name="down"/>.</summary>
    private static void Drip(LowPolyMesh m, int sub, Vector3 top, Vector3 down, Vector3 outward, float length, float width)
    {
        Vector3 side = Vector3.Cross(outward, down).normalized * (width * 0.5f);
        Vector3 mid = top + down.normalized * (length * 0.65f);
        Vector3 tip = top + down.normalized * length;
        m.Quad(sub, mid - side * 0.8f, mid + side * 0.8f, top + side, top - side, outward);
        m.Triangle(sub, mid - side * 0.8f, mid + side * 0.8f, tip, outward);
        m.Box(sub, tip - down.normalized * width * 0.3f, Vector3.one * width * 1.1f, Quaternion.LookRotation(outward));
    }

    /// <summary>Helmet front face z at height y (flat face between lathe angles 67.5 and 112.5).</summary>
    private static float HelmFrontZ(float y) => ProfileRadius(HelmProfile, y) * Mathf.Cos(22.5f * Mathf.Deg2Rad) * HelmDepth;
    private static float HelmEdgeX(float y) => ProfileRadius(HelmProfile, y) * Mathf.Cos(67.5f * Mathf.Deg2Rad);
    private static Vector3 EyeLocal => new(EyePos.x, EyePos.y, HelmFrontZ(EyePos.y) + 0.004f);

    // ---------- Meshes ----------

    private static Mesh BuildHips()
    {
        var m = new LowPolyMesh(4); // 0 silver, 1 steel, 2 cloth, 3 leather
        var frame = Matrix4x4.Scale(new Vector3(1.15f, 1f, 0.95f));
        // Layered faulds (three flaring lames) closing under the crotch.
        m.Lathe(0, new[] { V(0.19f, 0.12f), V(0.215f, 0.03f), V(0.205f, 0.03f), V(0.24f, -0.07f), V(0.23f, -0.07f), V(0.265f, -0.17f), V(0.14f, -0.19f) }, 8, frame, 90f - 22.5f);
        // Belt + buckle.
        m.Lathe(3, new[] { V(0.2f, 0.06f), V(0.205f, 0.12f) }, 8, frame, 90f - 22.5f);
        m.Box(1, new Vector3(0f, 0.09f, 0.2f), new Vector3(0.09f, 0.08f, 0.03f), Quaternion.identity);
        Spike(m, 1, new Vector3(0f, 0.09f, 0.215f), Vector3.forward, 0.02f, 0.05f);

        // Tattered crimson tabard strips, front + back, two-sided with jagged ends.
        foreach (float z in new[] { 1f, -1f })
        {
            float zz = z * 0.235f;
            Vector3 n = Vector3.forward * z;
            Vector3 tl = new(-0.08f, 0.0f, zz), tr = new(0.08f, 0.0f, zz);
            Vector3 bl = new(-0.075f, -0.38f, zz + z * 0.04f), br = new(0.075f, -0.38f, zz + z * 0.04f);
            m.Quad(2, bl, br, tr, tl, n);
            m.Quad(2, br, bl, tl, tr, -n);
            Vector3[] teeth = { bl, new(-0.035f, -0.47f, zz + z * 0.045f), new(0f, -0.4f, zz + z * 0.042f), new(0.04f, -0.5f, zz + z * 0.046f), br };
            for (int i = 0; i < teeth.Length - 1; i += 2)
            {
                m.Triangle(2, teeth[i], teeth[i + 1], teeth[i + 2], n);
                m.Triangle(2, teeth[i + 2], teeth[i + 1], teeth[i], -n);
            }
        }
        return ToMesh(m);
    }

    private static Mesh BuildTorso()
    {
        var m = new LowPolyMesh(3); // 0 silver, 1 steel, 2 cloth
        Vector2[] breast = { V(0.19f, -0.04f), V(0.2f, 0.05f), V(0.235f, 0.17f), V(0.26f, 0.3f), V(0.25f, 0.38f), V(0.2f, 0.44f), V(0.11f, 0.49f), V(0f, 0.5f) };
        var frame = Matrix4x4.Scale(new Vector3(1.3f, 1f, 0.85f));
        m.Lathe(0, breast, 8, frame, 90f); // a vertex at the front = keel ridge down the breastplate

        // Black steel abdomen lames.
        foreach (float y in new[] { 0.0f, 0.075f })
            m.Lathe(1, new[] { V(ProfileRadius(breast, y) + 0.01f, y), V(ProfileRadius(breast, y + 0.035f) + 0.01f, y + 0.035f) }, 8, frame, 90f);

        // Gorget + spiked collar around the back.
        m.Lathe(0, new[] { V(0.15f, 0.42f), V(0.165f, 0.47f), V(0.135f, 0.53f), V(0.11f, 0.545f) }, 8, Matrix4x4.identity, 90f);
        for (int i = 0; i < 5; i++)
        {
            float a = 200f + i * 35f;
            Vector3 dir = LatheDir(a);
            Spike(m, 1, dir * 0.14f + Vector3.up * 0.49f, (dir * 0.55f + Vector3.up).normalized, 0.022f, i == 2 ? 0.16f : 0.12f);
        }

        // Chest sigil: an inverted black-steel spike over the keel.
        float fz = ProfileRadius(breast, 0.3f) * 0.85f;
        m.Triangle(1, new Vector3(-0.09f, 0.36f, fz - 0.01f), new Vector3(0.09f, 0.36f, fz - 0.01f), new Vector3(0f, 0.14f, ProfileRadius(breast, 0.14f) * 0.85f + 0.012f), Vector3.forward);
        m.Triangle(1, new Vector3(-0.09f, 0.36f, fz - 0.01f), new Vector3(0f, 0.36f, fz + 0.014f), new Vector3(0f, 0.14f, ProfileRadius(breast, 0.14f) * 0.85f + 0.012f), new Vector3(-1f, 0f, 1f));
        m.Triangle(1, new Vector3(0.09f, 0.36f, fz - 0.01f), new Vector3(0f, 0.36f, fz + 0.014f), new Vector3(0f, 0.14f, ProfileRadius(breast, 0.14f) * 0.85f + 0.012f), new Vector3(1f, 0f, 1f));

        // Tattered crimson cape hanging from the shoulders, two-sided.
        float[] ys = { 0.44f, 0.12f, -0.22f, -0.56f };
        float[] zs = { -0.2f, -0.245f, -0.29f, -0.35f };
        float[] hw = { 0.25f, 0.29f, 0.32f, 0.35f };
        const int cols = 5;
        var rng = new System.Random(3);
        float[] jag = new float[cols + 1];
        for (int c = 0; c <= cols; c++)
            jag[c] = (float)rng.NextDouble() * 0.12f;
        Vector3 C(int row, int col)
        {
            float x = Mathf.Lerp(-hw[row], hw[row], (float)col / cols);
            float bow = 0.04f * (1f - Mathf.Pow(2f * col / cols - 1f, 2f));
            float y = ys[row] - (row == ys.Length - 1 ? jag[col] : 0f);
            return new Vector3(x, y, zs[row] - bow);
        }
        for (int row = 0; row < ys.Length - 1; row++)
        for (int col = 0; col < cols; col++)
        {
            Vector3 bl = C(row + 1, col), br = C(row + 1, col + 1), tr = C(row, col + 1), tl = C(row, col);
            m.Quad(2, bl, br, tr, tl, Vector3.back);
            m.Quad(2, br, bl, tl, tr, Vector3.forward);
        }
        for (int col = 0; col < cols; col++)
        {
            Vector3 a = C(ys.Length - 1, col), b = C(ys.Length - 1, col + 1);
            Vector3 tip = (a + b) * 0.5f + new Vector3(0f, -0.1f - 0.06f * (col % 2), -0.01f);
            m.Triangle(2, a, b, tip, Vector3.back);
            m.Triangle(2, b, a, tip, Vector3.forward);
        }
        return ToMesh(m);
    }

    private static Mesh BuildHead()
    {
        var m = new LowPolyMesh(3); // 0 silver, 1 steel, 2 hollow
        m.Lathe(0, HelmProfile, 8, Matrix4x4.Scale(new Vector3(1f, 1f, HelmDepth)), 67.5f);

        // Narrow eye slit across the flat front face.
        float ex = HelmEdgeX(SlitHi) - 0.004f;
        m.Quad(2, new Vector3(-ex, SlitLo, HelmFrontZ(SlitLo) + 0.002f), new Vector3(ex, SlitLo, HelmFrontZ(SlitLo) + 0.002f),
               new Vector3(ex, SlitHi, HelmFrontZ(SlitHi) + 0.002f), new Vector3(-ex, SlitHi, HelmFrontZ(SlitHi) + 0.002f), Vector3.forward);
        // Brow ridge over the slit.
        m.Box(1, new Vector3(0f, SlitHi + 0.012f, HelmFrontZ(SlitHi) + 0.008f), new Vector3(ex * 2f + 0.02f, 0.016f, 0.02f), Quaternion.Euler(-12f, 0f, 0f));

        // Sharp beaked visor below the slit, with breathing slits.
        Vector3 T = new(0f, SlitLo - 0.006f, HelmFrontZ(SlitLo));
        Vector3 P = new(0f, 0.085f, HelmFrontZ(0.085f) + 0.09f);
        Vector3 B = new(0f, -0.02f, HelmFrontZ(-0.02f) + 0.01f);
        foreach (float side in new[] { -1f, 1f })
        {
            Vector3 L = new(side * HelmEdgeX(0.1f), 0.1f, HelmFrontZ(0.1f));
            Vector3 outward = new(side, 0f, 1f);
            m.Triangle(0, T, P, L, outward + Vector3.up * 0.3f);
            m.Triangle(0, P, B, L, outward - Vector3.up * 0.3f);
            Vector3 n = Vector3.Cross(B - P, L - P).normalized;
            if (Vector3.Dot(n, outward) < 0f)
                n = -n;
            Vector3 along = (L - P).normalized;
            Vector3 across = Vector3.Cross(n, along).normalized;
            for (int k = 0; k < 3; k++)
            {
                Vector3 c = Vector3.Lerp(Vector3.Lerp(P, B, 0.25f + 0.2f * k), L, 0.4f) + n * 0.003f;
                Vector3 a = along * 0.02f, b = across * 0.005f;
                m.Quad(2, c - a - b, c + a - b, c + a + b, c - a + b, n);
            }
        }

        // Crest of black blades along the top.
        float[] cz = { 0.08f, 0.02f, -0.05f, -0.11f };
        float[] cy = { 0.33f, 0.355f, 0.35f, 0.31f };
        float[] ch = { 0.12f, 0.17f, 0.14f, 0.09f };
        for (int i = 0; i < cz.Length; i++)
        {
            var frame = Matrix4x4.TRS(new Vector3(0f, cy[i], cz[i]), Quaternion.Euler(-20f, 0f, 0f), new Vector3(0.28f, 1f, 1f));
            m.Lathe(1, new[] { V(0.055f, -0.02f), V(0.055f, 0f), V(0f, ch[i]) }, 4, frame, 45f);
        }

        // Curved black horns sweeping out, up and back.
        foreach (float s in new[] { -1f, 1f })
        {
            Tube(m, 1, new[]
            {
                new Vector3(s * 0.12f, 0.22f, 0f), new Vector3(s * 0.23f, 0.27f, -0.02f), new Vector3(s * 0.3f, 0.36f, -0.06f),
                new Vector3(s * 0.32f, 0.48f, -0.12f), new Vector3(s * 0.29f, 0.57f, -0.2f),
            }, new[] { 0.045f, 0.038f, 0.03f, 0.018f, 0f }, 5);
            m.Lathe(1, new[] { V(0.05f, -0.015f), V(0.055f, 0.015f) }, 6,
                    Matrix4x4.TRS(new Vector3(s * 0.135f, 0.225f, 0f), Quaternion.FromToRotation(Vector3.up, new Vector3(s, 0.45f, 0f).normalized), Vector3.one), 0f);
        }

        // Steel rim at the bottom edge of the helm.
        m.Lathe(1, new[] { V(0.125f, -0.035f), V(0.135f, 0.0f) }, 8, Matrix4x4.Scale(new Vector3(1f, 1f, HelmDepth)), 67.5f);
        return ToMesh(m);
    }

    /// <summary>The red eye behind the slit (own renderer: HellknightEnemy flashes it).</summary>
    private static Mesh BuildEye()
    {
        var m = new LowPolyMesh(1);
        Vector3 c = new(0f, 0f, 0.004f);
        Vector3[] ring = { new(0f, 0.012f, 0f), new(0.02f, 0f, 0f), new(0f, -0.012f, 0f), new(-0.02f, 0f, 0f) };
        m.Fan(0, c, ring, Vector3.forward);
        return ToMesh(m);
    }

    /// <summary>Arm space: shoulder at the origin, upper arm along -y, front +z (opposite the elbow).</summary>
    private static Mesh BuildUpperArm(float side)
    {
        var m = new LowPolyMesh(2); // 0 silver, 1 steel
        m.Lathe(0, new[] { V(0.06f, 0.02f), V(0.072f, -0.06f), V(0.065f, -0.28f), V(0.06f, -0.32f) }, 6, Matrix4x4.identity, 0f);

        // Big layered pauldron + three spikes.
        var frame = Matrix4x4.TRS(new Vector3(side * 0.02f, 0f, 0f), Quaternion.FromToRotation(Vector3.up, new Vector3(side * 0.75f, 1f, 0f).normalized), new Vector3(1f, 1f, 1.1f));
        m.Lathe(0, new[] { V(0.17f, -0.12f), V(0.18f, -0.06f), V(0.15f, 0.03f), V(0.09f, 0.09f), V(0f, 0.11f) }, 7, frame, 0f);
        m.Lathe(1, new[] { V(0.183f, -0.13f), V(0.188f, -0.085f) }, 7, frame, 0f);
        m.Lathe(0, new[] { V(0.15f, -0.2f), V(0.165f, -0.14f), V(0.15f, -0.13f) }, 7, frame, 0f);
        float[] ang = { 90f, 20f, 160f };
        float[] len = { 0.17f, 0.12f, 0.11f };
        for (int i = 0; i < ang.Length; i++)
        {
            Vector3 d = LatheDir(ang[i]);
            Vector3 at = frame.MultiplyPoint3x4(d * 0.1f + Vector3.up * 0.06f);
            Vector3 dir = frame.MultiplyVector((d * 0.45f + Vector3.up).normalized);
            Spike(m, 1, at, dir, 0.025f, len[i]);
        }

        // Couter (elbow) with a spike pointing back.
        m.Lathe(1, new[] { V(0.068f, -0.29f), V(0.075f, -0.33f), V(0.06f, -0.36f) }, 6, Matrix4x4.identity, 0f);
        Spike(m, 1, new Vector3(0f, -UpperLen, -0.055f), Vector3.back, 0.022f, 0.1f);
        return ToMesh(m);
    }

    /// <summary>Forearm space: elbow at the origin, along -y, grip (fist centre) at -ForeLen.</summary>
    private static Mesh BuildForearm()
    {
        var m = new LowPolyMesh(2); // 0 silver, 1 steel
        m.Lathe(0, new[] { V(0.055f, 0.01f), V(0.058f, -0.18f), V(0.07f, -0.24f), V(0.076f, -0.27f) }, 6, Matrix4x4.identity, 0f);
        m.Lathe(1, new[] { V(0.05f, -0.26f), V(0.055f, -0.285f) }, 6, Matrix4x4.identity, 0f);
        m.Box(0, new Vector3(0f, -ForeLen, 0.005f), new Vector3(0.1f, 0.1f, 0.095f), Quaternion.identity);
        for (int k = 0; k < 4; k++)
            Spike(m, 1, new Vector3((k - 1.5f) * 0.022f, -ForeLen - 0.03f, 0.045f), new Vector3(0f, -0.3f, 1f), 0.009f, 0.035f, 3);
        return ToMesh(m);
    }

    /// <summary>Lance space: grip at the origin, tip along +y. Leather grip, black vamplate, long fluted blood-red point.</summary>
    private static Mesh BuildLance()
    {
        var m = new LowPolyMesh(3); // 0 steel, 1 leather, 2 blood
        var id = Matrix4x4.identity;
        m.Lathe(0, new[] { V(0f, -0.78f), V(0.035f, -0.74f), V(0.035f, -0.68f) }, 6, id, 0f);                // butt cap
        m.Lathe(1, new[] { V(0.03f, -0.69f), V(0.028f, 0.0f), V(0.03f, 0.5f) }, 6, id, 0f);                  // grip shaft
        foreach (float y in new[] { -0.45f, -0.2f, 0.2f })
            m.Lathe(0, new[] { V(0.036f, y), V(0.036f, y + 0.03f) }, 6, id, 0f);                              // grip rings
        m.Lathe(0, new[] { V(0.03f, 0.46f), V(0.17f, 0.5f), V(0.16f, 0.53f), V(0.06f, 0.74f) }, 8, id, 22.5f); // vamplate
        for (int k = 0; k < 4; k++)
        {
            Vector3 d = LatheDir(22.5f + k * 90f);
            Spike(m, 0, d * 0.15f + Vector3.up * 0.52f, (d * 0.5f + Vector3.up).normalized, 0.02f, 0.09f, 3);
        }

        // Fluted, twisted blood-red point: six-pointed star rings turning 150 degrees to the tip.
        const int rings = 9, pts = 12;
        const float y0 = 0.72f, y1 = 2.2f, r0 = 0.07f;
        Vector3 Pt(int i, int j)
        {
            float t = (float)i / rings;
            float r = r0 * (1f - t) * (j % 2 == 0 ? 1f : 0.6f);
            float a = (j * 360f / pts + t * 150f) * Mathf.Deg2Rad;
            return new Vector3(Mathf.Cos(a) * r, Mathf.Lerp(y0, y1, t), Mathf.Sin(a) * r);
        }
        for (int i = 0; i < rings; i++)
        for (int j = 0; j < pts; j++)
        {
            Vector3 bl = Pt(i, j), br = Pt(i, (j + 1) % pts), tr = Pt(i + 1, (j + 1) % pts), tl = Pt(i + 1, j);
            Vector3 c = (bl + br + tr + tl) * 0.25f;
            Vector3 outward = new(c.x, 0f, c.z);
            if (i == rings - 1)
                m.Triangle(2, bl, br, tr, outward);
            else
                m.Quad(2, bl, br, tr, tl, outward);
        }
        // Blood running back down over the vamplate.
        var rng = new System.Random(9);
        for (int k = 0; k < 5; k++)
        {
            float a = k * 72f + (float)rng.NextDouble() * 30f;
            Vector3 d = LatheDir(a);
            Drip(m, 2, d * 0.065f + Vector3.up * 0.76f, (Vector3.down * 3f + d).normalized, d, 0.12f + 0.08f * (float)rng.NextDouble(), 0.02f);
        }
        return ToMesh(m);
    }

    private static Mesh BuildThigh()
    {
        var m = new LowPolyMesh(2);
        m.Lathe(0, new[] { V(0.075f, 0.03f), V(0.09f, -0.05f), V(0.08f, -0.3f), V(0.068f, -0.4f) }, 6, Matrix4x4.identity, 0f);
        // Poleyn (knee cop) + knee spike, at the front (+z, knee side).
        m.Lathe(0, new[] { V(0.075f, 0f), V(0.065f, 0.04f), V(0f, 0.065f) }, 6, Matrix4x4.TRS(new Vector3(0f, -ThighLen, 0.03f), Quaternion.Euler(90f, 0f, 0f), Vector3.one), 0f);
        Spike(m, 1, new Vector3(0f, -ThighLen, 0.09f), new Vector3(0f, 0.25f, 1f), 0.02f, 0.08f);
        return ToMesh(m);
    }

    private static Mesh BuildShin()
    {
        var m = new LowPolyMesh(2);
        m.Lathe(0, new[] { V(0.062f, 0.0f), V(0.07f, -0.1f), V(0.06f, -0.3f), V(0.052f, -0.38f) }, 6, Matrix4x4.identity, 0f);
        Spike(m, 1, new Vector3(0f, -0.12f, 0.06f), new Vector3(0f, 0.35f, 1f), 0.015f, 0.05f, 3);
        return ToMesh(m);
    }

    /// <summary>Foot space: ankle at the origin, sole on the ground at y -AnkleH, pointed sabaton toward +z.</summary>
    private static Mesh BuildFoot()
    {
        var m = new LowPolyMesh(2);
        m.Lathe(0, new[] { V(0.06f, 0.03f), V(0.07f, -0.03f) }, 6, Matrix4x4.identity, 0f);
        m.Box(0, new Vector3(0f, -AnkleH * 0.5f, -0.01f), new Vector3(0.11f, AnkleH, 0.17f), Quaternion.identity);
        Vector3 tip = new(0f, -AnkleH + 0.012f, 0.26f);
        Vector3 tl = new(-0.055f, 0f, 0.075f), tr = new(0.055f, 0f, 0.075f);
        Vector3 bl = new(-0.055f, -AnkleH, 0.075f), br = new(0.055f, -AnkleH, 0.075f);
        m.Triangle(0, tl, tr, tip, Vector3.up + Vector3.forward * 0.4f);
        m.Triangle(0, tl, bl, tip, Vector3.left);
        m.Triangle(0, tr, br, tip, Vector3.right);
        m.Triangle(0, bl, br, tip, Vector3.down);
        Spike(m, 1, new Vector3(0f, -0.01f, -0.09f), Vector3.back, 0.015f, 0.06f, 3); // heel spur
        return ToMesh(m);
    }

    // ---------- Eye trail ----------

    private static ParticleSystem EyeTrail(Transform head, Material mat)
    {
        var t = head.Find("EyeTrail");
        var go = t != null ? t.gameObject : new GameObject("EyeTrail");
        go.transform.SetParent(head, false);
        go.transform.localPosition = EyeLocal + new Vector3(0f, 0.005f, 0.01f);
        go.transform.localRotation = Quaternion.identity;
        var ps = go.GetComponent<ParticleSystem>();
        if (ps == null)
            ps = go.AddComponent<ParticleSystem>();

        var main = ps.main;
        main.duration = 1f;
        main.loop = true;
        main.playOnAwake = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 0.9f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.02f, 0.08f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.025f, 0.045f);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.25f, 0.2f), new Color(1f, 0.55f, 0.45f));
        main.gravityModifier = -0.3f; // rises
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.scalingMode = ParticleSystemScalingMode.Hierarchy;
        main.maxParticles = 30;

        var emission = ps.emission;
        emission.rateOverTime = 12f;
        emission.rateOverDistance = 10f; // longer trail while dashing

        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.01f;

        var size = ps.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));

        var r = go.GetComponent<ParticleSystemRenderer>();
        r.renderMode = ParticleSystemRenderMode.Billboard;
        r.sharedMaterial = mat;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
        return ps;
    }

    private static Material SparkOnce(string name, Color c)
    {
        string path = $"{Folder}/{name}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m != null)
            return m;
        m = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit")) { name = name };
        AssetDatabase.CreateAsset(m, path);
        m.SetColor("_BaseColor", c);
        EditorUtility.SetDirty(m);
        return m;
    }

    // ---------- Posing: model-space targets -> two-bone IK -> local rotations ----------

    private sealed class KPose
    {
        public Vector3 HipsPos = HipsRest, HipsEuler, TorsoEuler, HeadLook;
        public Vector3 FootL = new(-0.15f, AnkleH, 0.02f), FootR = new(0.15f, AnkleH, 0.02f);
        public float FootYawL, FootYawR;
        public Vector3 HandR = new(0.36f, 0.98f, 0.12f), HandL = new(-0.34f, 0.82f, 0.06f);
        // Upright, leaning out to his right: a lance leaning forward lines up with the steep camera and vanishes.
        public Vector3 LanceDir = new Vector3(0.36f, 0.93f, 0.06f).normalized;
        public float LeftOnLance;           // 0 free hand, 1 left fist on the lance
        public float LeftLanceT = 0.36f;    // metres along the lance in front of the right fist
        public Vector3 PoleL = new(-0.4f, -0.2f, -1f), PoleR = new(0.5f, -0.2f, -1f);
    }

    private static float ikShortfall;
    private static readonly Dictionary<string, Vector3> lastEuler = new();

    private static AnimationClip Clip(string name, float length, int samples, bool loop, System.Action<float, ClipSampler> fn)
    {
        lastEuler.Clear();
        return SaveClip(Folder, name, length, samples, loop, fn);
    }

    /// <summary>Euler keys stay continuous between samples (no 360 flips, no gimbal-alias jumps).</summary>
    private static void RotQ(ClipSampler s, string path, Quaternion q)
    {
        Vector3 e = q.eulerAngles;
        Vector3 alt = new(180f - e.x, e.y + 180f, e.z + 180f);
        if (lastEuler.TryGetValue(path, out Vector3 prev))
        {
            e = Near(e, prev);
            alt = Near(alt, prev);
            if ((alt - prev).sqrMagnitude < (e - prev).sqrMagnitude)
                e = alt;
        }
        else
        {
            e = Near(e, Vector3.zero);
            alt = Near(alt, Vector3.zero);
            if (alt.sqrMagnitude < e.sqrMagnitude)
                e = alt;
        }
        lastEuler[path] = e;
        s.Rot(path, e);
    }

    private static Vector3 Near(Vector3 v, Vector3 prev) => new(
        v.x + 360f * Mathf.Round((prev.x - v.x) / 360f),
        v.y + 360f * Mathf.Round((prev.y - v.y) / 360f),
        v.z + 360f * Mathf.Round((prev.z - v.z) / 360f));

    /// <summary>Segment rotation: local -y along <paramref name="dir"/>, local +z toward <paramref name="front"/>.</summary>
    private static Quaternion SegRot(Vector3 dir, Vector3 front)
    {
        Vector3 y = -dir.normalized;
        Vector3 z = Vector3.ProjectOnPlane(front, y);
        if (z.sqrMagnitude < 1e-6f)
            z = Vector3.ProjectOnPlane(Vector3.forward, y);
        return Quaternion.LookRotation(z.normalized, y);
    }

    /// <summary>Two-bone IK in model space. frontSign -1: segment fronts face away from the joint (arms), +1: toward it (knees).</summary>
    private static void SolveLimb(Vector3 root, Vector3 target, Vector3 pole, float a, float b, float frontSign,
                                  out Quaternion upper, out Quaternion lower)
    {
        Vector3 d = target - root;
        float reach = (a + b) * 0.999f;
        if (d.magnitude > reach)
            ikShortfall = Mathf.Max(ikShortfall, d.magnitude - reach);
        float dist = Mathf.Clamp(d.magnitude, 0.02f, reach);
        Vector3 dh = d.normalized;
        Vector3 perp = Vector3.ProjectOnPlane(pole, dh);
        perp = perp.sqrMagnitude > 1e-6f ? perp.normalized : Vector3.Cross(dh, Vector3.right).normalized;
        float cosA = Mathf.Clamp((a * a + dist * dist - b * b) / (2f * a * dist), -1f, 1f);
        float sinA = Mathf.Sqrt(1f - cosA * cosA);
        Vector3 joint = root + a * (cosA * dh + sinA * perp);
        Vector3 end = root + dh * dist;
        upper = SegRot(joint - root, perp * frontSign);
        lower = SegRot(end - joint, perp * frontSign);
    }

    private static void Apply(KPose p, ClipSampler s)
    {
        Quaternion hipsRot = Quaternion.Euler(p.HipsEuler);
        Matrix4x4 hipsM = Matrix4x4.TRS(p.HipsPos, hipsRot, Vector3.one);
        Quaternion torsoLocal = Quaternion.Euler(p.TorsoEuler);
        Quaternion torsoRot = hipsRot * torsoLocal;
        Matrix4x4 torsoM = hipsM * Matrix4x4.TRS(TorsoPos, torsoLocal, Vector3.one);

        s.Pos("Hips", p.HipsPos);
        RotQ(s, "Hips", hipsRot);
        RotQ(s, "Hips/Torso", torsoLocal);
        RotQ(s, "Hips/Torso/Head", Quaternion.Inverse(torsoRot) * Quaternion.Euler(p.HeadLook));

        // Right arm: fist on the lance grip.
        Vector3 lanceDir = p.LanceDir.normalized;
        SolveLimb(torsoM.MultiplyPoint3x4(ShoulderR), p.HandR, p.PoleR, UpperLen, ForeLen, -1f, out Quaternion uR, out Quaternion fR);
        RotQ(s, "Hips/Torso/ArmR", Quaternion.Inverse(torsoRot) * uR);
        RotQ(s, "Hips/Torso/ArmR/ForearmR", Quaternion.Inverse(uR) * fR);
        Vector3 lanceHint = Mathf.Abs(Vector3.Dot(lanceDir, Vector3.up)) < 0.95f ? Vector3.up : Vector3.forward;
        Quaternion lanceRot = Quaternion.LookRotation(Vector3.ProjectOnPlane(lanceHint, lanceDir).normalized, lanceDir);
        RotQ(s, "Hips/Torso/ArmR/ForearmR/Lance", Quaternion.Inverse(fR) * lanceRot);

        // Left arm: free hand, or the fist slides onto the lance in front of the right one (within reach).
        Vector3 shoulderL = torsoM.MultiplyPoint3x4(ShoulderL);
        Vector3 handL = p.HandL;
        if (p.LeftOnLance > 0f)
        {
            float t = p.LeftLanceT;
            Vector3 onLance = p.HandR + lanceDir * t;
            for (int k = 0; k < 20 && (onLance - shoulderL).magnitude > (UpperLen + ForeLen) * 0.97f && t > 0.16f; k++)
            {
                t -= 0.02f;
                onLance = p.HandR + lanceDir * t;
            }
            handL = Vector3.Lerp(p.HandL, onLance, p.LeftOnLance);
        }
        SolveLimb(shoulderL, handL, p.PoleL, UpperLen, ForeLen, -1f, out Quaternion uL, out Quaternion fL);
        RotQ(s, "Hips/Torso/ArmL", Quaternion.Inverse(torsoRot) * uL);
        RotQ(s, "Hips/Torso/ArmL/ForearmL", Quaternion.Inverse(uL) * fL);

        // Legs: knees forward, feet flat.
        foreach (bool left in new[] { true, false })
        {
            string sd = left ? "L" : "R";
            Vector3 hip = hipsM.MultiplyPoint3x4(left ? HipJointL : HipJointR);
            Vector3 foot = left ? p.FootL : p.FootR;
            float yaw = left ? p.FootYawL : p.FootYawR;
            Quaternion footRot = Quaternion.Euler(0f, yaw, 0f);
            SolveLimb(hip, foot, footRot * new Vector3(left ? -0.15f : 0.15f, 0f, 1f), ThighLen, ShinLen, 1f, out Quaternion thigh, out Quaternion shin);
            RotQ(s, "Hips/Leg" + sd, Quaternion.Inverse(hipsRot) * thigh);
            RotQ(s, $"Hips/Leg{sd}/Shin{sd}", Quaternion.Inverse(thigh) * shin);
            RotQ(s, $"Hips/Leg{sd}/Shin{sd}/Foot{sd}", Quaternion.Inverse(shin) * footRot);
        }
    }

    private static void IdlePose(float u, ClipSampler s)
    {
        float ph = u * Mathf.PI * 2f, sn = Mathf.Sin(ph);
        var p = new KPose();
        p.HipsPos = HipsRest + Vector3.down * (0.008f * (0.5f + 0.5f * sn));
        p.TorsoEuler = new Vector3(2f + 1.2f * sn, 1.5f * Mathf.Sin(ph + 1f), 0f);
        p.HeadLook = new Vector3(3f + 2f * Mathf.Sin(ph + 1f), 5f * Mathf.Sin(ph + 0.4f), 0f);
        p.HandR += new Vector3(0f, 0.01f * sn, 0.008f * Mathf.Sin(ph + 0.5f));
        p.HandL += new Vector3(0f, 0.008f * sn, 0.01f * Mathf.Sin(ph + 2f));
        p.LanceDir = Quaternion.Euler(1.5f * Mathf.Sin(ph + 0.8f), 0f, 0f) * p.LanceDir;
        Apply(p, s);
    }

    /// <summary>Heavy march: planted feet travel back at the agent speed, swing forward with a lift; left arm swings, right carries the lance.</summary>
    private static void WalkPose(float u, ClipSampler s)
    {
        float ph = u * Mathf.PI * 2f;
        var p = new KPose();
        Vector3 Foot(float phase, float x)
        {
            float q = Mathf.Repeat(u + phase, 1f);
            if (q < 0.5f)
                return new Vector3(x, AnkleH, Stride - 4f * Stride * q);
            float w = (q - 0.5f) / 0.5f;
            return new Vector3(x, AnkleH + 0.15f * Mathf.Sin(Mathf.PI * w), -Stride + 2f * Stride * Mathf.SmoothStep(0f, 1f, w));
        }
        p.FootL = Foot(0f, -0.15f);
        p.FootR = Foot(0.5f, 0.15f);
        p.HipsPos = new Vector3(0f, 0.915f + 0.022f * -Mathf.Cos(4f * ph), 0.02f);
        p.HipsEuler = new Vector3(3f, 6f * Mathf.Cos(ph), 2.5f * Mathf.Sin(ph));
        p.TorsoEuler = new Vector3(6f + 1.5f * Mathf.Cos(4f * ph), -8f * Mathf.Cos(ph), -2f * Mathf.Sin(ph));
        p.HeadLook = new Vector3(2f + 1.5f * Mathf.Cos(4f * ph), 0f, 0f);
        float swing = p.FootR.z / Stride; // left arm swings with the right leg
        p.HandL = new Vector3(-0.34f, 0.84f + 0.04f * Mathf.Max(0f, swing), 0.06f + 0.2f * swing);
        p.HandR = new Vector3(0.36f, 0.98f + 0.015f * -Mathf.Cos(4f * ph), 0.14f + 0.035f * Mathf.Sin(ph));
        p.LanceDir = Quaternion.Euler(3f * Mathf.Sin(ph), 0f, 0f) * p.LanceDir;
        Apply(p, s);
    }

    /// <summary>
    /// Telegraph wind-up: steps into a wide stance, lowers the lance at the player, grabs it with the left
    /// fist too, hunches forward; trembles at the end. Last frame is held through the dash.
    /// </summary>
    private static void ChargePose(float u, ClipSampler s)
    {
        float e = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(u / 0.5f));
        float grip = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.15f, 0.6f, u));
        float shake = Mathf.Sin(u * 95f) * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.45f, 1f, u));
        var rest = new KPose();
        var p = new KPose();
        float hop = 0.07f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(u / 0.45f));
        p.HipsPos = Vector3.Lerp(rest.HipsPos, new Vector3(0f, 0.85f, -0.04f), e);
        p.HipsEuler = Vector3.Lerp(Vector3.zero, new Vector3(6f, 10f, 0f), e);
        p.TorsoEuler = Vector3.Lerp(new Vector3(2f, 0f, 0f), new Vector3(17f, 12f, 1.2f * shake), e);
        p.HeadLook = Vector3.Lerp(new Vector3(3f, 0f, 0f), new Vector3(-5f + 1f * shake, 0f, 0f), e);
        p.FootL = Vector3.Lerp(rest.FootL, new Vector3(-0.17f, AnkleH, 0.27f), e) + Vector3.up * hop;
        p.FootR = Vector3.Lerp(rest.FootR, new Vector3(0.21f, AnkleH, -0.3f), e) + Vector3.up * hop * 0.6f;
        p.FootYawR = 25f * e;
        p.HandR = Vector3.Lerp(rest.HandR, new Vector3(0.16f, 0.98f, 0.16f), e) + new Vector3(0f, 0.004f * shake, 0f);
        p.LanceDir = Vector3.Slerp(rest.LanceDir, new Vector3(-0.2f, -0.04f, 1f).normalized, e);
        p.LeftOnLance = grip;
        p.HandL = rest.HandL;
        p.PoleL = Vector3.Lerp(rest.PoleL, new Vector3(-1f, -0.5f, -0.3f), e);
        p.PoleR = Vector3.Lerp(rest.PoleR, new Vector3(0.7f, -0.3f, -1f), e);
        Apply(p, s);
    }

    private static AnimatorController BuildController(AnimationClip idle, AnimationClip walk, AnimationClip charge)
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
        controller.AddParameter("Charge", AnimatorControllerParameterType.Bool);
        controller.AddParameter(new AnimatorControllerParameter { name = "ChargeRate", type = AnimatorControllerParameterType.Float, defaultFloat = 1f });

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
        AnimatorState chargeState = sm.AddState("Charge");
        chargeState.motion = charge;
        chargeState.speedParameter = "ChargeRate";
        chargeState.speedParameterActive = true;

        AnimatorStateTransition toCharge = sm.AddAnyStateTransition(chargeState);
        toCharge.AddCondition(AnimatorConditionMode.If, 0f, "Charge");
        toCharge.hasExitTime = false;
        toCharge.duration = 0.05f;
        toCharge.canTransitionToSelf = false;

        AnimatorStateTransition back = chargeState.AddTransition(loco);
        back.AddCondition(AnimatorConditionMode.IfNot, 0f, "Charge");
        back.hasExitTime = false;
        back.duration = 0.25f;

        EditorUtility.SetDirty(controller);
        return controller;
    }

    // ---------- 16 px textures ----------

    private static Color SilverPixel(int x, int y, System.Random r)
    {
        // Polished plate: bright cool silver, a light band, dark scratches.
        var c = new Color(0.74f, 0.75f, 0.79f) * Pick(r, 0.94f, 1f, 1f, 1.04f);
        if (y == 12 || y == 13) c = new Color(0.88f, 0.89f, 0.92f);             // polish band
        if ((x + y * 3) % 11 == 0) c *= 0.85f;                                  // scratch
        if (r.NextDouble() < 0.012) c = new Color(0.5f, 0.49f, 0.5f);           // dent
        c.a = 1f;
        return c;
    }

    private static Color SteelPixel(int x, int y, System.Random r)
    {
        var c = new Color(0.12f, 0.12f, 0.13f) * Pick(r, 0.85f, 1f, 1.15f);
        if (y >= 14) c = new Color(0.3f, 0.3f, 0.32f);                         // worn edge
        if (r.NextDouble() < 0.06) c = new Color(0.3f, 0.06f, 0.05f);          // dried blood
        c.a = 1f;
        return c;
    }

    private static Color ClothPixel(int x, int y, System.Random r)
    {
        var c = new Color(0.42f, 0.04f, 0.05f) * Pick(r, 0.85f, 1f, 1f, 1.1f);
        if (x % 5 == 0) c *= 0.7f;                                              // fold
        if (r.NextDouble() < 0.05) c = new Color(0.12f, 0.02f, 0.02f);          // burn hole
        c.a = 1f;
        return c;
    }

    private static Color LeatherPixel(int x, int y, System.Random r)
    {
        var c = new Color(0.18f, 0.1f, 0.07f) * Pick(r, 0.85f, 1f, 1.1f);
        if ((x + y) % 4 == 0) c *= 0.7f;                                        // wrap
        c.a = 1f;
        return c;
    }

    private static Color BloodPixel(int x, int y, System.Random r)
    {
        var c = new Color(0.45f, 0.02f, 0.03f) * Pick(r, 0.8f, 1f, 1.1f);
        if (x % 4 == 1) c = new Color(0.65f, 0.05f, 0.06f);                     // wet streak
        if (r.NextDouble() < 0.06) c = new Color(0.15f, 0.0f, 0.01f);           // clot
        c.a = 1f;
        return c;
    }

    private static Color EyePixel(int x, int y, System.Random r)
    {
        // Emission map: red with a hot centre.
        float d = Mathf.Max(Mathf.Abs(x - 7.5f), Mathf.Abs(y - 7.5f));
        var c = d < 3f ? new Color(1f, 0.55f, 0.45f) : new Color(1f, Pick(r, 0.08f, 0.14f), 0.08f);
        c.a = 1f;
        return c;
    }
}
