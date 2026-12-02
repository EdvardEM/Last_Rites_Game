using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

/// <summary>
/// Menu Tools/Survivors/Build Imp. Puts the imported imp model (Prefabs/Enemies/Imp_model/imp.fbx) on Imp.prefab,
/// skinned + animated: Animator with a 1D blend tree Idle (model's Imp_Idle) to Crawl (made here) on "Speed",
/// cycle rate on "Rate" (EnemyLocomotionAnimator drives both from agent speed).
/// Crawl clip: per sample, paw targets follow a diagonal trot (stance slides back on the floor, swing lifts forward),
/// two-bone IK bends arms + legs to reach them, hips bob + roll, chest twists, head steadies, tail waves.
/// Cost (250 imps): importer Optimize Game Objects (no bone Transforms), Animator culls offscreen, GPU skinning.
/// Clip, controller and prefab are updated in place (never deleted). Material is made once, then left to hand tuning.
/// </summary>
public static class ImpModelGenerator
{
    private const string ModelPath = "Assets/_Project/Prefabs/Enemies/Imp_model/imp.fbx";
    private const string AlbedoPath = "Assets/_Project/Prefabs/Enemies/Imp_model/textures/imp_albedo.png";
    private const string EmissionPath = "Assets/_Project/Prefabs/Enemies/Imp_model/textures/imp_emission.png";
    private const string OutFolder = "Assets/_Project/Art/Characters/Imp";
    private const string MaterialPath = OutFolder + "/M_Imp.mat";
    private const string CrawlClipPath = OutFolder + "/Imp_Crawl.anim";
    private const string ControllerPath = OutFolder + "/Imp.controller";
    private const string PrefabPath = "Assets/_Project/Prefabs/Enemies/Imp.prefab";
    private const string IdleClipName = "Imp_Idle";
    private const string PoseClipName = "Imp_ReferencePose";
    private const string ModelChild = "Model";
    private const string LocomotionState = "Locomotion";
    private const float HitFlashBoost = 4f;

    /// <summary>Old looks removed from the prefab: primitive placeholder (Body, Eye).</summary>
    private static readonly string[] OldChildren = { "Body", "Eye" };

    // ---- Crawl tuning (model space: +Z forward, +X right, feet at y 0) ----
    private const float CycleTime = 0.4f;          // one full stride at Rate 1 (agent at full speed)
    private const int Samples = 24;                // keys per cycle
    private const float DutyFactor = 0.55f;        // part of the cycle a paw is on the floor
    private static readonly Vector3 HandNeutral = new(0.25f, 0.085f, 0.24f); // x mirrored per side
    private const float ArmStride = 0.26f;
    private const float ArmLift = 0.11f;
    private static readonly Vector3 FootNeutral = new(0.12f, 0.125f, -0.15f);
    private const float LegStride = 0.26f;
    private const float LegLift = 0.09f;
    // Diagonal trot: left hand with right foot, right hand with left foot (feet land a bit later).
    private const float PhaseHandL = 0f, PhaseFootR = 0.08f, PhaseHandR = 0.5f, PhaseFootL = 0.58f;
    private const float HipBob = 0.025f;           // m, twice per cycle
    private const float HipRoll = 4f;              // deg
    private const float ChestTwist = 7f;           // deg, shoulders follow the front paws
    private const float HeadSteady = 0.7f;         // part of the chest twist the head undoes
    private const float HeadNod = 3f;              // deg
    private const float JawOpen = 7f;              // deg, snaps open twice per cycle
    private const float TailSwing = 12f;           // deg per segment, travelling wave
    private const float TailLag = 0.12f;           // cycle lag per segment
    private const float EarFlop = 8f;              // deg

    [MenuItem("Tools/Survivors/Build Imp")]
    public static void Build()
    {
        if (!AssetDatabase.IsValidFolder(OutFolder))
            AssetDatabase.CreateFolder("Assets/_Project/Art/Characters", "Imp");

        SetupTexture(AlbedoPath);
        SetupTexture(EmissionPath);
        SetupModelImporter();
        Material material = GetOrCreateMaterial();
        AnimationClip crawl = BuildCrawlClip();
        AnimatorController controller = BuildController(crawl);
        UpdatePrefab(material, controller);
        AssetDatabase.SaveAssets();
        Debug.Log("Imp built: " + CrawlClipPath + ", " + ControllerPath + " on " + PrefabPath);
    }

    /// <summary>Point filter = same pixel look as the reaper's textures.</summary>
    private static void SetupTexture(string path)
    {
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        if (importer == null || importer.filterMode == FilterMode.Point)
            return;
        importer.filterMode = FilterMode.Point;
        importer.SaveAndReimport();
    }

    /// <summary>Generic rig with its own avatar, optimized hierarchy, Idle loops, clean clip names.</summary>
    private static void SetupModelImporter()
    {
        var importer = (ModelImporter)AssetImporter.GetAtPath(ModelPath);
        bool dirty = false;
        if (importer.animationType != ModelImporterAnimationType.Generic)
        {
            importer.animationType = ModelImporterAnimationType.Generic;
            dirty = true;
        }
        if (importer.avatarSetup != ModelImporterAvatarSetup.CreateFromThisModel)
        {
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            dirty = true;
        }
        if (!importer.optimizeGameObjects)
        {
            importer.optimizeGameObjects = true;
            dirty = true;
        }

        ModelImporterClipAnimation[] clips = importer.clipAnimations;
        if (clips == null || clips.Length == 0)
        {
            clips = importer.defaultClipAnimations;
            dirty = true;
        }
        foreach (ModelImporterClipAnimation clip in clips)
        {
            if (clip.name.EndsWith(IdleClipName) && (clip.name != IdleClipName || !clip.loopTime))
            {
                clip.name = IdleClipName;
                clip.loopTime = true;
                dirty = true;
            }
            else if (clip.name.EndsWith(PoseClipName) && (clip.name != PoseClipName || clip.lastFrame <= clip.firstFrame))
            {
                // One-frame pose: a 0-frame range makes the importer warn on every import.
                clip.name = PoseClipName;
                clip.lastFrame = clip.firstFrame + 1f;
                dirty = true;
            }
        }
        if (!dirty)
            return;
        importer.clipAnimations = clips;
        importer.SaveAndReimport();
    }

    /// <summary>Simple Lit like the reaper. Emission map = eyes + horn rims, HDR x3 for bloom (model README).</summary>
    private static Material GetOrCreateMaterial()
    {
        var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
        if (material != null)
            return material;

        material = new Material(Shader.Find("Universal Render Pipeline/Simple Lit")) { name = "M_Imp" };
        material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(AlbedoPath));
        material.SetColor("_BaseColor", Color.white);
        material.SetTexture("_EmissionMap", AssetDatabase.LoadAssetAtPath<Texture2D>(EmissionPath));
        material.SetColor("_EmissionColor", Color.white * 3f);
        material.EnableKeyword("_EMISSION");
        material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        material.SetFloat("_Smoothness", 0.15f);
        AssetDatabase.CreateAsset(material, MaterialPath);
        return material;
    }

    // ------------------------------------------------------------------ crawl clip

    private struct Limb
    {
        public Transform Upper, Lower, End, Tip;
        public float Side;          // -1 left, +1 right
        public float Phase;
        public bool IsArm;
    }

    private static AnimationClip BuildCrawlClip()
    {
        var source = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
        var instance = Object.Instantiate(source);
        try
        {
            var animator = instance.GetComponent<Animator>();
            if (animator != null && instance.GetComponentsInChildren<Transform>().All(t => t.name != "Hips"))
                AnimatorUtility.DeoptimizeTransformHierarchy(instance);
            instance.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);

            Transform[] all = instance.GetComponentsInChildren<Transform>();
            Transform Bone(string name) => all.First(t => t.name == name);
            Transform rootBone = Bone("Root");
            Transform[] bones = rootBone.GetComponentsInChildren<Transform>().Where(t => t != rootBone).ToArray();
            var baseRot = bones.ToDictionary(b => b, b => b.localRotation);
            var basePos = bones.ToDictionary(b => b, b => b.localPosition);

            Transform hips = Bone("Hips"), spine = Bone("Spine"), chest = Bone("Chest");
            Transform neck = Bone("Neck"), head = Bone("Head"), jaw = Bone("Jaw");
            Transform[] tail = Enumerable.Range(1, 5).Select(i => Bone("Tail" + i)).ToArray();
            Transform[] ears = { Bone("Ear_1.L"), Bone("Ear_1.R") };
            Limb[] limbs =
            {
                Arm("L", -1f, PhaseHandL), Arm("R", 1f, PhaseHandR),
                Leg("L", -1f, PhaseFootL), Leg("R", 1f, PhaseFootR),
            };

            Limb Arm(string s, float side, float phase) => new()
            {
                Upper = Bone("UpperArm." + s), Lower = Bone("LowerArm." + s), End = Bone("Hand." + s),
                Tip = Bone("Finger2_1." + s), Side = side, Phase = phase, IsArm = true,
            };
            Limb Leg(string s, float side, float phase) => new()
            {
                Upper = Bone("UpperLeg." + s), Lower = Bone("LowerLeg." + s), End = Bone("Foot." + s),
                Tip = Bone("Toes." + s), Side = side, Phase = phase, IsArm = false,
            };

            var rotKeys = bones.ToDictionary(b => b, _ => new List<Quaternion>());
            var hipPosKeys = new List<Vector3>();
            var times = new List<float>();

            for (int i = 0; i <= Samples; i++)
            {
                float phase = (float)i / Samples;
                foreach (Transform b in bones)
                {
                    b.localRotation = baseRot[b];
                    b.localPosition = basePos[b];
                }

                float twice = Mathf.Cos(phase * Mathf.PI * 4f);   // two footfalls per cycle
                float once = Mathf.Sin(phase * Mathf.PI * 2f);

                // Body: drops on each footfall, rolls + twists toward the leading front paw.
                hips.position += Vector3.up * (HipBob * twice);
                RotateWorld(hips, Vector3.forward, HipRoll * once);
                RotateWorld(spine, Vector3.up, -ChestTwist * 0.4f * once);
                RotateWorld(chest, Vector3.up, ChestTwist * once);
                RotateWorld(neck, Vector3.up, -ChestTwist * HeadSteady * once);
                RotateWorld(head, Vector3.right, HeadNod * twice);
                RotateWorld(jaw, Vector3.right, JawOpen * (0.5f + 0.5f * twice));
                for (int t = 0; t < tail.Length; t++)
                {
                    float wave = Mathf.Sin((phase - TailLag * (t + 1)) * Mathf.PI * 2f);
                    RotateWorld(tail[t], Vector3.up, TailSwing * wave);
                    RotateWorld(tail[t], Vector3.right, -3f * twice);
                }
                for (int e = 0; e < ears.Length; e++)
                    RotateWorld(ears[e], Vector3.forward, EarFlop * Mathf.Sin((phase * 2f + 0.15f) * Mathf.PI * 2f) * (e == 0 ? 1f : -1f));

                foreach (Limb limb in limbs)
                    PoseLimb(limb, phase);

                times.Add(phase * CycleTime);
                hipPosKeys.Add(hips.localPosition);
                foreach (Transform b in bones)
                    rotKeys[b].Add(b.localRotation);
            }

            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(CrawlClipPath);
            if (clip == null)
            {
                clip = new AnimationClip { name = "Imp_Crawl" };
                AssetDatabase.CreateAsset(clip, CrawlClipPath);
            }
            clip.ClearCurves();
            clip.frameRate = Samples / CycleTime;

            foreach (Transform b in bones)
            {
                string path = AnimationUtility.CalculateTransformPath(b, instance.transform);
                List<Quaternion> keys = rotKeys[b];
                for (int k = 1; k < keys.Count; k++)
                    if (Quaternion.Dot(keys[k - 1], keys[k]) < 0f)
                        keys[k] = new Quaternion(-keys[k].x, -keys[k].y, -keys[k].z, -keys[k].w);
                clip.SetCurve(path, typeof(Transform), "localRotation.x", Curve(times, keys.Select(q => q.x)));
                clip.SetCurve(path, typeof(Transform), "localRotation.y", Curve(times, keys.Select(q => q.y)));
                clip.SetCurve(path, typeof(Transform), "localRotation.z", Curve(times, keys.Select(q => q.z)));
                clip.SetCurve(path, typeof(Transform), "localRotation.w", Curve(times, keys.Select(q => q.w)));
            }
            string hipPath = AnimationUtility.CalculateTransformPath(hips, instance.transform);
            clip.SetCurve(hipPath, typeof(Transform), "localPosition.x", Curve(times, hipPosKeys.Select(p => p.x)));
            clip.SetCurve(hipPath, typeof(Transform), "localPosition.y", Curve(times, hipPosKeys.Select(p => p.y)));
            clip.SetCurve(hipPath, typeof(Transform), "localPosition.z", Curve(times, hipPosKeys.Select(p => p.z)));
            clip.EnsureQuaternionContinuity();

            AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = true;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            EditorUtility.SetDirty(clip);
            return clip;
        }
        finally
        {
            Object.DestroyImmediate(instance);
        }
    }

    /// <summary>Paw target on the trot cycle, then two-bone IK, then aim the paw (fingers / toes) at the floor.</summary>
    private static void PoseLimb(Limb limb, float cyclePhase)
    {
        Vector3 neutral = limb.IsArm ? HandNeutral : FootNeutral;
        float stride = limb.IsArm ? ArmStride : LegStride;
        float lift = limb.IsArm ? ArmLift : LegLift;
        float p = Mathf.Repeat(cyclePhase + limb.Phase, 1f);

        Vector3 target = new(neutral.x * limb.Side, neutral.y, neutral.z);
        float swing01;
        if (p < DutyFactor)
        {
            target.z += stride * (0.5f - p / DutyFactor);    // planted: slides back under the body
            swing01 = 0f;
        }
        else
        {
            float u = (p - DutyFactor) / (1f - DutyFactor);
            target.z += stride * (Mathf.SmoothStep(0f, 1f, u) - 0.5f);
            target.y += lift * Mathf.Sin(u * Mathf.PI);
            swing01 = Mathf.Sin(u * Mathf.PI);
        }

        // Elbows point back + out, knees forward + a little out.
        Vector3 pole = limb.IsArm ? new Vector3(limb.Side * 0.6f, 0f, -1f) : new Vector3(limb.Side * 0.3f, 0f, 1f);
        SolveTwoBone(limb.Upper, limb.Lower, limb.End, target, pole);

        // Planted paw points fingers / toes down at the floor; lifted paw curls back (arms) or trails (legs).
        Vector3 plantDir = limb.IsArm ? new Vector3(limb.Side * 0.3f, -0.85f, 0.45f) : new Vector3(limb.Side * 0.15f, -1f, 0.1f);
        Vector3 liftDir = limb.IsArm ? new Vector3(limb.Side * 0.2f, -0.9f, -0.35f) : new Vector3(limb.Side * 0.1f, -0.8f, -0.5f);
        Vector3 want = Vector3.Slerp(plantDir.normalized, liftDir.normalized, swing01);
        Vector3 have = limb.Tip.position - limb.End.position;
        limb.End.rotation = Quaternion.FromToRotation(have, want) * limb.End.rotation;
    }

    /// <summary>Analytic two-bone IK: upper + lower bone reach end to target, bend toward pole (world space).</summary>
    private static void SolveTwoBone(Transform upper, Transform lower, Transform end, Vector3 target, Vector3 pole)
    {
        Vector3 a = upper.position;
        float l1 = Vector3.Distance(a, lower.position);
        float l2 = Vector3.Distance(lower.position, end.position);
        Vector3 toTarget = target - a;
        float d = Mathf.Clamp(toTarget.magnitude, Mathf.Abs(l1 - l2) + 0.001f, l1 + l2 - 0.001f);
        Vector3 dir = toTarget.normalized;
        float cosA = Mathf.Clamp((l1 * l1 + d * d - l2 * l2) / (2f * l1 * d), -1f, 1f);
        float sinA = Mathf.Sqrt(1f - cosA * cosA);
        Vector3 bend = Vector3.ProjectOnPlane(pole, dir).normalized;
        Vector3 joint = a + dir * (l1 * cosA) + bend * (l1 * sinA);

        upper.rotation = Quaternion.FromToRotation(lower.position - a, joint - a) * upper.rotation;
        Vector3 reach = a + dir * d;
        lower.rotation = Quaternion.FromToRotation(end.position - lower.position, reach - lower.position) * lower.rotation;
    }

    private static void RotateWorld(Transform bone, Vector3 axis, float degrees)
    {
        bone.rotation = Quaternion.AngleAxis(degrees, axis) * bone.rotation;
    }

    private static AnimationCurve Curve(List<float> times, IEnumerable<float> values)
    {
        float[] v = values.ToArray();
        var curve = new AnimationCurve(times.Select((t, i) => new Keyframe(t, v[i])).ToArray());
        for (int i = 0; i < curve.length; i++)
            curve.SmoothTangents(i, 0f);
        return curve;
    }

    // ------------------------------------------------------------------ controller + prefab

    /// <summary>One state: 1D blend tree Idle (Speed 0) -> Crawl (Speed 1), state speed = "Rate".</summary>
    private static AnimatorController BuildController(AnimationClip crawl)
    {
        AnimationClip idle = AssetDatabase.LoadAllAssetsAtPath(ModelPath).OfType<AnimationClip>()
            .FirstOrDefault(c => c.name == IdleClipName);

        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        if (controller == null)
            controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
        if (controller.parameters.All(p => p.name != "Speed"))
            controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
        if (controller.parameters.All(p => p.name != "Rate"))
            controller.AddParameter("Rate", AnimatorControllerParameterType.Float);
        AnimatorControllerParameter[] parameters = controller.parameters;
        foreach (AnimatorControllerParameter p in parameters)
            if (p.name == "Rate")
                p.defaultFloat = 1f;
        controller.parameters = parameters;

        AnimatorStateMachine machine = controller.layers[0].stateMachine;
        AnimatorState state = machine.states.Select(s => s.state).FirstOrDefault(s => s.name == LocomotionState);
        BlendTree tree = state != null ? state.motion as BlendTree : null;
        if (tree == null)
            state = controller.CreateBlendTreeInController(LocomotionState, out tree, 0);

        tree.name = "Idle-Crawl";
        tree.blendType = BlendTreeType.Simple1D;
        tree.blendParameter = "Speed";
        tree.useAutomaticThresholds = false;
        tree.children = new[]
        {
            new ChildMotion { motion = idle, threshold = 0f, timeScale = 1f },
            new ChildMotion { motion = crawl, threshold = 1f, timeScale = 1f },
        };
        state.speedParameter = "Rate";
        state.speedParameterActive = true;
        machine.defaultState = state;

        EditorUtility.SetDirty(tree);
        EditorUtility.SetDirty(controller);
        return controller;
    }

    private static void UpdatePrefab(Material material, AnimatorController controller)
    {
        var modelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
        GameObject root = PrefabUtility.LoadPrefabContents(PrefabPath);
        try
        {
            for (int i = root.transform.childCount - 1; i >= 0; i--)
            {
                Transform child = root.transform.GetChild(i);
                bool isModelInstance = child.name == ModelChild
                    && PrefabUtility.GetCorrespondingObjectFromSource(child.gameObject) == modelAsset;
                if (OldChildren.Contains(child.name) || (child.name == ModelChild && !isModelInstance))
                    Object.DestroyImmediate(child.gameObject);
            }

            Transform model = root.transform.Find(ModelChild);
            if (model == null)
            {
                model = ((GameObject)PrefabUtility.InstantiatePrefab(modelAsset, root.transform)).transform;
                model.name = ModelChild;
            }
            model.localPosition = Vector3.zero;
            model.localRotation = Quaternion.identity;
            model.localScale = Vector3.one;
            foreach (Transform t in model.GetComponentsInChildren<Transform>(true))
                t.gameObject.layer = root.layer;

            foreach (SkinnedMeshRenderer skin in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                skin.sharedMaterial = material;
                skin.updateWhenOffscreen = false;
            }

            var animator = model.GetComponent<Animator>();
            if (animator == null)
                animator = model.gameObject.AddComponent<Animator>();
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.CullCompletely;
            if (model.GetComponent<EnemyLocomotionAnimator>() == null)
                model.gameObject.AddComponent<EnemyLocomotionAnimator>();

            // A white _BaseColor tint leaves a textured model unchanged: flash brighter than white instead.
            // Only replaces the untouched default, never a hand-tuned colour.
            var enemy = root.GetComponent<Enemy>();
            if (enemy != null)
            {
                var so = new SerializedObject(enemy);
                SerializedProperty flash = so.FindProperty("hitFlashColor");
                if (flash != null && flash.colorValue == Color.white)
                {
                    flash.colorValue = new Color(HitFlashBoost, HitFlashBoost, HitFlashBoost, 1f);
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
            }

            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }
}
