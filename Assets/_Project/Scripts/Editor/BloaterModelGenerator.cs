using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

/// <summary>
/// Menu Tools/Survivors/Build Bloater. Brimstone Bloater look "Hellfire Friar" (user 2026-12-02):
/// a demon monk swollen like a barrel, charred sackcloth robe, belly bound with three iron bands
/// (rivets, spikes on the top band) like a giant censer, glowing ember tears in the robe and a hot
/// line peeking under the straining bands. Small hood with a charred face, ember eyes, a stitched-shut
/// glowing mouth that leaks smoke, two stubby horns through the hood. Stubby sleeves with clawed
/// hands, stubby hoof feet under the ragged hem, a small censer swinging from the middle band.
/// Same footprint as the old capsule (~1.1 m wide, ~1.55 m tall). Low poly, faceted, 16 px
/// point-filtered textures, URP Simple Lit; glowing parts = one HDR emission material whose
/// emission BloaterEnemy flares up during the fuse (emberColor x emberBoost).
/// Rig (paths relative to Model, the Animator): Body, Body/Head, Body/ArmL, Body/ArmR, Body/Censer,
/// FootL, FootR. Clips: Idle (breathing), Walk (waddle), Fuse (trembling swell, arms up).
/// Controller: "Locomotion" = 1D blend Idle -> Walk on "Speed", state speed "Rate"
/// (EnemyLocomotionAnimator); "Fuse" state from Any State while bool "Fuse" is set (BloaterEnemy).
/// Output in Assets/_Project/Art/Characters/Bloater. Meshes, textures, clips, controller and prefab
/// are updated in place; materials are made once (hand tuning wins).
/// </summary>
public static class BloaterModelGenerator
{
    private const string Folder = "Assets/_Project/Art/Characters/Bloater";
    private const string PrefabPath = "Assets/_Project/Prefabs/Enemies/Bloater.prefab";
    private const string ControllerPath = Folder + "/Bloater.controller";
    private const string LitShaderName = "Universal Render Pipeline/Simple Lit";
    private const string ModelChild = "Model";
    private const int EnemyLayer = 9;

    /// <summary>Walk clip plays at rate 1 at this agent speed (Bloater moveSpeed).</summary>
    private const float FullSpeed = 4.5f;
    /// <summary>HDR emission of the ember material (x the ember texture). BloaterEnemy.emberColor = same.</summary>
    private static readonly Color EmberEmission = new(3f, 3f, 3f);
    private const float EmberBoost = 4f;
    private const float FuseTint = 0.55f;

    // Rest pose. Model space: feet on the ground at y 0, +z forward.
    private static readonly Vector3 BodyPivot = new(0f, 0.15f, 0f);
    private static readonly Vector3 HeadPos = new(0f, 0.95f, 0.02f);        // local to Body (world y 1.1)
    private static readonly Vector3 ArmLPos = new(-0.43f, 0.78f, 0.04f);    // local to Body (world y 0.93)
    private static readonly Vector3 ArmRPos = new(0.43f, 0.78f, 0.04f);
    private static readonly Vector3 ArmLRot = new(-15f, 0f, -36f);
    private static readonly Vector3 ArmRRot = new(-15f, 0f, 36f);
    private static readonly Vector3 FootLPos = new(-0.19f, 0f, 0.05f);     // local to Model
    private static readonly Vector3 FootRPos = new(0.19f, 0f, 0.05f);
    private static Vector3 HeadWorld => BodyPivot + HeadPos;

    // Robe: (radius, height) in model space. 10 sides, one flat face looks straight forward.
    private static readonly Vector2[] RobeProfile =
    {
        new(0.36f, 0.12f), new(0.45f, 0.24f), new(0.52f, 0.42f), new(0.545f, 0.6f), new(0.53f, 0.76f),
        new(0.48f, 0.9f), new(0.38f, 1.02f), new(0.24f, 1.1f), new(0.1f, 1.15f), new(0f, 1.16f),
    };
    private const int RobeSides = 10;
    private const float RobeOff = 72f;          // face centre at lathe angle 90 = +z
    private static readonly float[] BandYs = { 0.33f, 0.58f, 0.82f };
    private const float BandHeight = 0.07f;
    private const float BandOut = 0.03f;
    private const float CenserAngle = 38f;      // from the front toward +x
    private const float CenserY = 0.615f;       // on the middle band

    // Hood: 8 sides, face centre forward.
    private static readonly Vector2[] HoodProfile =
    {
        new(0.22f, 1.04f), new(0.27f, 1.14f), new(0.265f, 1.3f), new(0.2f, 1.42f), new(0.1f, 1.5f), new(0.02f, 1.53f),
    };
    private const int HoodSides = 8;
    private const float HoodOff = 67.5f;
    private const float FaceY = 1.25f;
    private const float MouthY = 1.2f;

    [MenuItem("Tools/Survivors/Build Bloater")]
    public static void Build()
    {
        EnsureFolder();
        var robe = GetOrCreateLit("M_Bloater_Robe", Tex("T_Bloater_Robe", RobePixel));
        var iron = GetOrCreateLit("M_Bloater_Iron", Tex("T_Bloater_Iron", IronPixel));
        var skin = GetOrCreateLit("M_Bloater_Skin", Tex("T_Bloater_Skin", SkinPixel));
        var ember = GetOrCreateEmber("M_Bloater_Ember", Tex("T_Bloater_Ember", EmberPixel));
        var smoke = GetOrCreateSmoke("M_Bloater_Smoke");

        var body = SaveMesh("Bloater_Body", BuildBody());
        var head = SaveMesh("Bloater_Head", BuildHead());
        var armL = SaveMesh("Bloater_ArmL", BuildArm(false));
        var armR = SaveMesh("Bloater_ArmR", BuildArm(true));
        var censer = SaveMesh("Bloater_Censer", BuildCenser());
        var foot = SaveMesh("Bloater_Foot", BuildFoot());

        var idle = SaveClip("Bloater_Idle", 2.2f, 24, IdlePose);
        var walk = SaveClip("Bloater_Walk", 0.5f, 24, WalkPose);
        var fuse = SaveClip("Bloater_Fuse", 0.6f, 48, FusePose);
        var controller = BuildController(idle, walk, fuse);

        GameObject root = PrefabUtility.LoadPrefabContents(PrefabPath);
        try
        {
            // Old placeholder: capsule body + two sphere eyes.
            foreach (string old in new[] { "Body", "Eye", "Eye" })
            {
                Transform t = root.transform.Find(old);
                if (t != null)
                    Object.DestroyImmediate(t.gameObject);
            }

            Transform model = root.transform.Find(ModelChild);
            if (model == null)
            {
                model = new GameObject(ModelChild).transform;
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

            // Body first: Enemy caches renderers in hierarchy order and BloaterEnemy reads the
            // body colour from renderers[0].
            var bodyT = Part("Body", model, BodyPivot, Vector3.zero, body, robe, iron, ember, skin);
            bodyT.SetSiblingIndex(0);
            var headT = Part("Head", bodyT, HeadPos, Vector3.zero, head, robe, iron, ember, skin);
            Part("ArmL", bodyT, ArmLPos, ArmLRot, armL, robe, iron, skin);
            Part("ArmR", bodyT, ArmRPos, ArmRRot, armR, robe, iron, skin);
            Part("Censer", bodyT, CenserAnchor() - BodyPivot, Vector3.zero, censer, iron, ember);
            Part("FootL", model, FootLPos, Vector3.zero, foot, skin, iron);
            Part("FootR", model, FootRPos, Vector3.zero, foot, skin, iron);
            Smoke(headT, smoke);

            foreach (Transform t in model.GetComponentsInChildren<Transform>(true))
                t.gameObject.layer = EnemyLayer;

            var bloater = root.GetComponent<BloaterEnemy>();
            var so = new SerializedObject(bloater);
            so.FindProperty("fuseTint").floatValue = FuseTint;
            so.FindProperty("emberColor").colorValue = EmberEmission;
            so.FindProperty("emberBoost").floatValue = EmberBoost;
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
        Debug.Log("Bloater built: " + Folder + " on " + PrefabPath);
    }

    // ---------- Shape helpers (model space) ----------

    private static float RobeRadius(float y)
    {
        if (y <= RobeProfile[0].y)
            return RobeProfile[0].x;
        for (int i = 0; i < RobeProfile.Length - 1; i++)
            if (y <= RobeProfile[i + 1].y)
                return Mathf.Lerp(RobeProfile[i].x, RobeProfile[i + 1].x, Mathf.InverseLerp(RobeProfile[i].y, RobeProfile[i + 1].y, y));
        return 0f;
    }

    private static Vector3 LatheDir(float deg) => new(Mathf.Cos(deg * Mathf.Deg2Rad), 0f, Mathf.Sin(deg * Mathf.Deg2Rad));

    /// <summary>Lathe angle for an angle measured from the front (+z) toward +x.</summary>
    private static float FromFront(float deg) => 90f - deg;

    /// <summary>Point on the faceted robe (before the belly bulge), lifted off it along the radial direction.</summary>
    private static Vector3 RobePoint(float latheDeg, float y, float radiusOut, float lift)
    {
        float step = 360f / RobeSides;
        float rel = Mathf.Repeat(latheDeg - RobeOff, step) - step * 0.5f;
        float d = (RobeRadius(y) + radiusOut) * Mathf.Cos(step * 0.5f * Mathf.Deg2Rad) / Mathf.Cos(rel * Mathf.Deg2Rad);
        return LatheDir(latheDeg) * (d + lift) + Vector3.up * y;
    }

    /// <summary>Pot belly: pushes the front of the robe (and everything on it) forward around y 0.55.</summary>
    private static Vector3 Belly(Vector3 p)
    {
        var d = new Vector2(p.x, p.z);
        float r = d.magnitude;
        if (r < 1e-4f)
            return p;
        Vector2 dir = d / r;
        float front = Mathf.Max(0f, dir.y);
        float k = (p.y - 0.55f) / 0.24f;
        float push = 0.085f * Mathf.Exp(-k * k) * front * front;
        return p + new Vector3(dir.x, 0f, dir.y) * push;
    }

    private static Vector3 CenserAnchor()
    {
        return Belly(RobePoint(FromFront(CenserAngle), CenserY, BandOut, 0.075f));
    }

    private static Vector2 V(float r, float y) => new(r, y);

    // ---------- Meshes ----------

    private static Mesh BuildBody()
    {
        var m = new LowPolyMesh(4); // 0 robe, 1 iron, 2 ember, 3 skin
        var id = Matrix4x4.identity;
        m.Lathe(0, RobeProfile, RobeSides, id, RobeOff);
        // Closed underside (charred), ragged hem over the stubby feet.
        m.Lathe(3, new[] { V(0f, 0.22f), V(0.36f, 0.12f) }, RobeSides, id, RobeOff);
        Teeth(m, 0, 0.36f, 0.125f, RobeSides, RobeOff, 0.04f, 0.09f, 7);

        // Iron bands, following the robe slope; a hot line peeks out under the two upper bands.
        for (int b = 0; b < BandYs.Length; b++)
        {
            float y0 = BandYs[b], y1 = y0 + BandHeight;
            m.Lathe(1, new[]
            {
                V(RobeRadius(y0) + 0.004f, y0), V(RobeRadius(y0 + 0.012f) + BandOut, y0 + 0.012f),
                V(RobeRadius(y1 - 0.012f) + BandOut, y1 - 0.012f), V(RobeRadius(y1) + 0.004f, y1),
            }, RobeSides, id, RobeOff);
            if (b > 0)
                m.Lathe(2, new[] { V(RobeRadius(y0) + 0.008f, y0 - 0.028f), V(RobeRadius(y0) + 0.008f, y0 - 0.004f) },
                        RobeSides, id, RobeOff);

            // Rivets on every face of the band.
            float ym = y0 + BandHeight * 0.5f;
            for (int j = 0; j < RobeSides; j++)
            {
                float a = RobeOff + (j + 0.5f) * 360f / RobeSides;
                Vector3 p = RobePoint(a, ym, BandOut, 0.008f);
                m.Box(1, p, new Vector3(0.032f, 0.032f, 0.02f), Quaternion.LookRotation(LatheDir(a)));
            }
        }
        // Spikes on the top band, every other face.
        for (int j = 0; j < RobeSides; j += 2)
        {
            float a = RobeOff + (j + 0.5f) * 360f / RobeSides + 18f;
            Vector3 dir = LatheDir(a);
            Vector3 p = RobePoint(a, BandYs[2] + BandHeight * 0.5f, BandOut, -0.004f);
            m.Lathe(1, new[] { V(0.028f, 0f), V(0f, 0.075f) }, 4,
                    Matrix4x4.TRS(p, Quaternion.FromToRotation(Vector3.up, (dir + Vector3.up * 0.25f).normalized), Vector3.one), 45f);
        }

        // Ember tears in the robe between the bands (angle from front, height, length, tilt).
        var rng = new System.Random(13);
        float[,] cracks =
        {
            { 0f, 0.49f, 0.12f, 10f }, { -30f, 0.5f, 0.08f, -25f }, { 33f, 0.47f, 0.065f, 35f },
            { -12f, 0.735f, 0.1f, -15f }, { 22f, 0.745f, 0.075f, 20f }, { 95f, 0.49f, 0.08f, 0f },
            { -100f, 0.735f, 0.07f, 10f }, { 180f, 0.5f, 0.09f, 20f }, { 140f, 0.73f, 0.06f, -30f },
            { 12f, 0.25f, 0.075f, -10f }, { -55f, 0.24f, 0.065f, 30f }, { -150f, 0.26f, 0.07f, 0f },
        };
        for (int i = 0; i < cracks.GetLength(0); i++)
            Crack(m, cracks[i, 0], cracks[i, 1], cracks[i, 2], cracks[i, 3], rng);

        m.Deform(0, p => Belly(p) - BodyPivot);
        return ToMesh(m);
    }

    /// <summary>A ragged lens-shaped tear on the robe surface: charred rim (skin) + glowing core (ember).</summary>
    private static void Crack(LowPolyMesh m, float fromFront, float y, float length, float tiltDeg, System.Random rng)
    {
        float a = FromFront(fromFront);
        float width = length * 0.34f;
        // Lens outline in (around, up) metres, jittered.
        var outline = new Vector2[]
        {
            new(0f, 0.5f), new(0.5f, 0.18f), new(0.42f, -0.15f), new(0f, -0.5f), new(-0.5f, -0.2f), new(-0.45f, 0.16f),
        };
        float tilt = tiltDeg * Mathf.Deg2Rad, cos = Mathf.Cos(tilt), sin = Mathf.Sin(tilt);
        float r = RobeRadius(y);
        Vector3 Place(Vector2 o, float scale, float lift)
        {
            float u = o.x * width * scale, v = o.y * length * scale;
            float around = u * cos - v * sin, up = u * sin + v * cos;
            return RobePoint(a + around / Mathf.Max(0.05f, r) * Mathf.Rad2Deg, y + up, 0f, lift);
        }
        var jitter = new float[outline.Length];
        for (int i = 0; i < outline.Length; i++)
            jitter[i] = 0.8f + 0.4f * (float)rng.NextDouble();

        Vector3 outward = LatheDir(a);
        var rim = new Vector3[outline.Length];
        var core = new Vector3[outline.Length];
        for (int i = 0; i < outline.Length; i++)
        {
            rim[i] = Place(outline[i] * jitter[i], 1.55f, 0.007f);
            core[i] = Place(outline[i] * jitter[i], 1f, 0.011f);
        }
        m.Fan(3, Place(Vector2.zero, 1f, 0.007f), rim, outward);
        m.Fan(2, Place(Vector2.zero, 1f, 0.011f), core, outward);
    }

    /// <summary>Ragged hem: a downward triangle under every side of a lathe ring.</summary>
    private static void Teeth(LowPolyMesh m, int sub, float r, float y, int sides, float offDeg, float minLen, float maxLen, int seed)
    {
        var rng = new System.Random(seed);
        float off = offDeg * Mathf.Deg2Rad;
        for (int j = 0; j < sides; j++)
        {
            float a0 = off + j * Mathf.PI * 2f / sides, a1 = off + (j + 1) * Mathf.PI * 2f / sides;
            var d0 = new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0));
            var d1 = new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1));
            float len = minLen + (float)rng.NextDouble() * (maxLen - minLen);
            float tipShift = ((float)rng.NextDouble() - 0.5f) * 0.6f;
            Vector3 tip = Vector3.Lerp(d0, d1, 0.5f + tipShift) * (r * 0.95f) + Vector3.up * (y - len);
            m.Triangle(sub, d0 * r + Vector3.up * y, d1 * r + Vector3.up * y, tip, (d0 + d1).normalized);
        }
    }

    private static float HoodRadius(float y)
    {
        for (int i = 0; i < HoodProfile.Length - 1; i++)
            if (y <= HoodProfile[i + 1].y)
                return Mathf.Lerp(HoodProfile[i].x, HoodProfile[i + 1].x, Mathf.InverseLerp(HoodProfile[i].y, HoodProfile[i + 1].y, y));
        return 0f;
    }

    private static float HoodFrontZ(float y) => HoodRadius(y) * Mathf.Cos(Mathf.PI / HoodSides);

    private static Mesh BuildHead()
    {
        var m = new LowPolyMesh(4); // 0 robe, 1 iron, 2 ember, 3 skin
        var id = Matrix4x4.identity;
        // Cowl over the shoulders, then the small hood; the peak droops back.
        m.Lathe(0, new[] { V(0.33f, 1.0f), V(0.31f, 1.08f), V(0.22f, 1.14f) }, HoodSides, id, HoodOff + 22.5f);
        int hood = m.VertexCount;
        m.Lathe(0, HoodProfile, HoodSides, id, HoodOff);
        m.Deform(hood, p =>
        {
            if (p.y <= 1.4f)
                return p;
            float k = p.y - 1.4f;
            return new Vector3(p.x * (1f - k * 0.8f), p.y - k * k * 1.2f, p.z - k * 0.9f);
        });

        // Charred face on the front flat of the hood, framed by a dark recess.
        const int seg = 8;
        const float rx = 0.1f, ry = 0.095f;
        var frame = new Vector3[seg];
        var face = new Vector3[seg];
        for (int i = 0; i < seg; i++)
        {
            float a = (i + 0.5f) * Mathf.PI * 2f / seg;
            float y1 = FaceY + Mathf.Sin(a) * ry * 1.2f, y2 = FaceY + Mathf.Sin(a) * ry;
            frame[i] = new Vector3(Mathf.Cos(a) * rx * 1.2f, y1, HoodFrontZ(y1) + 0.003f);
            face[i] = new Vector3(Mathf.Cos(a) * rx, y2, HoodFrontZ(y2) + 0.006f);
        }
        m.Fan(1, new Vector3(0f, FaceY, HoodFrontZ(FaceY) + 0.003f), frame, Vector3.forward);
        m.Fan(3, new Vector3(0f, FaceY, HoodFrontZ(FaceY) + 0.006f), face, Vector3.forward);

        // Ember eyes, slanted down to the middle (angry).
        float zFace = HoodFrontZ(FaceY) + 0.01f;
        foreach (float ex in new[] { -0.042f, 0.042f })
        {
            Vector3 c = new(ex, FaceY + 0.035f, zFace);
            float slant = ex < 0f ? 0.01f : -0.01f;
            m.Fan(2, c, new[]
            {
                c + new Vector3(0f, 0.014f, 0f), c + new Vector3(0.026f, -slant, 0f),
                c + new Vector3(0f, -0.01f, 0f), c + new Vector3(-0.026f, slant, 0f),
            }, Vector3.forward);
        }

        // Stitched-shut mouth: glowing slit crossed by iron stitches.
        float zMouth = HoodFrontZ(MouthY) + 0.01f;
        m.Box(2, new Vector3(0f, MouthY, zMouth), new Vector3(0.11f, 0.016f, 0.008f), Quaternion.identity);
        for (int i = 0; i < 4; i++)
            m.Box(1, new Vector3(-0.039f + i * 0.026f, MouthY, zMouth + 0.006f), new Vector3(0.007f, 0.038f, 0.006f),
                  Quaternion.Euler(0f, 0f, (i % 2 == 0 ? 12f : -12f)));

        // Stubby horns through the hood.
        foreach (float side in new[] { -1f, 1f })
        {
            var at = Matrix4x4.TRS(new Vector3(side * 0.16f, 1.36f, 0f), Quaternion.Euler(-15f, 0f, -side * 45f), Vector3.one);
            m.Lathe(1, new[] { V(0.04f, -0.02f), V(0.032f, 0.06f), V(0.016f, 0.12f), V(0f, 0.17f) }, 5, at, 0f);
        }

        m.Deform(0, p => p - HeadWorld);
        return ToMesh(m);
    }

    /// <summary>Arm space: shoulder at the origin, arm hangs along -y. Stubby bell sleeve, clawed charred hand.</summary>
    private static Mesh BuildArm(bool right)
    {
        var m = new LowPolyMesh(3); // 0 robe, 1 iron, 2 skin
        var id = Matrix4x4.identity;
        m.Lathe(0, new[] { V(0f, 0.06f), V(0.095f, 0.03f), V(0.1f, -0.06f), V(0.14f, -0.22f), V(0.155f, -0.27f) }, 7, id, 0f);
        m.Lathe(2, new[] { V(0.15f, -0.27f), V(0f, -0.2f) }, 7, id, 0f); // dark inside of the sleeve
        m.Box(2, new Vector3(0f, -0.31f, 0.01f), new Vector3(0.1f, 0.08f, 0.09f), Quaternion.identity);
        for (int f = 0; f < 3; f++)
        {
            float fx = (f - 1) * 0.032f;
            m.Box(1, new Vector3(fx, -0.37f, 0.03f), new Vector3(0.018f, 0.06f, 0.018f), Quaternion.Euler(-25f, 0f, 0f));
        }
        m.Box(1, new Vector3(right ? -0.055f : 0.055f, -0.33f, 0.04f), new Vector3(0.018f, 0.05f, 0.018f),
              Quaternion.Euler(-30f, 0f, right ? 30f : -30f));
        return ToMesh(m);
    }

    /// <summary>Censer space: hook at the origin on the band, chain and pot hang along -y.</summary>
    private static Mesh BuildCenser()
    {
        var m = new LowPolyMesh(2); // 0 iron, 1 ember
        m.Box(0, new Vector3(0f, 0f, -0.045f), new Vector3(0.025f, 0.025f, 0.09f), Quaternion.identity);
        for (int i = 0; i < 3; i++)
        {
            Quaternion q = Quaternion.Euler(0f, i % 2 == 0 ? 0f : 90f, 0f);
            Vector3 c = new(0f, -0.035f - i * 0.04f, 0f);
            m.Box(0, c + q * new Vector3(0.014f, 0f, 0f), new Vector3(0.008f, 0.045f, 0.008f), q);
            m.Box(0, c + q * new Vector3(-0.014f, 0f, 0f), new Vector3(0.008f, 0.045f, 0.008f), q);
        }
        m.Lathe(0, new[] { V(0f, -0.135f), V(0.06f, -0.16f), V(0.082f, -0.2f), V(0.08f, -0.25f), V(0.05f, -0.285f), V(0f, -0.29f) },
                8, Matrix4x4.identity, 22.5f);
        for (int i = 0; i < 4; i++)
        {
            float a = (45f + i * 90f) * Mathf.Deg2Rad;
            var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
            m.Box(1, dir * 0.081f + Vector3.up * -0.225f, new Vector3(0.012f, 0.04f, 0.006f), Quaternion.LookRotation(dir));
        }
        return ToMesh(m);
    }

    /// <summary>Stubby charred hoof with two iron claws; ankle hides under the hem.</summary>
    private static Mesh BuildFoot()
    {
        var m = new LowPolyMesh(2); // 0 skin, 1 iron
        m.Box(0, new Vector3(0f, 0.05f, 0.03f), new Vector3(0.15f, 0.1f, 0.2f), Quaternion.identity);
        m.Box(0, new Vector3(0f, 0.13f, -0.01f), new Vector3(0.11f, 0.09f, 0.11f), Quaternion.identity);
        foreach (float x in new[] { -0.04f, 0.04f })
            m.Box(1, new Vector3(x, 0.03f, 0.14f), new Vector3(0.035f, 0.05f, 0.05f), Quaternion.Euler(20f, 0f, 0f));
        return ToMesh(m);
    }

    /// <summary>Dark pixel smoke curling out of the stitched mouth.</summary>
    private static void Smoke(Transform head, Material mat)
    {
        Transform t = head.Find("Smoke");
        var go = t != null ? t.gameObject : new GameObject("Smoke");
        go.transform.SetParent(head, false);
        go.transform.localPosition = new Vector3(0f, MouthY, HoodFrontZ(MouthY) + 0.03f) - HeadWorld;
        go.transform.localRotation = Quaternion.identity;
        var ps = go.GetComponent<ParticleSystem>();
        if (ps == null)
            ps = go.AddComponent<ParticleSystem>();

        var main = ps.main;
        main.duration = 1f;
        main.loop = true;
        main.playOnAwake = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.7f, 1.1f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.08f, 0.2f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.09f);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.12f, 0.11f, 0.11f), new Color(0.26f, 0.23f, 0.22f));
        main.gravityModifier = -0.15f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.scalingMode = ParticleSystemScalingMode.Hierarchy;
        main.maxParticles = 8;

        var emission = ps.emission;
        emission.rateOverTime = 4.5f;

        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.025f;

        var size = ps.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));

        var r = go.GetComponent<ParticleSystemRenderer>();
        r.renderMode = ParticleSystemRenderMode.Billboard;
        r.sharedMaterial = mat;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
    }

    // ---------- Animation ----------

    private delegate void PoseFn(float ph, Pose p);

    /// <summary>Values for one sample; anything left unset keeps the rest pose.</summary>
    private sealed class Pose
    {
        public Vector3 BodyPos = BodyPivot, BodyRot, BodyScale = Vector3.one;
        public Vector3 HeadRot;
        public Vector3 ArmLRot = BloaterModelGenerator.ArmLRot, ArmRRot = BloaterModelGenerator.ArmRRot;
        public Vector3 CenserRot;
        public Vector3 FootLPos = BloaterModelGenerator.FootLPos, FootRPos = BloaterModelGenerator.FootRPos;
        public Vector3 FootLRot, FootRRot;
    }

    /// <summary>Heavy breathing: the belly swells and sinks, head and censer drift.</summary>
    private static void IdlePose(float ph, Pose p)
    {
        float s = Mathf.Sin(ph);
        p.BodyScale = new Vector3(1f + 0.02f * s, 1f - 0.015f * s, 1f + 0.02f * s);
        p.BodyRot = new Vector3(1.5f * Mathf.Sin(ph + 1f), 0f, 2.5f * Mathf.Sin(ph + 0.4f));
        p.HeadRot = new Vector3(4f * Mathf.Sin(ph + 1.6f), 6f * Mathf.Sin(ph), 2f * Mathf.Sin(ph + 0.4f));
        p.ArmLRot += new Vector3(4f * Mathf.Sin(ph + 0.8f), 0f, -3f * s);
        p.ArmRRot += new Vector3(4f * Mathf.Sin(ph + 2.2f), 0f, 3f * s);
        p.CenserRot = new Vector3(5f * Mathf.Sin(ph + 0.5f), 0f, 4f * Mathf.Sin(ph));
    }

    /// <summary>Waddle: the barrel rocks onto the planted foot, the other foot shuffles forward, arms and censer swing.</summary>
    private static void WalkPose(float ph, Pose p)
    {
        float s = Mathf.Sin(ph), c = Mathf.Cos(ph), s2 = Mathf.Sin(2f * ph);
        float roll = 10f * s; // + leans onto the left foot (right foot lifts)
        p.BodyPos += new Vector3(-0.04f * s, 0.045f * s * s - 0.015f, 0f);
        p.BodyRot = new Vector3(8f + 2f * s2, 6f * s, roll);
        p.HeadRot = new Vector3(-6f + 3f * s2, -4f * s, -roll * 0.6f);
        p.FootRPos += new Vector3(0f, 0.07f * Mathf.Max(0f, s), -0.11f * c);
        p.FootRRot = new Vector3(-20f * Mathf.Max(0f, s), 0f, 0f);
        p.FootLPos += new Vector3(0f, 0.07f * Mathf.Max(0f, -s), 0.11f * c);
        p.FootLRot = new Vector3(-20f * Mathf.Max(0f, -s), 0f, 0f);
        p.ArmLRot += new Vector3(18f * c, 0f, -6f * s * s);
        p.ArmRRot += new Vector3(-18f * c, 0f, 6f * s * s);
        p.CenserRot = new Vector3(10f + 6f * Mathf.Sin(2f * ph - 0.8f), 0f, -15f * Mathf.Sin(ph - 0.7f));
    }

    /// <summary>Fuse: leans back, swells and trembles, arms thrown up, head back, censer rattles.</summary>
    private static void FusePose(float ph, Pose p)
    {
        float S(float k, float o) => Mathf.Sin(k * ph + o);
        p.BodyPos += new Vector3(0.022f * S(5f, 0f), 0.01f * S(7f, 1f), 0.018f * S(4f, 2f));
        p.BodyRot = new Vector3(-8f + 3f * S(6f, 0f), 4f * S(5f, 1f), 5f * S(7f, 0f));
        p.BodyScale = new Vector3(1.06f + 0.03f * S(8f, 0f), 0.96f + 0.02f * S(8f, Mathf.PI), 1.06f + 0.03f * S(8f, 0f));
        p.HeadRot = new Vector3(-28f + 5f * S(9f, 0f), 8f * S(5f, 2f), 6f * S(7f, 1f));
        p.ArmLRot = new Vector3(-40f + 8f * S(9f, 0f), 0f, -115f + 10f * S(7f, 1f));
        p.ArmRRot = new Vector3(-40f + 8f * S(8f, 2f), 0f, 115f + 10f * S(6f, 0f));
        p.CenserRot = new Vector3(12f * S(5f, 0f), 0f, 18f * S(4f, 1f));
    }

    private static AnimationClip SaveClip(string name, float length, int samples, PoseFn fn)
    {
        string path = $"{Folder}/{name}.anim";
        var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        if (clip == null)
        {
            clip = new AnimationClip { name = name };
            AssetDatabase.CreateAsset(clip, path);
        }
        clip.ClearCurves();
        clip.frameRate = 30f;

        var keys = new Dictionary<string, Keyframe[]>();
        void Key(string bindingPath, string prop, int i, float t, float v)
        {
            string k = bindingPath + "|" + prop;
            if (!keys.TryGetValue(k, out var arr))
                keys[k] = arr = new Keyframe[samples + 1];
            arr[i] = new Keyframe(t, v);
        }
        void Vec(string bindingPath, string prop, int i, float t, Vector3 v)
        {
            Key(bindingPath, prop + ".x", i, t, v.x);
            Key(bindingPath, prop + ".y", i, t, v.y);
            Key(bindingPath, prop + ".z", i, t, v.z);
        }

        for (int i = 0; i <= samples; i++)
        {
            float t = length * i / samples;
            var p = new Pose();
            fn(Mathf.PI * 2f * i / samples, p);
            Vec("Body", "m_LocalPosition", i, t, p.BodyPos);
            Vec("Body", "localEulerAnglesRaw", i, t, p.BodyRot);
            Vec("Body", "m_LocalScale", i, t, p.BodyScale);
            Vec("Body/Head", "localEulerAnglesRaw", i, t, p.HeadRot);
            Vec("Body/ArmL", "localEulerAnglesRaw", i, t, p.ArmLRot);
            Vec("Body/ArmR", "localEulerAnglesRaw", i, t, p.ArmRRot);
            Vec("Body/Censer", "localEulerAnglesRaw", i, t, p.CenserRot);
            Vec("FootL", "m_LocalPosition", i, t, p.FootLPos);
            Vec("FootL", "localEulerAnglesRaw", i, t, p.FootLRot);
            Vec("FootR", "m_LocalPosition", i, t, p.FootRPos);
            Vec("FootR", "localEulerAnglesRaw", i, t, p.FootRRot);
        }

        foreach (var kv in keys)
        {
            var parts = kv.Key.Split('|');
            var curve = new AnimationCurve(kv.Value) { preWrapMode = WrapMode.Loop, postWrapMode = WrapMode.Loop };
            for (int i = 0; i < curve.length; i++)
            {
                AnimationUtility.SetKeyLeftTangentMode(curve, i, AnimationUtility.TangentMode.ClampedAuto);
                AnimationUtility.SetKeyRightTangentMode(curve, i, AnimationUtility.TangentMode.ClampedAuto);
            }
            AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(parts[0], typeof(Transform), parts[1]), curve);
        }

        var settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = true;
        AnimationUtility.SetAnimationClipSettings(clip, settings);
        EditorUtility.SetDirty(clip);
        return clip;
    }

    private static AnimatorController BuildController(AnimationClip idle, AnimationClip walk, AnimationClip fuse)
    {
        // Rebuild in place (never delete + recreate): the prefab keeps a live reference to the asset.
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
        controller.AddParameter("Fuse", AnimatorControllerParameterType.Bool);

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
        AnimatorState fuseState = sm.AddState("Fuse");
        fuseState.motion = fuse;

        AnimatorStateTransition toFuse = sm.AddAnyStateTransition(fuseState);
        toFuse.AddCondition(AnimatorConditionMode.If, 0f, "Fuse");
        toFuse.hasExitTime = false;
        toFuse.duration = 0.08f;
        toFuse.canTransitionToSelf = false;

        AnimatorStateTransition back = fuseState.AddTransition(loco);
        back.AddCondition(AnimatorConditionMode.IfNot, 0f, "Fuse");
        back.hasExitTime = false;
        back.duration = 0.1f;

        EditorUtility.SetDirty(controller);
        return controller;
    }

    // ---------- Assets ----------

    private static Mesh ToMesh(LowPolyMesh m)
    {
        var mesh = new Mesh();
        m.ToMesh(mesh);
        return mesh;
    }

    private static Mesh SaveMesh(string name, Mesh built)
    {
        string path = $"{Folder}/{name}.asset";
        var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (mesh == null)
        {
            built.name = name;
            AssetDatabase.CreateAsset(built, path);
            return built;
        }
        // Mesh API, not CopySerialized (stale GPU buffer until reload).
        mesh.Clear();
        mesh.indexFormat = built.indexFormat;
        mesh.SetVertices(built.vertices);
        mesh.SetNormals(built.normals);
        mesh.SetTangents(built.tangents);
        var uv = new List<Vector2>();
        built.GetUVs(0, uv);
        mesh.SetUVs(0, uv);
        mesh.subMeshCount = built.subMeshCount;
        for (int i = 0; i < built.subMeshCount; i++)
            mesh.SetTriangles(built.GetTriangles(i), i);
        mesh.RecalculateBounds();
        mesh.name = name;
        Object.DestroyImmediate(built);
        EditorUtility.SetDirty(mesh);
        return mesh;
    }

    private static Transform Part(string name, Transform parent, Vector3 pos, Vector3 rot, Mesh mesh, params Material[] mats)
    {
        Transform existing = parent.Find(name);
        var go = existing != null ? existing.gameObject : new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localEulerAngles = rot;
        go.transform.localScale = Vector3.one;
        go.GetComponent<MeshFilter>().sharedMesh = mesh;
        go.GetComponent<MeshRenderer>().sharedMaterials = mats;
        return go.transform;
    }

    private static void EnsureFolder()
    {
        if (!AssetDatabase.IsValidFolder(Folder))
            AssetDatabase.CreateFolder("Assets/_Project/Art/Characters", "Bloater");
    }

    // ---------- Materials (made once) ----------

    /// <summary>URP Simple Lit, matte, white base (hit flash + fuse tint go through _BaseColor), pixel texture.</summary>
    private static Material GetOrCreateLit(string name, Texture2D tex)
    {
        string path = $"{Folder}/{name}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m != null)
            return m;
        m = new Material(Shader.Find(LitShaderName)) { name = name };
        m.SetTexture("_BaseMap", tex);
        m.SetColor("_BaseColor", Color.white);
        m.SetColor("_SpecColor", Color.black);
        m.SetFloat("_Smoothness", 0f);
        AssetDatabase.CreateAsset(m, path);
        return m;
    }

    /// <summary>Black base + HDR emission through the ember texture: tears, band seam, eyes, mouth, censer slits.</summary>
    private static Material GetOrCreateEmber(string name, Texture2D tex)
    {
        string path = $"{Folder}/{name}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(Shader.Find(LitShaderName)) { name = name };
            AssetDatabase.CreateAsset(m, path);
            m.SetColor("_BaseColor", Color.black);
            m.SetColor("_SpecColor", Color.black);
            m.SetFloat("_Smoothness", 0f);
            m.SetTexture("_EmissionMap", tex);
            m.SetColor("_EmissionColor", EmberEmission);
        }
        // Local keyword API: EnableKeyword(string) on a fresh material only records the name
        // (shaderKeywords lists it, enabledKeywords stays empty, the cracks render black).
        var emission = new UnityEngine.Rendering.LocalKeyword(m.shader, "_EMISSION");
        if (!m.IsKeywordEnabled(emission))
        {
            m.SetKeyword(emission, true);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            EditorUtility.SetDirty(m);
        }
        return m;
    }

    /// <summary>Opaque unlit particle material: square dark pixels, tinted per particle.</summary>
    private static Material GetOrCreateSmoke(string name)
    {
        string path = $"{Folder}/{name}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m != null)
            return m;
        m = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit")) { name = name };
        m.SetColor("_BaseColor", Color.white);
        AssetDatabase.CreateAsset(m, path);
        return m;
    }

    // ---------- 16 px pixel textures (point filtered) ----------

    private delegate Color PixelFn(int x, int y, System.Random rng);

    private static Texture2D Tex(string name, PixelFn fn)
    {
        const int size = 16;
        string path = $"{Folder}/{name}.png";
        int seed = 17;
        foreach (char ch in name)
            seed = seed * 31 + ch; // stable across runs (string.GetHashCode is not)
        var rng = new System.Random(seed);
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
            tex.SetPixel(x, y, fn(x, y, rng));
        tex.Apply();
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(path);
        var imp = (TextureImporter)AssetImporter.GetAtPath(path);
        imp.filterMode = FilterMode.Point;
        imp.mipmapEnabled = false;
        imp.wrapMode = TextureWrapMode.Repeat;
        imp.textureCompression = TextureImporterCompression.Uncompressed;
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    private static float Pick(System.Random r, params float[] v) => v[r.Next(v.Length)];

    private static Color RobePixel(int x, int y, System.Random r)
    {
        // Charred brown sackcloth: calm (facets carry the look), a patch with stitches, a few scorch spots.
        var c = new Color(0.27f, 0.21f, 0.165f) * Pick(r, 0.95f, 1f, 1f, 1f, 1.05f);
        if (x % 8 == 0) c *= 0.82f;                                            // seam
        bool patch = x >= 3 && x <= 7 && y >= 9 && y <= 13;
        if (patch)
            c = new Color(0.34f, 0.28f, 0.21f) * Pick(r, 0.95f, 1f, 1.03f);
        if (patch && (x == 3 || x == 7 || y == 9 || y == 13) && ((x + y) & 1) == 0)
            c = new Color(0.08f, 0.07f, 0.065f);                               // stitches
        if (!patch && r.NextDouble() < 0.03)
            c = new Color(0.07f, 0.06f, 0.06f);                                // scorch
        if (!patch && r.NextDouble() < 0.015)
            c = new Color(0.42f, 0.11f, 0.06f);                                // smouldering thread
        c.a = 1f;
        return c;
    }

    private static Color IronPixel(int x, int y, System.Random r)
    {
        var c = new Color(0.21f, 0.21f, 0.23f) * Pick(r, 0.85f, 1f, 1f, 1.1f);
        if (y >= 14) c = new Color(0.38f, 0.38f, 0.41f);                      // worn edge
        else if (y <= 1) c *= 0.7f;
        if (r.NextDouble() < 0.1) c = new Color(0.34f, 0.15f, 0.08f) * Pick(r, 0.8f, 1f); // rust
        c.a = 1f;
        return c;
    }

    private static Color SkinPixel(int x, int y, System.Random r)
    {
        var c = new Color(0.13f, 0.095f, 0.085f) * Pick(r, 0.85f, 1f, 1.1f);
        if (r.NextDouble() < 0.05) c = new Color(0.42f, 0.1f, 0.05f);         // hot cracks in the char
        c.a = 1f;
        return c;
    }

    private static Color EmberPixel(int x, int y, System.Random r)
    {
        // Emission map: red-orange with hotter yellow flecks (x the HDR emission colour).
        var c = new Color(1f, Pick(r, 0.22f, 0.3f, 0.38f), Pick(r, 0.04f, 0.07f));
        if (r.NextDouble() < 0.15) c = new Color(1f, 0.6f, 0.18f);
        c.a = 1f;
        return c;
    }
}
