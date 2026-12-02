using System.Collections.Generic;
using System.IO;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using static CharacterGenUtil;

/// <summary>
/// Menu Tools/Survivors/Build Archfiend. Archfiend look (user 2026-12-02): a huge red demon (~4.2 m to the horn
/// tips), hunched, with two big black horns, glowing red eyes that pour out fire particles, bat wings, buff arms
/// with long black claws, a hole straight through his chest, a long spaded tail, and small red veins over the
/// whole body that pulse with a heartbeat (shader Survivors/DemonSkin, vein mask in the skin texture alpha).
/// Clips: Idle (heavy breathing), Walk (slow lurching steps: each foot lifts high and slams down; the boss
/// speeds up mid-step and nearly stops on the slam, ArchfiendEnemy drives the agent speed from the same
/// formula = walkLurch), Stomp (raises the right leg, slams it down: impact at StompImpactFraction), Scream
/// (arches back, stares up, jaw wide, arms spread, jitters; peak at ScreamPeakFraction = the nova fires).
/// Rig (paths under Model, the Animator): Hips, Hips/Torso, .../Head (+ Jaw, EyeL, EyeR, EyeFireL/R),
/// .../ArmL|R/ForearmL|R (hand + claws in the forearm), .../WingL|R/WingTipL|R, Hips/LegL|R/ShinL|R/FootL|R,
/// Hips/Tail0/Tail1/.../Tail5. Two-bone IK for arms + legs, like the Hellknight generator.
/// Also builds the step dust, the lava eruption (LavaEruptionVfx) and the camera impulse source on the prefab,
/// and adds a CinemachineImpulseListener to the scene's IsoCamera.
/// Output in Assets/_Project/Art/Characters/Archfiend. Meshes, textures, clips, controller and prefab are
/// updated in place; materials are made once (hand tuning wins).
/// </summary>
public static class ArchfiendModelGenerator
{
    private const string Folder = "Assets/_Project/Art/Characters/Archfiend";
    private const string PrefabPath = "Assets/_Project/Prefabs/Enemies/Archfiend.prefab";
    private const string ControllerPath = Folder + "/Archfiend.controller";
    private const int EnemyLayer = 9;

    private const float FullSpeed = 2.5f;          // EnemyData moveSpeed: Walk stride matches it at Rate 1
    private const float Stride = 0.7f;             // foot travel +-Stride per step
    private const float Lurch = 0.8f;              // speed = 1 - Lurch cos(step phase); runtime uses the same
    private static float WalkLength => 4f * Stride / FullSpeed;
    private const float StompLength = 1.6f, StompImpact = 0.55f;
    private const float ScreamLength = 1.2f, ScreamPeak = 0.5f;

    private static readonly Color EyeEmission = new(8f, 0.5f, 0.2f);
    private static readonly Color MawEmission = new(2.2f, 0.22f, 0.05f);

    // Rig (model space: feet at y 0, +z forward, +x = his right).
    private static readonly Vector3 HipsRest = new(0f, 1.45f, 0f);
    private static readonly Vector3 TorsoPos = new(0f, 0.12f, 0f);        // hips space
    private static readonly Vector3 HeadPos = new(0f, 1.24f, 0.1f);       // torso space
    private static readonly Vector3 JawPos = new(0f, 0.03f, 0.1f);        // head space
    private static readonly Vector3 ShoulderL = new(-0.84f, 0.98f, 0f);   // torso space
    private static readonly Vector3 ShoulderR = new(0.84f, 0.98f, 0f);
    private static readonly Vector3 WingRootL = new(-0.3f, 0.95f, -0.4f); // torso space
    private static readonly Vector3 WingRootR = new(0.3f, 0.95f, -0.4f);
    private static readonly Vector3 WingWrist = new(1.75f, 1.15f, -0.35f); // wing space (right)
    private static readonly Vector3 HipJointL = new(-0.3f, -0.1f, 0f);    // hips space
    private static readonly Vector3 HipJointR = new(0.3f, -0.1f, 0f);
    private static readonly Vector3 TailRoot = new(0f, -0.06f, -0.36f);   // hips space
    private const float UpperLen = 0.72f, ForeLen = 0.72f;
    private const float ThighLen = 0.85f, ShinLen = 0.85f, AnkleH = 0.14f;
    private const int TailCount = 6;
    private const float TailSeg = 0.42f;
    private static readonly float[] TailRadii = { 0.17f, 0.14f, 0.115f, 0.09f, 0.07f, 0.052f, 0.036f };
    private static readonly float[] TailRestPitch = { -42f, 12f, 10f, 12f, 12f, 10f }; // per segment, relative

    // Torso grid (16 columns, vertex col c at angle 90 + 22.5 c: col 0 = front centre, col 8 = back).
    private const int TorsoCols = 16;
    private static readonly float[] TorsoY = { -0.05f, 0.15f, 0.35f, 0.5f, 0.63f, 0.77f, 0.9f, 1.02f, 1.12f, 1.22f, 1.32f };
    private static readonly float[] TorsoRx = { 0.42f, 0.45f, 0.55f, 0.64f, 0.72f, 0.8f, 0.86f, 0.88f, 0.74f, 0.42f, 0.26f };
    private static readonly float[] TorsoRz = { 0.34f, 0.36f, 0.42f, 0.46f, 0.5f, 0.52f, 0.52f, 0.48f, 0.42f, 0.3f, 0.22f };
    private static readonly float[] TorsoCz = { 0f, 0.02f, 0.04f, 0.05f, 0.06f, 0.06f, 0.05f, 0.02f, 0f, 0.03f, 0.07f };
    private const int HoleRow0 = 2, HoleRow1 = 6;  // hole = rings 2..6 (y 0.35 .. 0.9)
    private const float HoleA = 0.36f, HoleB = 0.3f; // oval half-width / half-height of the chest hole
    private const float HoleCentreY = 0.64f;

    // Cranium profile (head space, scaled 1 / 1 / 1.25).
    private static readonly Vector2[] Cranium =
        { new(0.17f, -0.04f), new(0.23f, 0.06f), new(0.27f, 0.17f), new(0.26f, 0.28f), new(0.2f, 0.37f), new(0.09f, 0.43f), new(0f, 0.44f) };
    private const float CraniumDepth = 1.25f;
    private static readonly Vector3 EyeOffset = new(0.11f, 0.17f, 0f); // z filled from the cranium

    [MenuItem("Tools/Survivors/Build Archfiend")]
    public static void Build()
    {
        EnsureFolder(Folder);
        var skin = DemonOnce("M_Archfiend_Skin", Tex(Folder, "T_Archfiend_Skin", SkinPixel), new Color(1.8f, 0.12f, 0.05f), 0.08f);
        var membrane = DemonOnce("M_Archfiend_Membrane", Tex(Folder, "T_Archfiend_Membrane", MembranePixel), new Color(1.2f, 0.08f, 0.03f), 0.12f);
        var horn = LitOnce(Folder, "M_Archfiend_Horn", Tex(Folder, "T_Archfiend_Horn", HornPixel), 0.55f);
        var bone = LitOnce(Folder, "M_Archfiend_Bone", Tex(Folder, "T_Archfiend_Bone", BonePixel));
        var rag = LitOnce(Folder, "M_Archfiend_Rag", Tex(Folder, "T_Archfiend_Rag", RagPixel));
        var maw = EmissiveOnce(Folder, "M_Archfiend_Maw", Tex(Folder, "T_Archfiend_Maw", MawPixel), MawEmission);
        var eyeMat = EmissiveOnce(Folder, "M_Archfiend_Eye", Tex(Folder, "T_Archfiend_Eye", EyePixel), EyeEmission);
        var eyeFireMat = ParticleOnce("M_Archfiend_EyeFire", null, new Color(4f, 0.45f, 0.15f), ParticleBlend.Opaque);
        var emberMat = ParticleOnce("M_Archfiend_Ember", null, new Color(5f, 1.5f, 0.3f), ParticleBlend.Opaque);
        var dustMat = ParticleOnce("M_Archfiend_Dust", SoftTex("T_Archfiend_Puff", 32, PuffPixel), new Color(0.32f, 0.28f, 0.27f, 0.55f), ParticleBlend.Alpha);
        var crackMat = ParticleOnce("M_Archfiend_LavaCracks", SoftTex("T_Archfiend_LavaCracks", 64, CrackPixel), new Color(3f, 0.9f, 0.25f), ParticleBlend.Additive);
        var fireMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/M_FireballCore.mat");

        var torsoMesh = SaveMesh(Folder, "Archfiend_Torso", BuildTorso());
        var hipsMesh = SaveMesh(Folder, "Archfiend_Hips", BuildHips());
        var headMesh = SaveMesh(Folder, "Archfiend_Head", BuildHead());
        var jawMesh = SaveMesh(Folder, "Archfiend_Jaw", BuildJaw());
        var eyeL = SaveMesh(Folder, "Archfiend_EyeL", BuildEye(-1f));
        var eyeR = SaveMesh(Folder, "Archfiend_EyeR", BuildEye(1f));
        var upperL = SaveMesh(Folder, "Archfiend_UpperArmL", BuildUpperArm(-1f));
        var upperR = SaveMesh(Folder, "Archfiend_UpperArmR", BuildUpperArm(1f));
        var foreL = SaveMesh(Folder, "Archfiend_ForearmL", BuildForearm(-1f));
        var foreR = SaveMesh(Folder, "Archfiend_ForearmR", BuildForearm(1f));
        var thigh = SaveMesh(Folder, "Archfiend_Thigh", BuildThigh());
        var shin = SaveMesh(Folder, "Archfiend_Shin", BuildShin());
        var foot = SaveMesh(Folder, "Archfiend_Foot", BuildFoot());
        var wingL = SaveMesh(Folder, "Archfiend_WingL", BuildWing(-1f));
        var wingR = SaveMesh(Folder, "Archfiend_WingR", BuildWing(1f));
        var tipL = SaveMesh(Folder, "Archfiend_WingTipL", BuildWingTip(-1f));
        var tipR = SaveMesh(Folder, "Archfiend_WingTipR", BuildWingTip(1f));
        var tails = new Mesh[TailCount];
        for (int i = 0; i < TailCount; i++)
            tails[i] = SaveMesh(Folder, $"Archfiend_Tail{i}", BuildTail(i));

        var idle = Clip("Archfiend_Idle", 2.8f, 28, true, IdlePose);
        var walk = Clip("Archfiend_Walk", WalkLength, 32, true, WalkPose);
        var stomp = Clip("Archfiend_Stomp", StompLength, 48, false, StompPose);
        var scream = Clip("Archfiend_Scream", ScreamLength, 72, false, ScreamPose);
        var controller = BuildController(idle, walk, stomp, scream);

        GameObject root = PrefabUtility.LoadPrefabContents(PrefabPath);
        try
        {
            foreach (string old in new[] { "Body", "Eye", "Eye", "Horn0", "Horn1" })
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
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate; // step timing drives the agent speed
            var loco = model.GetComponent<EnemyLocomotionAnimator>();
            if (loco == null)
                loco = model.gameObject.AddComponent<EnemyLocomotionAnimator>();
            var locoSo = new SerializedObject(loco);
            locoSo.FindProperty("fullSpeed").floatValue = FullSpeed;
            locoSo.FindProperty("minRate").floatValue = 1f;
            locoSo.FindProperty("maxRate").floatValue = 1.3f;
            locoSo.ApplyModifiedPropertiesWithoutUndo();

            var hipsT = Part("Hips", model, HipsRest, Vector3.zero, hipsMesh, skin, horn, rag);
            var torsoT = Part("Torso", hipsT, TorsoPos, Vector3.zero, torsoMesh, skin, horn, maw, bone);
            var headT = Part("Head", torsoT, HeadPos, Vector3.zero, headMesh, skin, horn, bone, maw);
            Part("Jaw", headT, JawPos, Vector3.zero, jawMesh, skin, horn, bone, maw);
            var eyeLT = Part("EyeL", headT, EyeLocal(-1f), Vector3.zero, eyeL, eyeMat);
            var eyeRT = Part("EyeR", headT, EyeLocal(1f), Vector3.zero, eyeR, eyeMat);
            foreach (var e in new[] { eyeLT, eyeRT })
                e.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var fireL = EyeFire(headT, "EyeFireL", EyeLocal(-1f), eyeFireMat);
            var fireR = EyeFire(headT, "EyeFireR", EyeLocal(1f), eyeFireMat);

            var armL = Part("ArmL", torsoT, ShoulderL, Vector3.zero, upperL, skin, horn);
            Part("ForearmL", armL, Vector3.down * UpperLen, Vector3.zero, foreL, skin, horn);
            var armR = Part("ArmR", torsoT, ShoulderR, Vector3.zero, upperR, skin, horn);
            Part("ForearmR", armR, Vector3.down * UpperLen, Vector3.zero, foreR, skin, horn);

            var wL = Part("WingL", torsoT, WingRootL, Vector3.zero, wingL, horn, membrane);
            Part("WingTipL", wL, Vector3.Scale(WingWrist, new Vector3(-1f, 1f, 1f)), Vector3.zero, tipL, horn, membrane);
            var wR = Part("WingR", torsoT, WingRootR, Vector3.zero, wingR, horn, membrane);
            Part("WingTipR", wR, WingWrist, Vector3.zero, tipR, horn, membrane);

            Transform[] feet = new Transform[2];
            foreach (float side in new[] { -1f, 1f })
            {
                string s = side < 0f ? "L" : "R";
                var leg = Part("Leg" + s, hipsT, side < 0f ? HipJointL : HipJointR, Vector3.zero, thigh, skin, horn);
                var sh = Part("Shin" + s, leg, Vector3.down * ThighLen, Vector3.zero, shin, skin, horn);
                feet[side < 0f ? 0 : 1] = Part("Foot" + s, sh, Vector3.down * ShinLen, Vector3.zero, foot, skin, horn);
            }

            Transform parent = hipsT;
            for (int i = 0; i < TailCount; i++)
                parent = Part($"Tail{i}", parent, i == 0 ? TailRoot : new Vector3(0f, 0f, -TailSeg), Vector3.zero, tails[i], skin, horn);

            idle.SampleAnimation(model.gameObject, 0f);
            foreach (Transform t in model.GetComponentsInChildren<Transform>(true))
                t.gameObject.layer = EnemyLayer;

            var dust = StepDust(root.transform, dustMat);
            var lava = LavaEruption(root.transform, crackMat, fireMat, emberMat);
            var impulse = root.GetComponent<CinemachineImpulseSource>();
            if (impulse == null)
                impulse = root.AddComponent<CinemachineImpulseSource>();
            impulse.ImpulseDefinition.ImpulseChannel = 1;
            impulse.ImpulseDefinition.ImpulseShape = CinemachineImpulseDefinition.ImpulseShapes.Bump;
            impulse.ImpulseDefinition.ImpulseType = CinemachineImpulseDefinition.ImpulseTypes.Dissipating;
            impulse.ImpulseDefinition.ImpulseDuration = 0.25f;
            impulse.ImpulseDefinition.DissipationDistance = 45f;
            impulse.DefaultVelocity = Vector3.down;

            var boss = root.GetComponent<ArchfiendEnemy>();
            var so = new SerializedObject(boss);
            var eyesProp = so.FindProperty("eyes");
            eyesProp.arraySize = 2;
            eyesProp.GetArrayElementAtIndex(0).objectReferenceValue = eyeLT.GetComponent<Renderer>();
            eyesProp.GetArrayElementAtIndex(1).objectReferenceValue = eyeRT.GetComponent<Renderer>();
            var fireProp = so.FindProperty("eyeFire");
            fireProp.arraySize = 2;
            fireProp.GetArrayElementAtIndex(0).objectReferenceValue = fireL;
            fireProp.GetArrayElementAtIndex(1).objectReferenceValue = fireR;
            so.FindProperty("eyeColor").colorValue = EyeEmission;
            so.FindProperty("footL").objectReferenceValue = feet[0];
            so.FindProperty("footR").objectReferenceValue = feet[1];
            so.FindProperty("stepDust").objectReferenceValue = dust;
            so.FindProperty("lava").objectReferenceValue = lava;
            so.FindProperty("impulse").objectReferenceValue = impulse;
            so.FindProperty("walkLurch").floatValue = Lurch;
            so.FindProperty("stompClipLength").floatValue = StompLength;
            so.FindProperty("stompImpactFraction").floatValue = StompImpact;
            so.FindProperty("screamClipLength").floatValue = ScreamLength;
            so.FindProperty("screamPeakFraction").floatValue = ScreamPeak;
            so.FindProperty("novaHeight").floatValue = 2.2f;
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

        AddImpulseListener();
        AssetDatabase.SaveAssets();
        Debug.Log("Archfiend built: " + Folder + " on " + PrefabPath);
    }

    /// <summary>The camera needs a listener to feel the step / stomp / lava impulses (channel 1).</summary>
    private static void AddImpulseListener()
    {
        var cam = GameObject.Find("IsoCamera");
        if (cam == null)
        {
            Debug.LogWarning("Archfiend: no IsoCamera in the open scene, camera shake not hooked up.");
            return;
        }
        var listener = cam.GetComponent<CinemachineImpulseListener>();
        if (listener == null)
        {
            listener = cam.AddComponent<CinemachineImpulseListener>();
            listener.ChannelMask = 1;
            listener.Gain = 1f;
            listener.UseCameraSpace = true;
            EditorSceneManager.MarkSceneDirty(cam.scene);
        }
    }

    // ---------- Helpers ----------

    private static Vector3 LatheDir(float deg) => new(Mathf.Cos(deg * Mathf.Deg2Rad), 0f, Mathf.Sin(deg * Mathf.Deg2Rad));

    private static float ProfileRadius(Vector2[] profile, float y)
    {
        if (y <= profile[0].y)
            return profile[0].x;
        for (int i = 0; i < profile.Length - 1; i++)
            if (y <= profile[i + 1].y)
                return Mathf.Lerp(profile[i].x, profile[i + 1].x, Mathf.InverseLerp(profile[i].y, profile[i + 1].y, y));
        return 0f;
    }

    private static void Spike(LowPolyMesh m, int sub, Vector3 at, Vector3 dir, float radius, float length, int sides = 4)
    {
        var frame = Matrix4x4.TRS(at, Quaternion.FromToRotation(Vector3.up, dir.normalized), Vector3.one);
        m.Lathe(sub, new[] { V(radius, -radius * 0.5f), V(radius, 0f), V(0f, length) }, sides, frame, 45f);
    }

    /// <summary>Bent tapering tube through <paramref name="pts"/> (horns, claws, wing bones).</summary>
    private static void Tube(LowPolyMesh m, int sub, Vector3[] pts, float[] radii, int sides)
    {
        for (int i = 0; i < pts.Length - 1; i++)
        {
            Vector3 d = pts[i + 1] - pts[i];
            var frame = Matrix4x4.TRS(pts[i], Quaternion.FromToRotation(Vector3.up, d.normalized), Vector3.one);
            m.Lathe(sub, new[] { V(radii[i], -0.01f), V(radii[i + 1], d.magnitude) }, sides, frame, 0f);
        }
    }

    /// <summary>Ellipsoid blob (muscle bulge) at <paramref name="c"/>.</summary>
    private static void Blob(LowPolyMesh m, int sub, Vector3 c, Vector3 radii, int sides = 7)
    {
        var frame = Matrix4x4.TRS(c, Quaternion.identity, radii);
        m.Lathe(sub, new[] { V(0f, -1f), V(0.7f, -0.7f), V(1f, 0f), V(0.7f, 0.7f), V(0f, 1f) }, sides, frame, 0f);
    }

    /// <summary>Box between two rectangles along z (back c0 / s0, front c1 / s1). Snouts, jaws, toes.</summary>
    private static void Frustum(LowPolyMesh m, int sub, Vector3 c0, Vector2 s0, Vector3 c1, Vector2 s1, bool backFace = true)
    {
        Vector3 P(Vector3 c, Vector2 s, float x, float y) => c + new Vector3(x * s.x * 0.5f, y * s.y * 0.5f, 0f);
        Vector3 bl0 = P(c0, s0, -1, -1), br0 = P(c0, s0, 1, -1), tr0 = P(c0, s0, 1, 1), tl0 = P(c0, s0, -1, 1);
        Vector3 bl1 = P(c1, s1, -1, -1), br1 = P(c1, s1, 1, -1), tr1 = P(c1, s1, 1, 1), tl1 = P(c1, s1, -1, 1);
        Vector3 mid = (c0 + c1) * 0.5f;
        void F(Vector3 a, Vector3 b, Vector3 c, Vector3 d) => m.Quad(sub, a, b, c, d, (a + b + c + d) * 0.25f - mid);
        F(bl1, br1, tr1, tl1);
        if (backFace)
            F(br0, bl0, tl0, tr0);
        F(tl0, tl1, tr1, tr0);
        F(bl0, br0, br1, bl1);
        F(bl0, bl1, tl1, tl0);
        F(br0, tr0, tr1, br1);
    }

    /// <summary>Two-sided triangle (wing membrane, rags).</summary>
    private static void Tri2(LowPolyMesh m, int sub, Vector3 a, Vector3 b, Vector3 c)
    {
        Vector3 n = Vector3.Cross(b - a, c - a);
        m.Triangle(sub, a, b, c, n);
        m.Triangle(sub, a, c, b, -n);
    }

    private static float CraniumFrontZ(float x, float y)
    {
        float r = ProfileRadius(Cranium, y);
        return Mathf.Sqrt(Mathf.Max(0f, r * r - x * x)) * CraniumDepth * 0.95f;
    }

    private static Vector3 EyeLocal(float side) =>
        new(side * EyeOffset.x, EyeOffset.y, CraniumFrontZ(EyeOffset.x, EyeOffset.y) + 0.012f);

    // ---------- Meshes ----------

    private static Vector3 TorsoPoint(int ring, int col)
    {
        col = ((col % TorsoCols) + TorsoCols) % TorsoCols;
        float a = (90f + col * 22.5f) * Mathf.Deg2Rad;
        float x = TorsoRx[ring] * Mathf.Cos(a);
        float z = TorsoCz[ring] + TorsoRz[ring] * Mathf.Sin(a);
        float y = TorsoY[ring];
        // Chest hole rim: the 12 boundary vertices of each window are moved onto an oval (back window = mirror
        // columns 8 - c, same x), z put back on the body surface.
        float rim = HoleRimAngle(ring, col);
        if (!float.IsNaN(rim))
        {
            float r = rim * Mathf.Deg2Rad;
            x = HoleA * Mathf.Cos(r);
            y = HoleCentreY + HoleB * Mathf.Sin(r);
            int near = Mathf.Clamp(System.Array.FindIndex(TorsoY, v => v >= y), 0, TorsoY.Length - 1);
            float ang = Mathf.Asin(Mathf.Clamp(x / TorsoRx[near], -1f, 1f));
            z = TorsoCz[near] + TorsoRz[near] * Mathf.Cos(ang) * (col >= 4 && col <= 12 ? -1f : 1f);
        }
        return new Vector3(x, y, z);
    }

    /// <summary>Oval angle (deg) of a hole boundary vertex, NaN if the vertex is not on the rim.</summary>
    private static float HoleRimAngle(int ring, int col)
    {
        int c = col >= 4 && col <= 12 ? (8 - col + TorsoCols) % TorsoCols : col; // back window -> front columns
        if (ring < HoleRow0 || ring > HoleRow1 || !(c == 15 || c == 0 || c == 1))
            return float.NaN;
        if (c == 0)
            return ring == HoleRow1 ? 90f : ring == HoleRow0 ? 270f : float.NaN;
        float t = (ring - HoleRow0) / (float)(HoleRow1 - HoleRow0); // 0 bottom .. 1 top
        return c == 15 ? Mathf.Lerp(-60f, 60f, t) : Mathf.Lerp(240f, 120f, t);
    }

    private static bool InHole(int row, int face)
    {
        face = ((face % TorsoCols) + TorsoCols) % TorsoCols;
        bool rows = row >= HoleRow0 && row < HoleRow1;
        return rows && (face == 15 || face == 0 || face == 7 || face == 8);
    }

    /// <summary>
    /// Hunched barrel torso (faceted grid) with a hole straight through the chest: front and back windows
    /// joined by a glowing tunnel, broken ribs poking into it. Spine spikes, neck, shoulder mass.
    /// </summary>
    private static Mesh BuildTorso()
    {
        var m = new LowPolyMesh(4) { UvTile = 1f }; // 0 skin, 1 horn, 2 maw, 3 bone
        Vector3 axis(float y) => new(0f, y, 0.05f);
        for (int r = 0; r < TorsoY.Length - 1; r++)
        for (int f = 0; f < TorsoCols; f++)
        {
            if (InHole(r, f))
                continue;
            Vector3 bl = TorsoPoint(r, f), br = TorsoPoint(r, f + 1), tr = TorsoPoint(r + 1, f + 1), tl = TorsoPoint(r + 1, f);
            Vector3 c = (bl + br + tr + tl) * 0.25f;
            m.Quad(0, bl, br, tr, tl, c - axis(c.y));
        }
        // Neck cap (under the head) + bottom cap (inside the hips).
        int top = TorsoY.Length - 1;
        var ringTop = new Vector3[TorsoCols];
        var ringBot = new Vector3[TorsoCols];
        for (int c = 0; c < TorsoCols; c++)
        {
            ringTop[c] = TorsoPoint(top, c);
            ringBot[c] = TorsoPoint(0, c);
        }
        m.Fan(0, axis(TorsoY[top]) + Vector3.forward * 0.02f, ringTop, Vector3.up);
        m.Fan(0, axis(TorsoY[0]), ringBot, Vector3.down);

        // Tunnel: every boundary edge of the front window joined to its mirror on the back window. Charred black
        // inside with a burning rim at both openings (the iso camera looks down into it, not through it).
        void Edge(int ra, int ca, int rb, int cb)
        {
            Vector3 pa = TorsoPoint(ra, ca), pb = TorsoPoint(rb, cb);
            Vector3 qa = TorsoPoint(ra, 8 - ca), qb = TorsoPoint(rb, 8 - cb);
            Vector3 mid = (pa + pb) * 0.5f;
            Vector3 inward = new(-mid.x, HoleCentreY - mid.y, 0f);
            const float rim = 0.14f;
            Vector3 pa1 = Vector3.Lerp(pa, qa, rim), pb1 = Vector3.Lerp(pb, qb, rim);
            Vector3 qa1 = Vector3.Lerp(qa, pa, rim), qb1 = Vector3.Lerp(qb, pb, rim);
            m.Quad(2, pa, pb, pb1, pa1, inward);
            m.Quad(1, pa1, pb1, qb1, qa1, inward);
            m.Quad(2, qa1, qb1, qb, qa, inward);
        }
        for (int r = HoleRow0; r < HoleRow1; r++)
        foreach (int f in new[] { 15, 0 })
        {
            int fn = (f + 1) % TorsoCols;
            if (!InHole(r - 1, f)) Edge(r, f, r, fn);
            if (!InHole(r + 1, f)) Edge(r + 1, f, r + 1, fn);
            if (!InHole(r, f - 1)) Edge(r, f, r + 1, f);
            if (!InHole(r, f + 1)) Edge(r, fn, r + 1, fn);
        }
        // Broken ribs poking into the hole from both sides.
        foreach (float s in new[] { -1f, 1f })
        foreach (float y in new[] { 0.48f, 0.63f, 0.78f })
        {
            Vector3 at = new(s * 0.36f, y, 0.4f);
            Spike(m, 3, at, new Vector3(-s, (y - HoleCentreY) * -0.5f, 0.2f), 0.035f, 0.17f + 0.05f * Mathf.Sin(y * 40f));
        }

        // Spine spikes down the back (below + above the hole, between the wings).
        foreach (float y in new[] { 0.12f, 0.3f, 1.02f, 1.16f })
        {
            int ring = System.Array.FindIndex(TorsoY, v => v >= y);
            float bz = TorsoCz[ring] - TorsoRz[ring];
            Spike(m, 1, new Vector3(0f, y, bz + 0.03f), new Vector3(0f, 0.6f, -1f), 0.05f, 0.24f, 4);
        }
        // Pectoral slabs + shoulder mass (faceted bulges).
        foreach (float s in new[] { -1f, 1f })
        {
            Blob(m, 0, new Vector3(s * 0.4f, 1.06f, 0.34f), new Vector3(0.28f, 0.15f, 0.13f), 6);
            Blob(m, 0, new Vector3(s * 0.62f, 1.08f, 0f), new Vector3(0.3f, 0.2f, 0.36f), 6); // trapezius
        }
        return ToMesh(m);
    }

    private static Mesh BuildHips()
    {
        var m = new LowPolyMesh(3) { UvTile = 1f }; // 0 skin, 1 horn, 2 rag
        var frame = Matrix4x4.Scale(new Vector3(1.15f, 1f, 0.85f));
        m.Lathe(0, new[] { V(0.36f, 0.14f), V(0.44f, 0.02f), V(0.46f, -0.12f), V(0.38f, -0.24f), V(0.18f, -0.33f), V(0f, -0.34f) }, 10, frame, 90f);
        // Black horn belt with spikes.
        m.Lathe(1, new[] { V(0.47f, -0.02f), V(0.47f, 0.07f) }, 10, frame, 90f);
        for (int k = 0; k < 5; k++)
        {
            Vector3 d = LatheDir(30f + k * 30f);
            Spike(m, 1, Vector3.Scale(d * 0.52f, new Vector3(1.15f, 1f, 0.85f)) + Vector3.up * 0.025f, d + Vector3.down * 0.3f, 0.03f, 0.14f);
        }
        // Tattered rags front + back, two-sided, jagged ends.
        foreach (float z in new[] { 1f, -1f })
        {
            float zz = z * 0.41f, hw = z > 0f ? 0.2f : 0.28f, len = z > 0f ? 0.62f : 0.5f;
            Vector3 tl = new(-hw, 0.0f, zz), tr = new(hw, 0.0f, zz);
            Vector3 bl = new(-hw * 1.1f, -len, zz + z * 0.08f), br = new(hw * 1.1f, -len, zz + z * 0.08f);
            Tri2(m, 2, bl, br, tr);
            Tri2(m, 2, bl, tr, tl);
            Vector3[] teeth = { bl, new(-hw * 0.5f, -len - 0.14f, zz + z * 0.09f), new(0f, -len - 0.03f, zz + z * 0.085f), new(hw * 0.55f, -len - 0.18f, zz + z * 0.09f), br };
            for (int i = 0; i < teeth.Length - 2; i += 2)
                Tri2(m, 2, teeth[i], teeth[i + 1], teeth[i + 2]);
        }
        return ToMesh(m);
    }

    private static Mesh BuildHead()
    {
        var m = new LowPolyMesh(4) { UvTile = 0.6f }; // 0 skin, 1 horn, 2 bone, 3 maw
        m.Lathe(0, Cranium, 10, Matrix4x4.Scale(new Vector3(1f, 1f, CraniumDepth)), 90f);

        // Upper jaw / snout, flat nose slits, fangs, glowing palate.
        Frustum(m, 0, new Vector3(0f, 0.07f, 0.16f), new Vector2(0.3f, 0.16f), new Vector3(0f, 0.05f, 0.46f), new Vector2(0.17f, 0.1f));
        foreach (float s in new[] { -1f, 1f })
        {
            m.Quad(3, new Vector3(s * 0.02f, 0.085f, 0.463f), new Vector3(s * 0.06f, 0.085f, 0.462f),
                   new Vector3(s * 0.055f, 0.1f, 0.461f), new Vector3(s * 0.025f, 0.1f, 0.462f), Vector3.forward);
            Spike(m, 2, new Vector3(s * 0.065f, 0.005f, 0.4f), Vector3.down, 0.022f, 0.12f, 4);   // upper fang
            for (int k = 0; k < 3; k++)
                Spike(m, 2, new Vector3(s * 0.08f, 0.005f, 0.32f - k * 0.06f), Vector3.down, 0.012f, 0.05f, 3);
        }
        m.Quad(3, new Vector3(-0.12f, 0.0f, 0.18f), new Vector3(0.12f, 0.0f, 0.18f), new Vector3(0.07f, 0.0f, 0.44f), new Vector3(-0.07f, 0.0f, 0.44f), Vector3.down);
        // Back of the throat: glowing maw behind the jaws.
        m.Quad(3, new Vector3(-0.1f, -0.12f, 0.17f), new Vector3(0.1f, -0.12f, 0.17f), new Vector3(0.1f, 0.0f, 0.17f), new Vector3(-0.1f, 0.0f, 0.17f), Vector3.forward);

        // Heavy angry brow (V shape) over the eyes, cheek spikes, crown spikes.
        foreach (float s in new[] { -1f, 1f })
        {
            float z = CraniumFrontZ(0.11f, 0.22f);
            m.Box(0, new Vector3(s * 0.11f, 0.225f, z + 0.015f), new Vector3(0.17f, 0.055f, 0.09f), Quaternion.Euler(-15f, 0f, s * 20f));
            Spike(m, 1, new Vector3(s * 0.22f, 0.08f, 0.16f), new Vector3(s, -0.2f, 0.4f), 0.03f, 0.12f);
            Spike(m, 1, new Vector3(s * 0.2f, 0.02f, 0.1f), new Vector3(s, -0.4f, 0.2f), 0.025f, 0.09f);

            // Huge black horns: out, up, then hooking forward. Ridged rings along them.
            var pts = new[]
            {
                new Vector3(s * 0.17f, 0.32f, 0.04f), new Vector3(s * 0.4f, 0.42f, 0f), new Vector3(s * 0.6f, 0.62f, -0.07f),
                new Vector3(s * 0.67f, 0.88f, -0.02f), new Vector3(s * 0.61f, 1.08f, 0.12f), new Vector3(s * 0.5f, 1.18f, 0.3f),
            };
            var radii = new[] { 0.1f, 0.088f, 0.07f, 0.052f, 0.032f, 0f };
            Tube(m, 1, pts, radii, 6);
            for (int i = 1; i < 4; i++)
            {
                Vector3 d = (pts[i + 1] - pts[i - 1]).normalized;
                var frame = Matrix4x4.TRS(pts[i], Quaternion.FromToRotation(Vector3.up, d), Vector3.one);
                m.Lathe(1, new[] { V(radii[i] * 1.02f, -0.02f), V(radii[i] * 1.18f, 0f), V(radii[i] * 1.02f, 0.02f) }, 6, frame, 0f);
            }
        }
        for (int k = 0; k < 3; k++)
            Spike(m, 1, new Vector3((k - 1) * 0.08f, 0.38f, -0.18f), new Vector3((k - 1) * 0.3f, 0.6f, -1f), 0.035f, 0.16f);
        return ToMesh(m);
    }

    /// <summary>Lower jaw (pivot at the hinge): opens on Jaw X. Fangs up, glowing tongue bed, chin spikes.</summary>
    private static Mesh BuildJaw()
    {
        var m = new LowPolyMesh(4) { UvTile = 0.6f }; // 0 skin, 1 horn, 2 bone, 3 maw
        Frustum(m, 0, new Vector3(0f, -0.06f, 0.02f), new Vector2(0.3f, 0.1f), new Vector3(0f, -0.06f, 0.36f), new Vector2(0.16f, 0.07f));
        m.Quad(3, new Vector3(-0.11f, -0.0095f, 0.06f), new Vector3(0.11f, -0.0095f, 0.06f), new Vector3(0.06f, -0.024f, 0.34f), new Vector3(-0.06f, -0.024f, 0.34f), Vector3.up);
        foreach (float s in new[] { -1f, 1f })
        {
            Spike(m, 2, new Vector3(s * 0.055f, -0.03f, 0.32f), Vector3.up, 0.02f, 0.1f, 4);
            for (int k = 0; k < 3; k++)
                Spike(m, 2, new Vector3(s * 0.075f, -0.025f, 0.25f - k * 0.06f), Vector3.up, 0.011f, 0.045f, 3);
            Spike(m, 1, new Vector3(s * 0.05f, -0.1f, 0.3f), new Vector3(s * 0.3f, -1f, 0.4f), 0.025f, 0.1f);
        }
        return ToMesh(m);
    }

    /// <summary>Slanted angry eye slit (own renderer: ArchfiendEnemy flares it).</summary>
    private static Mesh BuildEye(float side)
    {
        var m = new LowPolyMesh(1);
        Vector3[] ring =
        {
            new(-side * 0.07f, -0.016f, 0f), new(0f, 0.024f, 0f), new(side * 0.08f, 0.038f, 0f), new(side * 0.015f, -0.03f, 0f),
        };
        m.Fan(0, new Vector3(side * 0.005f, 0f, 0.006f), ring, Vector3.forward);
        return ToMesh(m);
    }

    /// <summary>Arm space: shoulder at the origin, along -y, front +z. Huge deltoid, bicep, tricep, shoulder spikes.</summary>
    private static Mesh BuildUpperArm(float side)
    {
        var m = new LowPolyMesh(2) { UvTile = 1f }; // 0 skin, 1 horn
        m.Lathe(0, new[] { V(0.2f, 0.05f), V(0.25f, -0.12f), V(0.23f, -0.32f), V(0.2f, -0.5f), V(0.16f, -0.66f), V(0.15f, -0.74f) }, 8, Matrix4x4.identity, 0f);
        Blob(m, 0, new Vector3(side * 0.04f, -0.06f, 0f), new Vector3(0.3f, 0.27f, 0.29f), 8); // deltoid
        Blob(m, 0, new Vector3(0f, -0.36f, 0.08f), new Vector3(0.17f, 0.22f, 0.15f), 7);       // bicep
        Blob(m, 0, new Vector3(0f, -0.3f, -0.09f), new Vector3(0.16f, 0.24f, 0.13f), 7);       // tricep
        Spike(m, 1, new Vector3(side * 0.12f, 0.17f, 0f), new Vector3(side * 0.5f, 1f, 0f), 0.05f, 0.3f);
        Spike(m, 1, new Vector3(side * 0.22f, 0.08f, 0.1f), new Vector3(side, 0.6f, 0.3f), 0.04f, 0.22f);
        Spike(m, 1, new Vector3(side * 0.22f, 0.08f, -0.1f), new Vector3(side, 0.6f, -0.3f), 0.04f, 0.2f);
        return ToMesh(m);
    }

    /// <summary>Forearm space: elbow at the origin, along -y. Thick forearm, elbow spike, big hand, four long black claws + thumb claw.</summary>
    private static Mesh BuildForearm(float side)
    {
        var m = new LowPolyMesh(2) { UvTile = 1f }; // 0 skin, 1 horn
        m.Lathe(0, new[] { V(0.17f, 0.04f), V(0.21f, -0.1f), V(0.2f, -0.3f), V(0.15f, -0.55f), V(0.12f, -0.66f), V(0.13f, -0.72f) }, 8, Matrix4x4.identity, 0f);
        Blob(m, 0, new Vector3(side * 0.03f, -0.18f, 0.03f), new Vector3(0.19f, 0.2f, 0.17f), 7);
        Spike(m, 1, new Vector3(0f, -0.02f, -0.16f), new Vector3(0f, 0.3f, -1f), 0.045f, 0.22f);
        Spike(m, 1, new Vector3(side * 0.16f, -0.25f, -0.06f), new Vector3(side, 0.4f, -0.4f), 0.03f, 0.12f);
        Spike(m, 1, new Vector3(side * 0.14f, -0.42f, -0.05f), new Vector3(side, 0.4f, -0.4f), 0.025f, 0.1f);

        // Hand.
        m.Box(0, new Vector3(0f, -ForeLen - 0.08f, 0.02f), new Vector3(0.25f, 0.22f, 0.14f), Quaternion.identity);
        for (int k = 0; k < 4; k++)
        {
            float x = (k - 1.5f) * 0.058f;
            Vector3[] pts = { new(x, -ForeLen - 0.17f, 0.04f), new(x, -ForeLen - 0.32f, 0.1f), new(x * 1.1f, -ForeLen - 0.45f, 0.22f), new(x * 1.15f, -ForeLen - 0.5f, 0.38f) };
            Tube(m, 0, new[] { pts[0], pts[1] }, new[] { 0.036f, 0.032f }, 5); // finger
            Tube(m, 1, new[] { pts[1], pts[2], pts[3] }, new[] { 0.032f, 0.022f, 0f }, 5); // claw
        }
        float inner = -side;
        Vector3[] thumb = { new(inner * 0.13f, -ForeLen - 0.05f, 0.05f), new(inner * 0.18f, -ForeLen - 0.17f, 0.14f), new(inner * 0.16f, -ForeLen - 0.26f, 0.28f) };
        Tube(m, 1, thumb, new[] { 0.035f, 0.024f, 0f }, 5);
        return ToMesh(m);
    }

    private static Mesh BuildThigh()
    {
        var m = new LowPolyMesh(2) { UvTile = 1f };
        m.Lathe(0, new[] { V(0.26f, 0.06f), V(0.3f, -0.12f), V(0.27f, -0.45f), V(0.2f, -0.75f), V(0.17f, -0.87f) }, 8, Matrix4x4.identity, 0f);
        Blob(m, 0, new Vector3(0f, -0.35f, 0.1f), new Vector3(0.2f, 0.3f, 0.16f), 7); // quads
        Spike(m, 1, new Vector3(0f, -ThighLen + 0.02f, 0.17f), new Vector3(0f, 0.3f, 1f), 0.05f, 0.2f);
        return ToMesh(m);
    }

    private static Mesh BuildShin()
    {
        var m = new LowPolyMesh(2) { UvTile = 1f };
        m.Lathe(0, new[] { V(0.18f, 0.04f), V(0.21f, -0.15f), V(0.16f, -0.55f), V(0.12f, -0.85f) }, 8, Matrix4x4.identity, 0f);
        Blob(m, 0, new Vector3(0f, -0.25f, -0.08f), new Vector3(0.17f, 0.24f, 0.15f), 7); // calf
        Spike(m, 1, new Vector3(0f, -0.2f, -0.2f), new Vector3(0f, 0.4f, -1f), 0.04f, 0.18f);
        Spike(m, 1, new Vector3(0f, -0.42f, -0.17f), new Vector3(0f, 0.4f, -1f), 0.035f, 0.14f);
        return ToMesh(m);
    }

    /// <summary>Foot space: ankle at the origin, sole at -AnkleH. Heavy clawed foot: three toes with black talons, heel spur.</summary>
    private static Mesh BuildFoot()
    {
        var m = new LowPolyMesh(2) { UvTile = 1f };
        m.Box(0, new Vector3(0f, -AnkleH * 0.5f + 0.03f, 0.02f), new Vector3(0.3f, AnkleH + 0.06f, 0.3f), Quaternion.identity);
        for (int k = -1; k <= 1; k++)
        {
            float x = k * 0.095f;
            Frustum(m, 0, new Vector3(x, -0.07f, 0.12f), new Vector2(0.09f, 0.12f), new Vector3(x * 1.2f, -0.09f, 0.36f), new Vector2(0.07f, 0.08f));
            Tube(m, 1, new[] { new Vector3(x * 1.2f, -0.07f, 0.35f), new Vector3(x * 1.25f, -0.06f, 0.45f), new Vector3(x * 1.3f, -AnkleH + 0.005f, 0.55f) },
                 new[] { 0.035f, 0.025f, 0f }, 5);
        }
        Spike(m, 1, new Vector3(0f, -0.05f, -0.13f), new Vector3(0f, -0.3f, -1f), 0.04f, 0.16f);
        return ToMesh(m);
    }

    /// <summary>Wing space (right; left = mirrored x): root at the origin, arm bone to the wrist, inner membrane down to the back.</summary>
    private static Mesh BuildWing(float s)
    {
        var m = new LowPolyMesh(2) { UvTile = 1f }; // 0 horn bones, 1 membrane
        Vector3 X(Vector3 v) => new(v.x * s, v.y, v.z);
        Vector3 R0 = Vector3.zero, E = X(new Vector3(0.75f, 0.55f, -0.25f)), W = X(WingWrist);
        // Membrane meets the back at the side (B), so the chest hole stays see-through.
        Vector3 C = X(new Vector3(1.25f, -0.45f, -0.3f)), B = X(new Vector3(0.42f, -0.62f, 0.05f));
        Vector3 M = Vector3.Lerp(C, B, 0.5f) + new Vector3(0f, 0.22f, 0f);
        Tube(m, 0, new[] { R0, E, W }, new[] { 0.075f, 0.058f, 0.042f }, 5);
        Spike(m, 0, W, X(new Vector3(0.2f, 1f, 0.3f)), 0.035f, 0.2f);
        Tri2(m, 1, R0, E, W);
        Tri2(m, 1, R0, W, C);
        Tri2(m, 1, R0, C, M);
        Tri2(m, 1, R0, M, B);
        return ToMesh(m);
    }

    /// <summary>Wing tip space (origin = wrist): three finger bones and the scalloped outer membrane.</summary>
    private static Mesh BuildWingTip(float s)
    {
        var m = new LowPolyMesh(2) { UvTile = 1f };
        Vector3 X(Vector3 v) => new(v.x * s, v.y, v.z);
        Vector3 O = Vector3.zero;
        Vector3 F1 = X(new Vector3(0.95f, -0.35f, -0.05f)), F2 = X(new Vector3(0.55f, -1.15f, 0f)), F3 = X(new Vector3(-0.5f, -1.6f, 0.05f));
        Vector3 Scallop(Vector3 a, Vector3 b) => Vector3.Lerp(Vector3.Lerp(a, b, 0.5f), O, 0.28f);
        Vector3 M12 = Scallop(F1, F2), M23 = Scallop(F2, F3);
        foreach (var f in new[] { F1, F2, F3 })
        {
            Tube(m, 0, new[] { O, f }, new[] { 0.04f, 0.012f }, 4);
            Spike(m, 0, f, f.normalized, 0.012f, 0.08f, 3);
        }
        Tri2(m, 1, O, F1, M12);
        Tri2(m, 1, O, M12, F2);
        Tri2(m, 1, O, F2, M23);
        Tri2(m, 1, O, M23, F3);
        return ToMesh(m);
    }

    /// <summary>Tail segment i along local -z; spike on top; the last one ends in a black spade.</summary>
    private static Mesh BuildTail(int i)
    {
        var m = new LowPolyMesh(2) { UvTile = 1f };
        var frame = Matrix4x4.TRS(Vector3.zero, Quaternion.FromToRotation(Vector3.up, Vector3.back), Vector3.one);
        m.Lathe(0, new[] { V(TailRadii[i], -0.03f), V(TailRadii[i + 1], TailSeg + 0.02f) }, 6, frame, 90f);
        Spike(m, 1, new Vector3(0f, TailRadii[i] * 0.8f, -TailSeg * 0.4f), new Vector3(0f, 1f, -0.7f), TailRadii[i] * 0.35f, 0.08f + TailRadii[i] * 0.6f);
        if (i == TailCount - 1)
        {
            float z0 = -TailSeg;
            Vector3 l = new(-0.2f, 0f, z0 - 0.14f), r = new(0.2f, 0f, z0 - 0.14f), tip = new(0f, 0f, z0 - 0.5f), b = new(0f, 0f, z0 + 0.02f);
            Vector3 up = new(0f, 0.04f, z0 - 0.18f), dn = new(0f, -0.04f, z0 - 0.18f);
            foreach (var h in new[] { up, dn })
            {
                Vector3 n = h.y > 0f ? Vector3.up : Vector3.down;
                m.Triangle(1, b, l, h, n + Vector3.left);
                m.Triangle(1, b, r, h, n + Vector3.right);
                m.Triangle(1, l, tip, h, n + Vector3.left);
                m.Triangle(1, r, tip, h, n + Vector3.right);
            }
        }
        return ToMesh(m);
    }

    // ---------- Particles ----------

    private static ParticleSystem EyeFire(Transform head, string name, Vector3 at, Material mat)
    {
        var t = head.Find(name);
        var go = t != null ? t.gameObject : new GameObject(name);
        go.transform.SetParent(head, false);
        go.transform.localPosition = at + new Vector3(0f, 0.01f, 0.02f);
        go.transform.localRotation = Quaternion.Euler(-60f, 0f, 0f); // cone leans up + forward
        var ps = go.GetComponent<ParticleSystem>();
        if (ps == null)
            ps = go.AddComponent<ParticleSystem>();

        var main = ps.main;
        main.duration = 1f;
        main.loop = true;
        main.playOnAwake = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.75f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.4f, 1.1f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.11f);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.18f, 0.1f), new Color(1f, 0.6f, 0.25f));
        main.gravityModifier = -0.35f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.scalingMode = ParticleSystemScalingMode.Hierarchy;
        main.maxParticles = 60;

        var emission = ps.emission;
        emission.rateOverTime = 28f;
        emission.rateOverDistance = 6f;

        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 18f;
        shape.radius = 0.02f;

        var size = ps.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));

        var noise = ps.noise;
        noise.enabled = true;
        noise.strength = 0.4f;
        noise.frequency = 2f;

        SetupRenderer(go, mat, ParticleSystemRenderMode.Billboard);
        return ps;
    }

    private static ParticleSystem StepDust(Transform root, Material mat)
    {
        var t = root.Find("StepDust");
        var go = t != null ? t.gameObject : new GameObject("StepDust");
        go.transform.SetParent(root, false);
        go.transform.localPosition = Vector3.zero;
        go.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f); // circle shape lies flat
        var ps = go.GetComponent<ParticleSystem>();
        if (ps == null)
            ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.loop = false;
        main.playOnAwake = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 1f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(1.5f, 4f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.35f, 0.8f);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.startColor = new Color(1f, 1f, 1f, 1f);
        main.gravityModifier = -0.04f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 120;
        var emission = ps.emission;
        emission.rateOverTime = 0f;
        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = 0.35f;
        var limit = ps.limitVelocityOverLifetime;
        limit.enabled = true;
        limit.drag = 3f;
        var size = ps.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.6f, 1f, 1.6f));
        var col = ps.colorOverLifetime;
        col.enabled = true;
        col.color = new ParticleSystem.MinMaxGradient(Fade(Color.white, 0.15f));
        SetupRenderer(go, mat, ParticleSystemRenderMode.Billboard);
        return ps;
    }

    /// <summary>Lava eruption: crack decal (flat), fire geysers (flipbook), lava blobs, orange light flash.</summary>
    private static LavaEruptionVfx LavaEruption(Transform root, Material crackMat, Material fireMat, Material emberMat)
    {
        var t = root.Find("LavaEruption");
        var go = t != null ? t.gameObject : new GameObject("LavaEruption");
        go.transform.SetParent(root, false);
        go.transform.localPosition = Vector3.zero;
        var vfx = go.GetComponent<LavaEruptionVfx>();
        if (vfx == null)
            vfx = go.AddComponent<LavaEruptionVfx>();

        ParticleSystem Child(string name)
        {
            var c = go.transform.Find(name);
            var cgo = c != null ? c.gameObject : new GameObject(name);
            cgo.transform.SetParent(go.transform, false);
            cgo.transform.localPosition = Vector3.zero;
            cgo.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f); // shapes emit upward / lie flat
            var ps = cgo.GetComponent<ParticleSystem>();
            if (ps == null)
                ps = cgo.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = false;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = ps.emission;
            emission.rateOverTime = 0f;
            return ps;
        }

        // Cracks: one flat glowing decal that flares and fades.
        var cracks = Child("Cracks");
        {
            var main = cracks.main;
            main.duration = 0.1f;
            main.startLifetime = 1.8f;
            main.startSpeed = 0f;
            main.startSize = 11f;
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.maxParticles = 1;
            var emission = cracks.emission;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 1) });
            cracks.transform.localPosition = new Vector3(0f, 0.04f, 0f);
            var shape = cracks.shape;
            shape.enabled = false;
            var col = cracks.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(1f, 0.5f, 0.3f), 0.5f), new GradientColorKey(new Color(0.6f, 0.1f, 0.05f), 1f) },
                      new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.9f, 0.4f), new GradientAlphaKey(0f, 1f) });
            col.color = new ParticleSystem.MinMaxGradient(g);
            var r = SetupRenderer(cracks.gameObject, crackMat, ParticleSystemRenderMode.HorizontalBillboard);
            r.sortingFudge = 10f;
        }

        // Geysers: fire columns shooting up across the circle.
        var geysers = Child("Geysers");
        {
            var main = geysers.main;
            main.duration = 0.4f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, 1.1f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(5f, 11f);
            main.startSize = new ParticleSystem.MinMaxCurve(1.3f, 2.6f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.gravityModifier = 0.9f;
            main.maxParticles = 100;
            var emission = geysers.emission;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 40), new ParticleSystem.Burst(0.12f, 30), new ParticleSystem.Burst(0.25f, 20) });
            var shape = geysers.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 6f;
            shape.radius = 4f;
            shape.radiusThickness = 1f;
            var sheet = geysers.textureSheetAnimation;
            sheet.enabled = true;
            sheet.numTilesX = 4;
            sheet.numTilesY = 4;
            var size = geysers.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.6f, 1f, 1.3f));
            var col = geysers.colorOverLifetime;
            col.enabled = true;
            col.color = new ParticleSystem.MinMaxGradient(Fade(new Color(1f, 0.7f, 0.4f), 0.2f));
            SetupRenderer(geysers.gameObject, fireMat, ParticleSystemRenderMode.Billboard);
        }

        // Blobs: pixel lava droplets thrown up and raining back down.
        var blobs = Child("Blobs");
        {
            var main = blobs.main;
            main.duration = 0.3f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.9f, 1.5f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(4f, 10f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.3f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.6f, 0.2f), new Color(1f, 0.25f, 0.08f));
            main.gravityModifier = 2f;
            main.maxParticles = 90;
            var emission = blobs.emission;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 60), new ParticleSystem.Burst(0.15f, 25) });
            var shape = blobs.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 25f;
            shape.radius = 4f;
            var size = blobs.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.3f));
            var coll = blobs.collision;
            coll.enabled = true;
            coll.type = ParticleSystemCollisionType.World;
            coll.mode = ParticleSystemCollisionMode.Collision3D;
            coll.collidesWith = 1 << 12; // Environment (floor)
            coll.dampen = 0.8f;
            coll.bounce = 0.1f;
            coll.lifetimeLoss = 0.4f;
            SetupRenderer(blobs.gameObject, emberMat, ParticleSystemRenderMode.Billboard);
        }

        // Light flash.
        var lt = go.transform.Find("Flash");
        var lgo = lt != null ? lt.gameObject : new GameObject("Flash");
        lgo.transform.SetParent(go.transform, false);
        lgo.transform.localPosition = new Vector3(0f, 1.2f, 0f);
        var light = lgo.GetComponent<Light>();
        if (light == null)
            light = lgo.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = new Color(1f, 0.42f, 0.15f);
        light.shadows = LightShadows.None;
        light.enabled = false;

        var so = new SerializedObject(vfx);
        so.FindProperty("cracks").objectReferenceValue = cracks;
        so.FindProperty("geysers").objectReferenceValue = geysers;
        so.FindProperty("blobs").objectReferenceValue = blobs;
        so.FindProperty("flash").objectReferenceValue = light;
        so.ApplyModifiedPropertiesWithoutUndo();
        foreach (Transform c in go.GetComponentsInChildren<Transform>(true))
            c.gameObject.layer = 0;
        return vfx;
    }

    private static Gradient Fade(Color c, float holdUntil)
    {
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(c, 0f), new GradientColorKey(c, 1f) },
                  new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, holdUntil), new GradientAlphaKey(0f, 1f) });
        return g;
    }

    private static ParticleSystemRenderer SetupRenderer(GameObject go, Material mat, ParticleSystemRenderMode mode)
    {
        var r = go.GetComponent<ParticleSystemRenderer>();
        r.renderMode = mode;
        r.sharedMaterial = mat;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
        return r;
    }

    // ---------- Materials ----------

    private static Material DemonOnce(string name, Texture2D tex, Color veins, float selfLight)
    {
        string path = $"{Folder}/{name}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m != null)
            return m;
        m = new Material(Shader.Find("Survivors/DemonSkin")) { name = name };
        AssetDatabase.CreateAsset(m, path);
        m.SetTexture("_BaseMap", tex);
        m.SetColor("_BaseColor", Color.white);
        m.SetColor("_VeinColor", veins);
        m.SetFloat("_VeinMin", 0.12f);
        m.SetFloat("_Smoothness", 0.05f);
        m.SetFloat("_SelfLight", selfLight);
        EditorUtility.SetDirty(m);
        return m;
    }

    private enum ParticleBlend { Opaque, Alpha, Additive }

    private static Material ParticleOnce(string name, Texture2D tex, Color color, ParticleBlend blend)
    {
        string path = $"{Folder}/{name}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m != null)
            return m;
        m = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit")) { name = name };
        AssetDatabase.CreateAsset(m, path);
        if (tex != null)
            m.SetTexture("_BaseMap", tex);
        m.SetColor("_BaseColor", color);
        if (blend != ParticleBlend.Opaque)
        {
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", blend == ParticleBlend.Additive ? 2f : 0f);
            m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)(blend == ParticleBlend.Additive ? UnityEngine.Rendering.BlendMode.One : UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha));
            m.SetFloat("_SrcBlendAlpha", (float)UnityEngine.Rendering.BlendMode.One);
            m.SetFloat("_DstBlendAlpha", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.SetKeyword(new UnityEngine.Rendering.LocalKeyword(m.shader, "_SURFACE_TYPE_TRANSPARENT"), true);
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        }
        EditorUtility.SetDirty(m);
        return m;
    }

    /// <summary>Bilinear soft texture (puffs, crack decal), rewritten on every build.</summary>
    private static Texture2D SoftTex(string name, int size, System.Func<float, float, Color> fn)
    {
        string path = $"{Folder}/{name}.png";
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
            tex.SetPixel(x, y, fn((x + 0.5f) / size * 2f - 1f, (y + 0.5f) / size * 2f - 1f));
        tex.Apply();
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(path);
        var imp = (TextureImporter)AssetImporter.GetAtPath(path);
        imp.wrapMode = TextureWrapMode.Clamp;
        imp.mipmapEnabled = true;
        imp.alphaIsTransparency = true;
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    private static Color PuffPixel(float x, float y)
    {
        float d = Mathf.Sqrt(x * x + y * y);
        float a = Mathf.Clamp01(1f - d);
        return new Color(1f, 1f, 1f, a * a * (3f - 2f * a));
    }

    /// <summary>Radial lava cracks: bright jagged spokes + two broken rings, glowing core (additive: black = nothing).</summary>
    private static Color CrackPixel(float x, float y)
    {
        float r = Mathf.Sqrt(x * x + y * y);
        if (r > 1f)
            return Color.black;
        float a = Mathf.Atan2(y, x);
        float wob = Mathf.Sin(r * 23f + a * 3f) * 0.05f + Mathf.Sin(r * 41f) * 0.02f;
        float spokes = Mathf.Abs(Mathf.Sin((a + wob) * 7f));
        float line = Mathf.Clamp01(1f - spokes / 0.12f) * Mathf.Clamp01(1f - r * 0.9f + 0.2f);
        float ring1 = Mathf.Clamp01(1f - Mathf.Abs(r - 0.45f - Mathf.Sin(a * 5f) * 0.04f) / 0.03f) * (Mathf.Sin(a * 3f + 1f) > -0.3f ? 1f : 0f);
        float ring2 = Mathf.Clamp01(1f - Mathf.Abs(r - 0.78f - Mathf.Sin(a * 7f) * 0.04f) / 0.025f) * (Mathf.Sin(a * 4f) > 0f ? 1f : 0f);
        float core = Mathf.Clamp01(1f - r / 0.22f);
        float v = Mathf.Clamp01(Mathf.Max(Mathf.Max(line, ring1), Mathf.Max(ring2, core)) * Mathf.Clamp01((1f - r) * 6f));
        return new Color(v, v * v * 0.8f, v * v * v * 0.4f, 1f);
    }

    // ---------- Posing: model-space targets -> two-bone IK -> local rotations ----------

    private sealed class KPose
    {
        public Vector3 HipsPos = HipsRest, HipsEuler, TorsoEuler = new(16f, 0f, 0f), HeadLook = new(-6f, 0f, 0f);
        public float Jaw = 6f;
        public Vector3 FootL = new(-0.38f, AnkleH, 0.05f), FootR = new(0.38f, AnkleH, 0.05f);
        public float FootYawL = -8f, FootYawR = 8f, FootPitchL, FootPitchR;
        public Vector3 KneePoleL = new(-0.2f, 0f, 1f), KneePoleR = new(0.2f, 0f, 1f);
        public Vector3 HandL = new(-1.06f, 1.2f, 0.28f), HandR = new(1.06f, 1.2f, 0.28f);
        public Vector3 PoleL = new(-0.5f, -0.1f, -1f), PoleR = new(0.5f, -0.1f, -1f);
        public Vector3 Wing = new(0f, 32f, 22f);    // right wing euler; left mirrored (half open: reads from above)
        public Vector3 WingTip = new(0f, 22f, 0f);
        public float TailPhase, TailSway = 1f, TailLift;
    }

    private static float ikShortfall;
    private static readonly Dictionary<string, Vector3> lastEuler = new();

    private static AnimationClip Clip(string name, float length, int samples, bool loop, System.Action<float, ClipSampler> fn)
    {
        lastEuler.Clear();
        ikShortfall = 0f;
        var clip = SaveClip(Folder, name, length, samples, loop, fn);
        if (ikShortfall > 0.005f)
            Debug.LogWarning($"Archfiend {name}: a hand or foot target is out of reach by {ikShortfall * 100f:F1} cm (pose constants).");
        return clip;
    }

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

    private static Quaternion SegRot(Vector3 dir, Vector3 front)
    {
        Vector3 y = -dir.normalized;
        Vector3 z = Vector3.ProjectOnPlane(front, y);
        if (z.sqrMagnitude < 1e-6f)
            z = Vector3.ProjectOnPlane(Vector3.forward, y);
        return Quaternion.LookRotation(z.normalized, y);
    }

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
        RotQ(s, "Hips/Torso/Head/Jaw", Quaternion.Euler(p.Jaw, 0f, 0f));

        foreach (bool left in new[] { true, false })
        {
            string sd = left ? "L" : "R";
            SolveLimb(torsoM.MultiplyPoint3x4(left ? ShoulderL : ShoulderR), left ? p.HandL : p.HandR, left ? p.PoleL : p.PoleR,
                      UpperLen, ForeLen, -1f, out Quaternion up, out Quaternion fore);
            RotQ(s, $"Hips/Torso/Arm{sd}", Quaternion.Inverse(torsoRot) * up);
            RotQ(s, $"Hips/Torso/Arm{sd}/Forearm{sd}", Quaternion.Inverse(up) * fore);

            Vector3 w = left ? new Vector3(p.Wing.x, -p.Wing.y, -p.Wing.z) : p.Wing;
            Vector3 wt = left ? new Vector3(p.WingTip.x, -p.WingTip.y, -p.WingTip.z) : p.WingTip;
            RotQ(s, $"Hips/Torso/Wing{sd}", Quaternion.Euler(w));
            RotQ(s, $"Hips/Torso/Wing{sd}/WingTip{sd}", Quaternion.Euler(wt));

            Vector3 hip = hipsM.MultiplyPoint3x4(left ? HipJointL : HipJointR);
            Quaternion footRot = Quaternion.Euler(left ? p.FootPitchL : p.FootPitchR, left ? p.FootYawL : p.FootYawR, 0f);
            SolveLimb(hip, left ? p.FootL : p.FootR, left ? p.KneePoleL : p.KneePoleR, ThighLen, ShinLen, 1f, out Quaternion thigh, out Quaternion shin);
            RotQ(s, "Hips/Leg" + sd, Quaternion.Inverse(hipsRot) * thigh);
            RotQ(s, $"Hips/Leg{sd}/Shin{sd}", Quaternion.Inverse(thigh) * shin);
            RotQ(s, $"Hips/Leg{sd}/Shin{sd}/Foot{sd}", Quaternion.Inverse(shin) * footRot);
        }

        string path = "Hips";
        for (int i = 0; i < TailCount; i++)
        {
            path += $"/Tail{i}";
            float yaw = p.TailSway * (5f + 3f * i) * Mathf.Sin(p.TailPhase - i * 0.7f);
            float pitch = TailRestPitch[i] + p.TailLift * (i == 0 ? 2f : 1f) * 6f;
            RotQ(s, path, Quaternion.Euler(pitch, yaw, 0f));
        }
    }

    private static void IdlePose(float u, ClipSampler s)
    {
        float ph = u * Mathf.PI * 2f, sn = Mathf.Sin(ph);
        var p = new KPose();
        p.HipsPos = HipsRest + Vector3.down * (0.015f * (0.5f + 0.5f * sn));
        p.TorsoEuler = new Vector3(16f - 2.5f * sn, 2f * Mathf.Sin(ph + 1f), 0f);
        p.HeadLook = new Vector3(-6f + 2f * sn, 8f * Mathf.Sin(ph + 0.5f), 2f * Mathf.Sin(ph + 2f));
        p.Jaw = 6f + 4f * (0.5f + 0.5f * Mathf.Sin(ph - 0.6f));
        p.HandL += new Vector3(-0.02f * sn, 0.03f * sn, 0.03f * Mathf.Sin(ph + 0.5f));
        p.HandR += new Vector3(0.02f * sn, 0.03f * sn, 0.03f * Mathf.Sin(ph + 2f));
        p.Wing = new Vector3(0f, 32f - 5f * sn, 22f + 4f * sn);
        p.WingTip = new Vector3(0f, 22f - 6f * sn, 0f);
        p.TailPhase = ph;
        p.TailSway = 0.8f;
        Apply(p, s);
    }

    /// <summary>Body travel over the walk cycle with the lurch (normalised: 1 = cycle distance).</summary>
    private static float Travel(float u) => u - Lurch / (4f * Mathf.PI) * Mathf.Sin(4f * Mathf.PI * u);

    /// <summary>
    /// Slow heavy stride. Each foot lifts high, hangs, then slams down; the body nearly stops on the slam
    /// (planted feet follow the lurching travel), hips sink, torso lurches, arms swing and jolt, wings bounce.
    /// </summary>
    private static void WalkPose(float u, ClipSampler s)
    {
        float ph = u * Mathf.PI * 2f;
        float step = Mathf.Repeat(u * 2f, 1f);
        float impact = Mathf.Exp(-step * 9f);
        var p = new KPose();
        Vector3 Foot(float q, float x)
        {
            if (q < 0.5f)
                return new Vector3(x, AnkleH, Stride - 4f * Stride * (Travel(q) - Travel(0f)));
            float w = (q - 0.5f) / 0.5f;
            float lift = w < 0.4f ? Mathf.SmoothStep(0f, 1f, w / 0.4f) : w < 0.75f ? 1f : 1f - Mathf.Pow((w - 0.75f) / 0.25f, 2f);
            float z = -Stride + 2f * Stride * Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(w / 0.8f));
            return new Vector3(x, AnkleH + 0.42f * lift, z);
        }
        float qL = u, qR = Mathf.Repeat(u + 0.5f, 1f);
        p.FootL = Foot(qL, -0.38f);
        p.FootR = Foot(qR, 0.38f);
        p.FootPitchL = qL >= 0.5f ? -12f * Mathf.Sin(Mathf.PI * (qL - 0.5f) * 2f) : 0f;
        p.FootPitchR = qR >= 0.5f ? -12f * Mathf.Sin(Mathf.PI * (qR - 0.5f) * 2f) : 0f;

        float sway = Mathf.Cos(ph - 0.9f);
        p.HipsPos = new Vector3(-0.08f * sway, 1.4f + 0.05f * Mathf.Sin(Mathf.PI * step) - 0.13f * impact, 0.04f);
        p.HipsEuler = new Vector3(3f + 2f * impact, 9f * Mathf.Cos(ph), 5f * sway);
        p.TorsoEuler = new Vector3(18f + 7f * impact, -11f * Mathf.Cos(ph), -4f * sway);
        p.HeadLook = new Vector3(-6f - 5f * impact, -3f * Mathf.Cos(ph), 0f);
        p.Jaw = 8f + 10f * impact;

        float swingL = p.FootR.z / Stride, swingR = p.FootL.z / Stride; // arms swing with the opposite leg
        p.HandL = new Vector3(-1.06f, 1.18f + 0.1f * Mathf.Max(0f, swingL) - 0.08f * impact, 0.3f + 0.42f * swingL);
        p.HandR = new Vector3(1.06f, 1.18f + 0.1f * Mathf.Max(0f, swingR) - 0.08f * impact, 0.3f + 0.42f * swingR);

        p.Wing = new Vector3(0f, 32f, 22f - 14f * impact);
        p.WingTip = new Vector3(0f, 22f + 20f * impact, 0f);
        p.TailPhase = ph;
        p.TailSway = 1.2f;
        p.TailLift = -impact;
        Apply(p, s);
    }

    /// <summary>
    /// Ground Slam: rears up on the left leg, right knee high, arms raised, wings spread, roaring; then drives
    /// the foot down (impact at StompImpact) into a deep crouch, fists swinging down; settles half up.
    /// </summary>
    private static void StompPose(float u, ClipSampler s)
    {
        var rest = new KPose();
        var p = new KPose();
        float raise = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(u / 0.45f));
        float slam = Mathf.Clamp01((u - 0.45f) / (StompImpact - 0.45f));
        slam *= slam; // accelerates into the floor
        float after = Mathf.Clamp01((u - StompImpact) / (1f - StompImpact));
        float bounce = after > 0f ? Mathf.Sin(Mathf.PI * Mathf.Clamp01(after / 0.35f)) : 0f;
        float settle = Mathf.SmoothStep(0f, 1f, after);

        Vector3 footUp = new(0.46f, 0.78f, 0.45f), footDown = new(0.42f, AnkleH, 0.62f);
        p.FootR = after > 0f ? footDown : Vector3.Lerp(Vector3.Lerp(rest.FootR, footUp, raise), footDown, slam);
        p.FootL = new Vector3(-0.42f, AnkleH, -0.05f);
        p.KneePoleR = Vector3.Lerp(rest.KneePoleR, new Vector3(0.1f, 0.4f, 1f), raise * (1f - slam));
        p.FootPitchR = -20f * raise * (1f - slam);

        // Hips: stand tall over the left leg, then drop hard into the crouch, then rise half way.
        Vector3 hipsUp = new(-0.14f, 1.52f, -0.06f), hipsCrouch = new(0.02f, 1.08f, 0.12f), hipsAfter = new(0f, 1.26f, 0.06f);
        Vector3 hips = Vector3.Lerp(Vector3.Lerp(rest.HipsPos, hipsUp, raise), hipsCrouch, slam);
        if (after > 0f)
            hips = Vector3.Lerp(hipsCrouch, hipsAfter, settle) + Vector3.down * 0.06f * bounce;
        p.HipsPos = hips;
        p.HipsEuler = Vector3.Lerp(new Vector3(-6f * raise, 0f, -7f * raise), new Vector3(10f, 0f, 2f), Mathf.Max(slam, after > 0f ? 1f : 0f));

        float lean = after > 0f ? Mathf.Lerp(38f, 26f, settle) : Mathf.Lerp(Mathf.Lerp(16f, -6f, raise), 38f, slam);
        p.TorsoEuler = new Vector3(lean, 0f, Mathf.Lerp(4f * raise, 0f, slam));
        float look = after > 0f ? Mathf.Lerp(-28f, -12f, settle) : Mathf.Lerp(Mathf.Lerp(-6f, -30f, raise), -28f, slam);
        p.HeadLook = new Vector3(look, 0f, 0f);
        p.Jaw = after > 0f ? Mathf.Lerp(32f, 12f, settle) : Mathf.Lerp(6f + 18f * raise, 32f, slam);

        Vector3 hlUp = new(-1.25f, 2.95f, 0.25f), hrUp = new(1.25f, 2.95f, 0.25f);
        Vector3 hlDown = new(-0.95f, 0.75f, 0.85f), hrDown = new(0.95f, 0.75f, 0.85f);
        Vector3 hlAfter = new(-1.02f, 0.95f, 0.6f), hrAfter = new(1.02f, 0.95f, 0.6f);
        p.HandL = after > 0f ? Vector3.Lerp(hlDown, hlAfter, settle) : Vector3.Lerp(Vector3.Lerp(rest.HandL, hlUp, raise), hlDown, slam);
        p.HandR = after > 0f ? Vector3.Lerp(hrDown, hrAfter, settle) : Vector3.Lerp(Vector3.Lerp(rest.HandR, hrUp, raise), hrDown, slam);
        p.PoleL = Vector3.Lerp(rest.PoleL, new Vector3(-1f, -0.4f, -0.3f), raise * (1f - slam));
        p.PoleR = Vector3.Lerp(rest.PoleR, new Vector3(1f, -0.4f, -0.3f), raise * (1f - slam));

        Vector3 wingSpread = new(0f, 8f, 34f), wingDown = new(0f, 40f, -12f);
        p.Wing = after > 0f ? Vector3.Lerp(wingDown, rest.Wing, settle) : Vector3.Lerp(Vector3.Lerp(rest.Wing, wingSpread, raise), wingDown, slam);
        p.WingTip = after > 0f ? Vector3.Lerp(new Vector3(0f, 30f, 0f), rest.WingTip, settle)
                               : Vector3.Lerp(Vector3.Lerp(rest.WingTip, new Vector3(0f, -8f, 0f), raise), new Vector3(0f, 30f, 0f), slam);
        p.TailPhase = u * 6f;
        p.TailSway = 0.6f;
        p.TailLift = after > 0f ? Mathf.Lerp(3f, 0f, settle) : Mathf.Lerp(-1f * raise, 3f, slam);
        Apply(p, s);
    }

    /// <summary>
    /// Hellfire Nova: plants wide, arches the back, stares up at the sky, jaw wide open, arms flung out,
    /// wings spread high; from about a third in he jitters back and forth (irregular high-frequency shake).
    /// Peak (fireballs) at ScreamPeak; the pose holds, still shaking, to the end.
    /// </summary>
    private static void ScreamPose(float u, ClipSampler s)
    {
        var rest = new KPose();
        var p = new KPose();
        float a = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(u / 0.4f));
        float shakeAmt = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.25f, 0.45f, u)) * (1f - 0.4f * Mathf.InverseLerp(0.85f, 1f, u));
        float t = u * ScreamLength;
        float j = (Mathf.Sin(t * 2f * Mathf.PI * 11f) * 0.7f + Mathf.Sin(t * 2f * Mathf.PI * 17.3f + 1.3f) * 0.3f) * shakeAmt;
        float j2 = (Mathf.Sin(t * 2f * Mathf.PI * 13.7f + 0.4f) * 0.6f + Mathf.Sin(t * 2f * Mathf.PI * 7.1f) * 0.4f) * shakeAmt;

        p.FootL = Vector3.Lerp(rest.FootL, new Vector3(-0.58f, AnkleH, 0.12f), a);
        p.FootR = Vector3.Lerp(rest.FootR, new Vector3(0.58f, AnkleH, -0.08f), a);
        p.FootYawL = -18f * a;
        p.FootYawR = 18f * a;
        p.HipsPos = Vector3.Lerp(rest.HipsPos, new Vector3(0f, 1.36f, -0.12f), a) + new Vector3(0.02f * j2, 0f, 0.06f * j);
        p.HipsEuler = new Vector3(-8f * a, 2f * j2, 1.5f * j);
        p.TorsoEuler = new Vector3(Mathf.Lerp(16f, -36f, a) + 3f * j, 4f * j2, 3f * j);
        p.HeadLook = new Vector3(Mathf.Lerp(-6f, -68f, a) + 5f * j2, 6f * j, 4f * j2);
        p.Jaw = Mathf.Lerp(6f, 42f, a) + 4f * j;

        Vector3 hl = new(-1.92f, 2.78f, -0.5f), hr = new(1.92f, 2.78f, -0.5f);
        p.HandL = Vector3.Lerp(rest.HandL, hl, a) + new Vector3(0f, 0.06f * j, 0.06f * j2);
        p.HandR = Vector3.Lerp(rest.HandR, hr, a) + new Vector3(0f, -0.06f * j2, 0.06f * j);
        p.PoleL = Vector3.Lerp(rest.PoleL, new Vector3(-0.2f, -1f, -0.4f), a);
        p.PoleR = Vector3.Lerp(rest.PoleR, new Vector3(0.2f, -1f, -0.4f), a);

        p.Wing = Vector3.Lerp(rest.Wing, new Vector3(-10f, 0f, 42f), a) + new Vector3(0f, 3f * j, 3f * j2);
        p.WingTip = Vector3.Lerp(rest.WingTip, new Vector3(0f, -12f, 0f), a);
        p.TailPhase = t * 9f;
        p.TailSway = 0.6f + 0.6f * a;
        p.TailLift = 2f * a;
        Apply(p, s);
    }

    private static AnimatorController BuildController(AnimationClip idle, AnimationClip walk, AnimationClip stomp, AnimationClip scream)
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
        controller.AddParameter("Stomp", AnimatorControllerParameterType.Bool);
        controller.AddParameter(new AnimatorControllerParameter { name = "StompRate", type = AnimatorControllerParameterType.Float, defaultFloat = 1f });
        controller.AddParameter("Scream", AnimatorControllerParameterType.Bool);
        controller.AddParameter(new AnimatorControllerParameter { name = "ScreamRate", type = AnimatorControllerParameterType.Float, defaultFloat = 1f });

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
        foreach (var (name, clip, rate) in new[] { ("Stomp", stomp, "StompRate"), ("Scream", scream, "ScreamRate") })
        {
            AnimatorState st = sm.AddState(name);
            st.motion = clip;
            st.speedParameter = rate;
            st.speedParameterActive = true;
            AnimatorStateTransition into = sm.AddAnyStateTransition(st);
            into.AddCondition(AnimatorConditionMode.If, 0f, name);
            into.hasExitTime = false;
            into.duration = 0.1f;
            into.canTransitionToSelf = false;
            AnimatorStateTransition back = st.AddTransition(loco);
            back.AddCondition(AnimatorConditionMode.IfNot, 0f, name);
            back.hasExitTime = false;
            back.duration = 0.35f;
        }
        EditorUtility.SetDirty(controller);
        return controller;
    }

    // ---------- 16 px textures ----------

    /// <summary>16 x 16 vein mask (wraps): two winding veins with branches.</summary>
    private static bool Vein(int x, int y)
    {
        int v1 = 4 + Mathf.RoundToInt(1.6f * Mathf.Sin(y * Mathf.PI * 2f / 16f * 2f));
        int v2 = 12 + Mathf.RoundToInt(1.4f * Mathf.Sin(y * Mathf.PI * 2f / 16f + 1.5f));
        if (x == v1 || x == v2)
            return true;
        // Branches: short diagonals leaving the veins.
        if (y >= 3 && y <= 6 && x == v1 + (y - 2))
            return true;
        if (y >= 10 && y <= 13 && x == v2 - (y - 9))
            return true;
        if (y == 8 && x > v1 && x < v1 + 4)
            return true;
        return false;
    }

    private static Color SkinPixel(int x, int y, System.Random r)
    {
        var c = new Color(0.4f, 0.045f, 0.035f) * Pick(r, 0.94f, 1f, 1f, 1.05f);
        if ((x * 7 + y * 3) % 29 == 0) c = new Color(0.3f, 0.035f, 0.03f);       // dark scales / pores
        if (r.NextDouble() < 0.015) c = new Color(0.5f, 0.09f, 0.06f);            // raw highlights
        bool vein = Vein(x, y);
        if (vein) c = new Color(0.3f, 0.02f, 0.02f);
        c.a = vein ? 1f : 0f;
        return c;
    }

    private static Color MembranePixel(int x, int y, System.Random r)
    {
        var c = new Color(0.26f, 0.03f, 0.03f) * Pick(r, 0.85f, 1f, 1.1f);
        if (r.NextDouble() < 0.05) c = new Color(0.08f, 0.01f, 0.01f);           // tears / holes
        bool vein = x == 7 + Mathf.RoundToInt(2f * Mathf.Sin(y * 0.4f)) || (y == 5 && x < 7) || (y == 12 && x > 7);
        c.a = vein ? 1f : 0f;
        return c;
    }

    private static Color HornPixel(int x, int y, System.Random r)
    {
        var c = new Color(0.05f, 0.045f, 0.05f) * Pick(r, 0.8f, 1f, 1.25f);
        if (y % 4 == 0) c = new Color(0.12f, 0.05f, 0.05f);                       // growth ridges
        if (r.NextDouble() < 0.04) c = new Color(0.22f, 0.2f, 0.2f);             // glints
        c.a = 1f;
        return c;
    }

    private static Color BonePixel(int x, int y, System.Random r)
    {
        var c = new Color(0.82f, 0.76f, 0.6f) * Pick(r, 0.85f, 1f, 1.05f);
        if (y < 3) c *= 0.7f;                                                     // stained root
        if (r.NextDouble() < 0.06) c = new Color(0.45f, 0.08f, 0.06f);           // blood
        c.a = 1f;
        return c;
    }

    private static Color RagPixel(int x, int y, System.Random r)
    {
        var c = new Color(0.09f, 0.07f, 0.07f) * Pick(r, 0.8f, 1f, 1.2f);
        if (x % 5 == 0) c *= 0.7f;                                                // folds
        if (r.NextDouble() < 0.06) c = new Color(0.35f, 0.08f, 0.03f);           // smouldering
        c.a = 1f;
        return c;
    }

    private static Color MawPixel(int x, int y, System.Random r)
    {
        var c = new Color(1f, Pick(r, 0.12f, 0.2f, 0.3f), 0.05f) * Pick(r, 0.6f, 0.85f, 1f);
        if ((x + y * 2) % 7 == 0) c = new Color(1f, 0.6f, 0.2f);                  // hot spots
        c.a = 1f;
        return c;
    }

    private static Color EyePixel(int x, int y, System.Random r)
    {
        float d = Mathf.Max(Mathf.Abs(x - 7.5f), Mathf.Abs(y - 7.5f));
        var c = d < 3f ? new Color(1f, 0.6f, 0.45f) : new Color(1f, Pick(r, 0.08f, 0.14f), 0.06f);
        c.a = 1f;
        return c;
    }
}
