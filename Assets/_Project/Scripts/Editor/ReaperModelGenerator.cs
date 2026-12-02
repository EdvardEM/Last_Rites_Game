using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

/// <summary>
/// Builds the player reaper: a floating, legless wraith in a chunky low-poly style (Megabonk-like,
/// inspired by a low-poly wizard reference): faceted shapes, tiny point-filtered pixel textures,
/// plain lit materials (URP Simple Lit, no toon / outline). Near-black robe that ends in ragged
/// points in the air (no legs, no feet), crimson inner layer + belt with gold buckle, tattered cape
/// with crimson lining, drooping hood with a pitch-black face and glowing ember eyes, wide sleeves,
/// dark clawed hands with glowing claw tips (HDR + pixel spark particles) holding an oversized
/// scythe with both hands, diagonal across the front, blade out to the right (face stays clear).
/// The left hand follows the shaft at runtime (ReaperOffHandGrip, one-bone aim IK).
/// The whole body hovers <see cref="Hover"/> m above the ground and bobs (Idle / Move clips).
/// Output in Assets/_Project/Art/Characters/Reaper: part meshes, textures, materials, Idle + Walk
/// + Swing clips, an Animator Controller (1D blend on "Speed" + additive "Attack" layer with the
/// swing) and ReaperModel.prefab (updated in place on rebuild).
/// Rig (paths used by the clips): Hips, Hips/Head, Hips/Cape, Hips/ArmR, Hips/ArmR/Scythe
/// (Hips/ArmL is driven by ReaperOffHandGrip, not by clips).
/// Old toon look with feet: Art/Characters/Reaper_ToonBackup + git tag reaper-toon-backup.
/// Menu: Tools/Survivors/Build Reaper (all), Build Reaper Look (materials + meshes only).
/// </summary>
public static class ReaperModelGenerator
{
    public const string Folder = "Assets/_Project/Art/Characters/Reaper";
    public const string PrefabPath = Folder + "/ReaperModel.prefab";
    public const string ControllerPath = Folder + "/Reaper.controller";

    /// <summary>Gap under the lowest robe point at rest (m).</summary>
    public const float Hover = 0.12f;

    // Rest pose (model space, origin on the ground, +z forward).
    private static readonly Vector3 HipsPos = new(0f, 0.95f, 0f);
    private static readonly Vector3 HipsRot = new(6f, 0f, 0f);
    private static readonly Vector3 HeadPos = new(0f, 0.45f, 0f);        // local to Hips (world y 1.4)
    private static readonly Vector3 CapePos = new(0f, 0.43f, -0.05f);    // local to Hips (upper back)
    private static readonly Vector3 CapeRot = new(4f, 0f, 0f);
    private static readonly Vector3 ArmLPos = new(-0.36f, 0.3f, 0.02f);
    private static readonly Vector3 ArmRPos = new(0.36f, 0.3f, 0.02f);
    private static readonly Vector3 PalmPos = new(0f, -0.67f, 0.02f);     // arm space
    private static readonly Vector3 GripInArm = new(0f, -0.73f, 0.06f);   // arm space: inside the curled fist

    // Two-handed grip (hips space). Arms are straight, so each fist sits at arm reach. Left (lower)
    // fist at the belly front; the shaft leans up and out to the right from there, and the right
    // (upper) fist sits where its reach meets the shaft. The shaft passes well right of the face and
    // the blade points out to the right and a bit back, so the face stays clear from the front and
    // from the iso camera.
    private static readonly Vector3 GripLWish = new(-0.15f, -0.4f, 0.45f);
    private static readonly Vector3 ShaftDir = new Vector3(0.55f, 0.8f, 0.2f).normalized;
    private static readonly Vector3 BladeOut = new(1f, 0.45f, -0.4f);
    private static readonly Vector3 HandAxisL = Vector3.right;
    private static readonly Vector3 HandAxisR = Vector3.left;
    private static readonly Vector3 GripL = Reach(ArmLPos, GripLWish);
    private static readonly float GripSpacing = AlongShaftAtReach(GripL, ArmRPos);
    private static readonly Vector3 GripR = GripL + ShaftDir * GripSpacing;
    private static readonly Quaternion ArmLQ = ReaperOffHandGrip.AimArm(GripInArm, HandAxisL, GripL - ArmLPos, ShaftDir);
    private static readonly Quaternion ArmRQ = ReaperOffHandGrip.AimArm(GripInArm, HandAxisR, GripR - ArmRPos, ShaftDir);
    private static readonly Vector3 ArmLRot = ArmLQ.eulerAngles;
    private static readonly Vector3 ArmRRot = ArmRQ.eulerAngles;
    // Scythe pivots in the right fist (mesh origin = upper grip); mesh -x = blade direction.
    private static readonly Vector3 ScythePos = GripInArm;
    private static readonly Vector3 ScytheRot = (Quaternion.Inverse(ArmRQ) * ScytheFrame()).eulerAngles;

    private static Vector3 Reach(Vector3 shoulder, Vector3 wish) => shoulder + (wish - shoulder).normalized * GripInArm.magnitude;

    /// <summary>Distance up the shaft from <paramref name="from"/> to the first point at arm reach from <paramref name="shoulder"/>.</summary>
    private static float AlongShaftAtReach(Vector3 from, Vector3 shoulder)
    {
        Vector3 w = from - shoulder;
        float b = Vector3.Dot(ShaftDir, w);
        float disc = b * b - (w.sqrMagnitude - GripInArm.sqrMagnitude);
        float s = disc >= 0f ? -b - Mathf.Sqrt(disc) : -b;
        if (s < 0.2f && disc >= 0f)
            s = -b + Mathf.Sqrt(disc); // keep the fists apart
        return Mathf.Max(s, 0.2f);
    }

    private static Quaternion ScytheFrame()
    {
        Vector3 blade = Vector3.ProjectOnPlane(BladeOut, ShaftDir).normalized;
        return Quaternion.LookRotation(Vector3.Cross(-blade, ShaftDir), ShaftDir);
    }

    private const float HoodFaceCos = 0.9397f; // cos(20 deg): 9-sided hood, a flat face looks forward
    private const float HemY = 0.5f;           // robe hem height (model space); points hang below

    private const string LitShaderName = "Universal Render Pipeline/Simple Lit";

    private sealed class Look
    {
        public Material Cloth, Trim, Gold, Skin, Wood, Metal, Void, Eyes, Glow, Spark;
        public Mesh Robe, Hood, Cape, ArmL, ArmR, Scythe;
    }

    [MenuItem("Tools/Survivors/Build Reaper")]
    public static void Build()
    {
        EnsureFolder();
        var look = BuildLook();

        var idle = SaveClip("Reaper_Idle", 2.4f, IdlePose);
        var walk = SaveClip("Reaper_Walk", 0.9f, WalkPose);
        var swing = SaveSwingClip();
        var controller = BuildController(idle, walk, swing);

        // Prefab: update in place when it exists, so objects keep their file IDs and the
        // references from Player.prefab (animator, hit-flash renderers) stay valid.
        bool exists = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) != null;
        var root = exists ? PrefabUtility.LoadPrefabContents(PrefabPath) : new GameObject("ReaperModel");
        try
        {
            var animator = root.GetComponent<Animator>();
            if (animator == null)
                animator = root.AddComponent<Animator>();
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

            // No legs: the old feet go.
            foreach (string foot in new[] { "FootL", "FootR" })
            {
                var f = root.transform.Find(foot);
                if (f != null)
                    Object.DestroyImmediate(f.gameObject);
            }

            var hips = Part("Hips", root.transform, HipsPos, HipsRot, look.Robe, look.Cloth, look.Trim, look.Gold);
            Part("Head", hips, HeadPos, Vector3.zero, look.Hood, look.Cloth, look.Void, look.Eyes);
            Part("Cape", hips, CapePos, CapeRot, look.Cape, look.Cloth, look.Trim);
            var armL = Part("ArmL", hips, ArmLPos, ArmLRot, look.ArmL, look.Cloth, look.Skin, look.Trim, look.Void, look.Glow);
            var armR = Part("ArmR", hips, ArmRPos, ArmRRot, look.ArmR, look.Cloth, look.Skin, look.Trim, look.Void, look.Glow);
            var scythe = Part("Scythe", armR, ScythePos, ScytheRot, look.Scythe, look.Wood, look.Metal, look.Trim);
            Sparks(armL, look.Spark);
            Sparks(armR, look.Spark);

            // Off hand stays on the shaft through idle, glide and swing (runtime aim IK).
            var grip = root.GetComponent<ReaperOffHandGrip>();
            if (grip == null)
                grip = root.AddComponent<ReaperOffHandGrip>();
            grip.Setup(armL, scythe, GripInArm, HandAxisL, -GripSpacing, -GripSpacing - 0.35f, -0.15f);

            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        }
        finally
        {
            if (exists)
                PrefabUtility.UnloadPrefabContents(root);
            else
                Object.DestroyImmediate(root);
        }
        AssetDatabase.SaveAssets();
        Debug.Log("Reaper built: " + PrefabPath);
    }

    /// <summary>Textures, materials and meshes only: no clip, controller or prefab rebuild.</summary>
    [MenuItem("Tools/Survivors/Build Reaper Look")]
    public static void BuildLookOnly()
    {
        EnsureFolder();
        BuildLook();
        AssetDatabase.SaveAssets();
        Debug.Log("Reaper look built (materials + meshes)");
    }

    private static Look BuildLook()
    {
        return new Look
        {
            Cloth = LitMat("M_Reaper_Cloth", Tex("T_Reaper_Cloth", ClothPixel)),
            Trim = LitMat("M_Reaper_Trim", Tex("T_Reaper_Trim", TrimPixel)),
            Gold = LitMat("M_Reaper_Gold", Tex("T_Reaper_Gold", GoldPixel)),
            Skin = LitMat("M_Reaper_Skin", Tex("T_Reaper_Skin", SkinPixel)),
            Wood = LitMat("M_Reaper_Wood", Tex("T_Reaper_Wood", WoodPixel)),
            Metal = LitMat("M_Reaper_Metal", Tex("T_Reaper_Metal", MetalPixel)),
            Void = UnlitMat("M_Reaper_Void", Color.black),
            Eyes = UnlitMat("M_Reaper_Eyes", EyeGlow),
            Glow = UnlitMat("M_Reaper_Glow", HandGlow),
            Spark = SparkMat("M_Reaper_Spark", SparkGlow),
            Robe = SaveMesh("Reaper_Robe", BuildRobe()),
            Hood = SaveMesh("Reaper_Hood", BuildHood()),
            Cape = SaveMesh("Reaper_Cape", BuildCape()),
            ArmL = SaveMesh("Reaper_ArmL", BuildArm(false)),
            ArmR = SaveMesh("Reaper_ArmR", BuildArm(true)),
            Scythe = SaveMesh("Reaper_Scythe", BuildScythe(GripSpacing)),
        };
    }

    // ---------- Meshes (built in model space, then moved to the part pivot) ----------

    private static Mesh BuildRobe()
    {
        var m = new LowPolyMesh(3); // 0 cloth, 1 crimson trim, 2 gold
        var hips = Matrix4x4.Translate(-HipsPos);
        // Robe body: hem in the air, narrow waist, chest, shoulders. 8 sides = chunky.
        m.Lathe(0, new[] { V(0.44f, HemY), V(0.4f, 0.72f), V(0.33f, 0.92f), V(0.36f, 1.05f), V(0.41f, 1.2f),
                           V(0.27f, 1.36f), V(0.1f, 1.42f) }, 8, hips, 0f);
        // Closed underside (dark crimson): nothing to see between the points, no legs.
        m.Lathe(1, new[] { V(0f, HemY + 0.16f), V(0.44f, HemY) }, 8, hips, 0f);
        // Outer ragged points (black) + a longer crimson inner layer between them.
        Teeth(m, 0, hips, 0.44f, HemY, 8, 0f, 0.16f, 0.3f, 11);
        Teeth(m, 1, hips, 0.4f, HemY + 0.04f, 8, 22.5f, 0.26f, 0.38f, 29);
        // Mantle over the shoulders, ragged edge.
        m.Lathe(0, new[] { V(0.5f, 1.12f), V(0.45f, 1.28f), V(0.3f, 1.42f), V(0.12f, 1.47f) }, 8, hips, 22.5f);
        Teeth(m, 0, hips, 0.5f, 1.12f, 8, 22.5f, 0.06f, 0.14f, 23);
        // Crimson belt + gold buckle.
        m.Lathe(1, new[] { V(0.335f, 0.88f), V(0.36f, 0.9f), V(0.36f, 0.97f), V(0.34f, 0.99f) }, 8, hips, 0f);
        m.Box(2, hips.MultiplyPoint3x4(new Vector3(0f, 0.935f, 0.355f)), new Vector3(0.12f, 0.1f, 0.04f), Quaternion.identity);
        m.Box(1, hips.MultiplyPoint3x4(new Vector3(0f, 0.935f, 0.375f)), new Vector3(0.05f, 0.045f, 0.02f), Quaternion.identity);
        return ToMesh(m);
    }

    /// <summary>Ragged hem: a downward triangle under every side of a lathe ring.</summary>
    private static void Teeth(LowPolyMesh m, int sub, Matrix4x4 frame, float r, float y, int sides, float offDeg,
                              float minLen, float maxLen, int seed)
    {
        var rng = new System.Random(seed);
        float off = offDeg * Mathf.Deg2Rad;
        for (int j = 0; j < sides; j++)
        {
            float a0 = off + j * Mathf.PI * 2f / sides, a1 = off + (j + 1) * Mathf.PI * 2f / sides;
            var d0 = new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0));
            var d1 = new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1));
            var dm = (d0 + d1).normalized;
            float len = minLen + (float)rng.NextDouble() * (maxLen - minLen);
            float tipShift = ((float)rng.NextDouble() - 0.5f) * 0.6f;
            Vector3 a = d0 * r + Vector3.up * y;
            Vector3 b = d1 * r + Vector3.up * y;
            Vector3 tip = Vector3.Lerp(d0, d1, 0.5f + tipShift) * (r * 0.92f) + Vector3.up * (y - len);
            m.Triangle(sub, frame.MultiplyPoint3x4(a), frame.MultiplyPoint3x4(b), frame.MultiplyPoint3x4(tip), frame.MultiplyVector(dm));
        }
    }

    /// <summary>
    /// Tattered cape hanging from the upper back: a curved sheet around the back half, black outside,
    /// crimson lining inside, ragged points at the bottom. Pivot at the shoulders (Hips/Cape) so the
    /// clips can swing it back while moving.
    /// </summary>
    private static Mesh BuildCape()
    {
        var m = new LowPolyMesh(2); // 0 cloth (outside), 1 crimson lining (inside)
        var frame = Matrix4x4.Translate(-(HipsPos + CapePos));
        float[] ys = { 1.38f, 0.98f, 0.52f };
        float[] rs = { 0.3f, 0.45f, 0.55f };
        const int cols = 7;
        const float span = 110f * Mathf.Deg2Rad;
        Vector3 Dir(float a) => new(Mathf.Sin(a), 0f, -Mathf.Cos(a)); // a = 0 -> straight back
        Vector3 P(int row, int col, float scale) =>
            Dir(-span + 2f * span * col / cols) * (rs[row] * scale) + Vector3.up * ys[row];

        for (int row = 0; row < ys.Length - 1; row++)
        for (int col = 0; col < cols; col++)
        {
            Vector3 outward = Dir(-span + 2f * span * (col + 0.5f) / cols);
            m.Quad(0, frame.MultiplyPoint3x4(P(row + 1, col, 1f)), frame.MultiplyPoint3x4(P(row + 1, col + 1, 1f)),
                   frame.MultiplyPoint3x4(P(row, col + 1, 1f)), frame.MultiplyPoint3x4(P(row, col, 1f)), outward);
            m.Quad(1, frame.MultiplyPoint3x4(P(row + 1, col + 1, 0.97f)), frame.MultiplyPoint3x4(P(row + 1, col, 0.97f)),
                   frame.MultiplyPoint3x4(P(row, col, 0.97f)), frame.MultiplyPoint3x4(P(row, col + 1, 0.97f)), -outward);
        }

        // Ragged bottom: one point per column, both sides.
        var rng = new System.Random(41);
        int last = ys.Length - 1;
        for (int col = 0; col < cols; col++)
        {
            float len = 0.14f + (float)rng.NextDouble() * 0.22f;
            float am = -span + 2f * span * (col + 0.5f + ((float)rng.NextDouble() - 0.5f) * 0.5f) / cols;
            Vector3 outward = Dir(-span + 2f * span * (col + 0.5f) / cols);
            Vector3 a = P(last, col, 1f), b = P(last, col + 1, 1f);
            Vector3 tip = Dir(am) * (rs[last] * 1.04f) + Vector3.up * (ys[last] - len);
            m.Triangle(0, frame.MultiplyPoint3x4(a), frame.MultiplyPoint3x4(b), frame.MultiplyPoint3x4(tip), outward);
            m.Triangle(1, frame.MultiplyPoint3x4(b * 0.97f + Vector3.up * ys[last] * 0.03f),
                       frame.MultiplyPoint3x4(a * 0.97f + Vector3.up * ys[last] * 0.03f),
                       frame.MultiplyPoint3x4(tip - outward * 0.015f), -outward);
        }
        return ToMesh(m);
    }

    private static Mesh BuildHood()
    {
        var m = new LowPolyMesh(3); // 0 cloth, 1 void face, 2 eyes
        var head = Matrix4x4.Translate(-(HipsPos + HeadPos));
        Vector2[] prof = { V(0.17f, 1.36f), V(0.36f, 1.47f), V(0.42f, 1.63f), V(0.39f, 1.8f), V(0.28f, 1.95f),
                           V(0.12f, 2.05f), V(0f, 2.1f) };
        int start = m.VertexCount;
        m.Lathe(0, prof, 9, head, 70f); // one flat face points straight forward

        // Rim around the face opening, following the hood surface.
        const int seg = 10;
        const float cy = 1.64f, rx = 0.2f, ry = 0.17f, outer = 1.3f;
        for (int i = 0; i < seg; i++)
        {
            float a0 = i * Mathf.PI * 2f / seg, a1 = (i + 1) * Mathf.PI * 2f / seg;
            Vector3 In(float a) { float y = cy + Mathf.Sin(a) * ry; return new Vector3(Mathf.Cos(a) * rx, y, HoodFrontZ(prof, y) + 0.05f); }
            Vector3 Out(float a) { float y = cy + Mathf.Sin(a) * ry * outer; return new Vector3(Mathf.Cos(a) * rx * outer, y, HoodFrontZ(prof, y) + 0.005f); }
            Vector3 i0 = In(a0), i1 = In(a1), o0 = Out(a0), o1 = Out(a1);
            m.Quad(0, head.MultiplyPoint3x4(o0), head.MultiplyPoint3x4(o1), head.MultiplyPoint3x4(i1), head.MultiplyPoint3x4(i0), Vector3.forward);
            Vector3 b0 = new(i0.x * 0.95f, cy + (i0.y - cy) * 0.95f, i0.z - 0.06f);
            Vector3 b1 = new(i1.x * 0.95f, cy + (i1.y - cy) * 0.95f, i1.z - 0.06f);
            Vector3 toCenter = new Vector3(0f, cy, i0.z) - (i0 + i1) * 0.5f;
            m.Quad(0, head.MultiplyPoint3x4(i0), head.MultiplyPoint3x4(i1), head.MultiplyPoint3x4(b1), head.MultiplyPoint3x4(b0), toCenter + Vector3.forward * 0.2f);
        }

        // Droop the hood peak backwards (rim stays below the droop line).
        float headY = HipsPos.y + HeadPos.y;
        m.Deform(start, p =>
        {
            float y = p.y + headY;
            if (y <= 1.78f)
                return p;
            float k = y - 1.78f;
            return new Vector3(p.x * (1f - k * 0.4f), p.y - k * k * 0.6f, p.z - k * 1.1f);
        });

        // Face void: pitch-black disc recessed behind the rim lip.
        var ring = new Vector3[seg];
        float zVoid = HoodFrontZ(prof, cy) - 0.005f;
        for (int i = 0; i < seg; i++)
        {
            float a = i * Mathf.PI * 2f / seg;
            ring[i] = head.MultiplyPoint3x4(new Vector3(Mathf.Cos(a) * rx * 1.02f, cy + Mathf.Sin(a) * ry * 1.02f, zVoid));
        }
        m.Fan(1, head.MultiplyPoint3x4(new Vector3(0f, cy, zVoid)), ring, Vector3.forward);

        // Glowing slanted eyes (bigger than before: they are the face).
        foreach (float ex in new[] { -0.075f, 0.075f })
        {
            Vector3 c = new(ex, cy + 0.01f, zVoid + 0.004f);
            float slant = ex < 0f ? 0.012f : -0.012f; // inner corners lower: angry look
            var d = new[]
            {
                c + new Vector3(0f, 0.022f, 0f), c + new Vector3(0.036f, -slant, 0f),
                c + new Vector3(0f, -0.016f, 0f), c + new Vector3(-0.036f, slant, 0f),
            };
            for (int i = 0; i < 4; i++)
                d[i] = head.MultiplyPoint3x4(d[i]);
            m.Fan(2, head.MultiplyPoint3x4(c), d, Vector3.forward);
        }
        return ToMesh(m);
    }

    /// <summary>Distance from the hood axis to its forward flat face at height y.</summary>
    private static float HoodFrontZ(Vector2[] prof, float y)
    {
        for (int i = 0; i < prof.Length - 1; i++)
            if (y >= prof[i].y && y <= prof[i + 1].y)
                return Mathf.Lerp(prof[i].x, prof[i + 1].x, Mathf.InverseLerp(prof[i].y, prof[i + 1].y, y)) * HoodFaceCos;
        return prof[0].x * HoodFaceCos;
    }

    private static Mesh BuildArm(bool right)
    {
        var m = new LowPolyMesh(5); // 0 cloth, 1 skin, 2 trim, 3 void, 4 glow
        // Arm space: shoulder at origin, arm hangs along -y. Wide wizard sleeve.
        m.Lathe(0, new[] { V(0.22f, -0.58f), V(0.17f, -0.48f), V(0.12f, -0.15f), V(0.115f, 0.06f), V(0f, 0.1f) }, 6, Matrix4x4.identity, 0f);
        // Crimson cuff + dark inside of the sleeve.
        m.Lathe(2, new[] { V(0.205f, -0.62f), V(0.235f, -0.6f), V(0.225f, -0.53f), V(0.2f, -0.52f) }, 6, Matrix4x4.identity, 0f);
        m.Lathe(3, new[] { V(0f, -0.54f), V(0.21f, -0.61f) }, 6, Matrix4x4.identity, 0f);

        // Dark clawed fist, curled round the scythe shaft (shaft runs along arm-space x through GripInArm).
        m.Box(1, PalmPos, new Vector3(0.11f, 0.11f, 0.07f), Quaternion.identity);
        const float curl = 80f;
        for (int f = 0; f < 3; f++)
        {
            float fx = (f - 1) * 0.036f;
            Vector3 knuckle = PalmPos + new Vector3(fx, -0.06f, 0.01f);
            Quaternion q = Quaternion.Euler(-curl, 0f, 0f);
            Quaternion q2 = Quaternion.Euler(-curl * 1.9f, 0f, 0f);
            m.Box(1, knuckle + q * new Vector3(0f, -0.045f, 0f), new Vector3(0.028f, 0.09f, 0.028f), q);
            // Claw tips glow (HDR, blooms): the glowing hands of the reference.
            m.Box(4, knuckle + q * new Vector3(0f, -0.09f, 0f) + q2 * new Vector3(0f, -0.035f, 0f),
                  new Vector3(0.024f, 0.07f, 0.024f), q2);
        }
        m.Box(1, PalmPos + new Vector3(right ? -0.065f : 0.065f, -0.03f, 0.035f), new Vector3(0.028f, 0.075f, 0.028f),
              Quaternion.Euler(-30f, 0f, right ? 35f : -35f));
        // Glowing rune knot on the back of the hand.
        m.Box(4, PalmPos + new Vector3(0f, 0.01f, -0.022f), new Vector3(0.05f, 0.05f, 0.02f), Quaternion.Euler(0f, 0f, 45f));
        return ToMesh(m);
    }

    /// <summary>Scythe with the upper (right-hand) grip at the origin and the lower grip <paramref name="spacing"/> below.</summary>
    private static Mesh BuildScythe(float spacing)
    {
        var m = new LowPolyMesh(3) { UvTile = 0.32f };
        const float top = 1.2f;          // pole top above the upper grip
        float butt = -spacing - 0.5f;    // pole end below the lower grip
        // Pole (wood) along +y.
        m.Lathe(0, new[] { V(0.036f, butt), V(0.036f, top), V(0f, top + 0.02f) }, 6, Matrix4x4.identity, 0f);
        // Leather grip wraps (crimson trim) under both fists.
        m.Lathe(2, new[] { V(0f, -0.09f), V(0.047f, -0.08f), V(0.047f, 0.1f), V(0f, 0.11f) }, 6, Matrix4x4.identity, 0f);
        m.Lathe(2, new[] { V(0f, -spacing - 0.1f), V(0.047f, -spacing - 0.09f), V(0.047f, -spacing + 0.09f), V(0f, -spacing + 0.1f) },
                6, Matrix4x4.identity, 0f);
        // Iron spike at the butt.
        m.Lathe(1, new[] { V(0f, butt - 0.2f), V(0.045f, butt - 0.04f), V(0.042f, butt + 0.02f), V(0f, butt + 0.03f) },
                6, Matrix4x4.identity, 0f);
        // Bracket.
        m.Box(1, new Vector3(0f, top - 0.02f, 0f), new Vector3(0.11f, 0.13f, 0.1f), Quaternion.identity);

        // Blade: crescent in the x-y plane, wedge cross-section (thick spine, sharp edge). 8 segments = chunky.
        const int n = 8;
        const float len = 1.4f, half = 0.02f;
        var spine = new Vector3[n + 1];
        var edge = new Vector3[n + 1];
        for (int i = 0; i <= n; i++)
        {
            float s = i / (float)n;
            float sx = -len * s;
            float sy = top + 0.03f + 0.26f * Mathf.Sin(Mathf.PI * 0.85f * s) - 0.46f * s * s;
            float w = 0.3f * Mathf.Pow(1f - s, 0.85f) + 0.012f;
            spine[i] = new Vector3(sx, sy, 0f);
            edge[i] = new Vector3(sx + 0.03f * s, sy - w, 0f);
        }
        for (int i = 0; i < n; i++)
        {
            float u0 = i / (float)n, u1 = (i + 1) / (float)n;
            foreach (float side in new[] { 1f, -1f })
            {
                Vector3 sp0 = spine[i] + Vector3.forward * half * side, sp1 = spine[i + 1] + Vector3.forward * half * side;
                m.QuadUv(1, edge[i], edge[i + 1], sp1, sp0,
                         new Vector2(u0, 0.97f), new Vector2(u1, 0.97f), new Vector2(u1, 0.15f), new Vector2(u0, 0.15f),
                         Vector3.forward * side);
            }
            Vector3 up = Vector3.Cross(spine[i + 1] - spine[i], Vector3.forward);
            if (up.y < 0f) up = -up;
            m.QuadUv(1, spine[i] - Vector3.forward * half, spine[i + 1] - Vector3.forward * half,
                     spine[i + 1] + Vector3.forward * half, spine[i] + Vector3.forward * half,
                     new Vector2(u0, 0.1f), new Vector2(u1, 0.1f), new Vector2(u1, 0.1f), new Vector2(u0, 0.1f), up);
        }
        return ToMesh(m);
    }

    // ---------- Hand sparks ----------

    /// <summary>Pixel sparks rising off the ember in each hand (square particles, HDR, world space).</summary>
    private static void Sparks(Transform arm, Material mat)
    {
        var t = arm.Find("Sparks");
        var go = t != null ? t.gameObject : new GameObject("Sparks");
        go.transform.SetParent(arm, false);
        go.transform.localPosition = GripInArm + new Vector3(0f, -0.02f, 0.03f); // claw tips
        go.transform.localRotation = Quaternion.identity;
        var ps = go.GetComponent<ParticleSystem>();
        if (ps == null)
            ps = go.AddComponent<ParticleSystem>();

        var main = ps.main;
        main.duration = 1f;
        main.loop = true;
        main.playOnAwake = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.9f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.1f, 0.35f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.09f);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.35f, 0.4f), new Color(1f, 0.7f, 0.7f));
        main.gravityModifier = -0.12f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.scalingMode = ParticleSystemScalingMode.Hierarchy;
        main.maxParticles = 16;

        var emission = ps.emission;
        emission.rateOverTime = 9f;

        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.06f;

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
        public Vector3 HipsPos = ReaperModelGenerator.HipsPos, HipsRot = ReaperModelGenerator.HipsRot;
        public Vector3 HeadRot, CapeRot = ReaperModelGenerator.CapeRot;
        public Vector3 ArmRRot = ReaperModelGenerator.ArmRRot; // ArmL follows the shaft (ReaperOffHandGrip)
        public Vector3 ScytheRot = ReaperModelGenerator.ScytheRot;
    }

    /// <summary>Slow hover: rise and sink, robe sways, cape breathes, the scythe drifts.</summary>
    private static void IdlePose(float ph, Pose p)
    {
        float s = Mathf.Sin(ph), s2 = Mathf.Sin(2f * ph);
        p.HipsPos += Vector3.up * (0.05f * s);
        p.HipsRot += new Vector3(2f * Mathf.Sin(ph + 0.8f), 3f * Mathf.Sin(ph * 1f + 2f), 1.5f * s2);
        p.HeadRot = new Vector3(3f * Mathf.Sin(ph + 1.4f), 4f * Mathf.Sin(ph), 1.5f * s2);
        p.CapeRot += new Vector3(4f * Mathf.Sin(ph + 1.8f), 0f, 2f * Mathf.Sin(ph + 0.5f));
        p.ArmRRot += new Vector3(2.5f * Mathf.Sin(ph + 1f), 0f, 0f);
        p.ScytheRot += new Vector3(2f * Mathf.Sin(ph + 1.5f), 0f, 1f * s);
    }

    /// <summary>Glide: lean into the move, small fast bob, cape streams back and flutters, scythe sways.</summary>
    private static void WalkPose(float ph, Pose p)
    {
        float s = Mathf.Sin(ph), s2 = Mathf.Sin(2f * ph);
        p.HipsPos += Vector3.up * (0.03f * s2 - 0.02f);
        p.HipsRot = new Vector3(17f + 1.5f * s2, 4f * s, 3f * s);
        p.HeadRot = new Vector3(-8f + 2f * s2, -3f * s, -2f * s);
        p.CapeRot = new Vector3(32f + 7f * Mathf.Sin(2f * ph + 0.9f), 3f * s, 4f * Mathf.Sin(ph + 1.2f));
        p.ArmRRot += new Vector3(8f + 3f * s, 0f, 2f * s2);
        p.ScytheRot += new Vector3(4f * s, 0f, 3f * s);
    }

    /// <summary>
    /// Scythe swing, 0.4 s: wind-up (twist right, blade back), sweep across the front, recover.
    /// Keys are absolute; first and last key = rest pose, so the additive delta starts and ends at 0.
    /// </summary>
    private static AnimationClip SaveSwingClip()
    {
        const string name = "Reaper_Swing";
        string path = $"{Folder}/{name}.anim";
        var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        if (clip == null)
        {
            clip = new AnimationClip { name = name };
            AssetDatabase.CreateAsset(clip, path);
        }
        clip.ClearCurves();
        clip.frameRate = 30f;

        float[] t = { 0f, 0.09f, 0.19f, 0.26f, 0.4f };
        void Rot(string bindingPath, params Vector3[] v)
        {
            for (int axis = 0; axis < 3; axis++)
            {
                var keys = new Keyframe[t.Length];
                for (int i = 0; i < t.Length; i++)
                    keys[i] = new Keyframe(t[i], v[i][axis]);
                var curve = new AnimationCurve(keys);
                for (int i = 0; i < curve.length; i++)
                {
                    AnimationUtility.SetKeyLeftTangentMode(curve, i, AnimationUtility.TangentMode.ClampedAuto);
                    AnimationUtility.SetKeyRightTangentMode(curve, i, AnimationUtility.TangentMode.ClampedAuto);
                }
                string prop = "localEulerAnglesRaw." + "xyz"[axis];
                AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(bindingPath, typeof(Transform), prop), curve);
            }
        }
        Vector3 hr = HipsRot, ar = ArmRRot, sc = ScytheRot, cr = CapeRot;
        Rot("Hips", hr, hr + new Vector3(0f, 28f, 0f), hr + new Vector3(4f, -38f, 0f), hr + new Vector3(3f, -32f, 0f), hr);
        Rot("Hips/Head", Vector3.zero, new Vector3(0f, 10f, 0f), new Vector3(0f, -14f, 0f), new Vector3(0f, -12f, 0f), Vector3.zero);
        Rot("Hips/Cape", cr, cr + new Vector3(4f, 0f, 8f), cr + new Vector3(10f, 0f, -14f), cr + new Vector3(8f, 0f, -10f), cr);
        Rot("Hips/ArmR", ar, ar + new Vector3(12f, 8f, 20f), ar + new Vector3(-25f, -12f, -25f), ar + new Vector3(-22f, -10f, -22f), ar);
        Rot("Hips/ArmR/Scythe", sc, sc + new Vector3(20f, 0f, 0f), sc + new Vector3(25f, 35f, 0f), sc + new Vector3(22f, 32f, 0f), sc);

        var settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = false;
        AnimationUtility.SetAnimationClipSettings(clip, settings);
        EditorUtility.SetDirty(clip);
        return clip;
    }

    private static AnimationClip SaveClip(string name, float length, PoseFn fn)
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

        const int samples = 24;
        var keys = new System.Collections.Generic.Dictionary<string, Keyframe[]>();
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
            Vec("Hips", "m_LocalPosition", i, t, p.HipsPos);
            Vec("Hips", "localEulerAnglesRaw", i, t, p.HipsRot);
            Vec("Hips/Head", "localEulerAnglesRaw", i, t, p.HeadRot);
            Vec("Hips/Cape", "localEulerAnglesRaw", i, t, p.CapeRot);
            Vec("Hips/ArmR", "localEulerAnglesRaw", i, t, p.ArmRRot);
            Vec("Hips/ArmR/Scythe", "localEulerAnglesRaw", i, t, p.ScytheRot);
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

    private static AnimatorController BuildController(AnimationClip idle, AnimationClip walk, AnimationClip swing)
    {
        // Rebuild in place (never delete + recreate): prefabs keep a live reference to the same asset.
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
        controller.CreateBlendTreeInController("Locomotion", out BlendTree tree, 0);
        tree.blendType = BlendTreeType.Simple1D;
        tree.blendParameter = "Speed";
        tree.useAutomaticThresholds = false;
        tree.AddChild(idle, 0f);
        tree.AddChild(walk, 1f);

        // Additive attack layer: the swing adds on top of idle / glide (no hitch in the hover bob).
        controller.AddParameter(new AnimatorControllerParameter { name = "SwingSpeed", type = AnimatorControllerParameterType.Float, defaultFloat = 1f });
        controller.AddLayer("Attack");
        var layers = controller.layers;
        layers[1].blendingMode = AnimatorLayerBlendingMode.Additive;
        layers[1].defaultWeight = 1f;
        controller.layers = layers;
        var sm = controller.layers[1].stateMachine;
        var empty = sm.AddState("Empty");
        sm.defaultState = empty;
        var swingState = sm.AddState("Swing");
        swingState.motion = swing;
        swingState.speedParameter = "SwingSpeed";
        swingState.speedParameterActive = true;
        var back = swingState.AddTransition(empty);
        back.hasExitTime = true;
        back.exitTime = 1f;
        back.duration = 0f;
        EditorUtility.SetDirty(controller);
        return controller;
    }

    // ---------- Assets ----------

    private static Vector2 V(float r, float y) => new(r, y);

    /// <summary>Faceted on purpose: every face keeps its own flat normal (low-poly look).</summary>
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
        // Copy through the Mesh API, not CopySerialized: CopySerialized updates the asset but leaves
        // the GPU buffer with the old vertex layout until reload.
        mesh.Clear();
        mesh.indexFormat = built.indexFormat;
        mesh.SetVertices(built.vertices);
        mesh.SetNormals(built.normals);
        mesh.SetTangents(built.tangents);
        var uv = new System.Collections.Generic.List<Vector2>();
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
        var existing = parent.Find(name);
        var go = existing != null ? existing.gameObject : new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localEulerAngles = rot;
        go.GetComponent<MeshFilter>().sharedMesh = mesh;
        go.GetComponent<MeshRenderer>().sharedMaterials = mats;
        return go.transform;
    }

    private static void EnsureFolder()
    {
        if (!AssetDatabase.IsValidFolder("Assets/_Project/Art/Characters"))
            AssetDatabase.CreateFolder("Assets/_Project/Art", "Characters");
        if (!AssetDatabase.IsValidFolder(Folder))
            AssetDatabase.CreateFolder("Assets/_Project/Art/Characters", "Reaper");
    }

    // ---------- Materials ----------

    /// <summary>HDR ember eyes: above the Bloom threshold, so they glow inside the black hood.</summary>
    private static readonly Color EyeGlow = new(3f, 0.22f, 0.1f);
    /// <summary>HDR embers held in the hands.</summary>
    private static readonly Color HandGlow = new(3.2f, 0.3f, 0.35f);
    private static readonly Color SparkGlow = new(2.6f, 0.35f, 0.4f);

    /// <summary>
    /// Plain lit material (URP Simple Lit, matte, no specular) with a point-filtered pixel texture.
    /// Switches existing materials in place (Player.prefab keeps its references). _BaseColor stays
    /// white: PlayerHitFlash tints it through a property block.
    /// </summary>
    private static Material LitMat(string name, Texture2D tex)
    {
        string path = $"{Folder}/{name}.mat";
        var shader = Shader.Find(LitShaderName);
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(shader);
            AssetDatabase.CreateAsset(m, path);
        }
        if (m.shader != shader)
        {
            m.shader = shader;
            m.shaderKeywords = new string[0];
        }
        m.SetTexture("_BaseMap", tex);
        m.SetColor("_BaseColor", Color.white);
        m.SetColor("_SpecColor", Color.black);
        m.SetFloat("_Smoothness", 0f);
        m.DisableKeyword("_SPECULAR_COLOR");
        m.DisableKeyword("_SPECGLOSSMAP");
        EditorUtility.SetDirty(m);
        return m;
    }

    private static Material UnlitMat(string name, Color c)
    {
        string path = $"{Folder}/{name}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            AssetDatabase.CreateAsset(m, path);
        }
        m.SetColor("_BaseColor", c);
        EditorUtility.SetDirty(m);
        return m;
    }

    /// <summary>Opaque unlit particle material: square HDR pixels, coloured per particle.</summary>
    private static Material SparkMat(string name, Color c)
    {
        string path = $"{Folder}/{name}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
            AssetDatabase.CreateAsset(m, path);
        }
        m.SetColor("_BaseColor", c);
        EditorUtility.SetDirty(m);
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

    private static Color ClothPixel(int x, int y, System.Random r)
    {
        // Calm, near-flat cloth: low-poly look reads from facets, not texture noise.
        float k = Pick(r, 0.94f, 1f, 1f, 1f, 1.06f);
        var c = new Color(0.21f, 0.19f, 0.225f) * k;
        if (r.NextDouble() < 0.03) c = new Color(0.26f, 0.12f, 0.16f);     // faint crimson thread
        if (x % 8 == 0) c *= 0.8f;                                         // vertical fold line
        c.a = 1f;
        return c;
    }

    private static Color TrimPixel(int x, int y, System.Random r)
    {
        var c = new Color(0.62f, 0.05f, 0.07f) * ((x + y) % 4 == 0 ? 0.72f : Pick(r, 0.92f, 1f, 1.1f));
        c.a = 1f;
        return c;
    }

    private static Color GoldPixel(int x, int y, System.Random r)
    {
        var c = new Color(0.9f, 0.66f, 0.2f) * Pick(r, 0.8f, 1f, 1f, 1.15f);
        if (x == 0 || y == 0 || x == 15 || y == 15) c *= 0.6f;
        c.a = 1f;
        return c;
    }

    private static Color SkinPixel(int x, int y, System.Random r)
    {
        var c = new Color(0.08f, 0.07f, 0.085f) * Pick(r, 0.85f, 1f, 1.2f);
        c.a = 1f;
        return c;
    }

    private static Color WoodPixel(int x, int y, System.Random r)
    {
        float grain = (x % 4 == 0) ? 0.75f : (x % 4 == 2 ? 1.12f : 1f);
        var c = new Color(0.3f, 0.17f, 0.09f) * grain * Pick(r, 0.92f, 1f, 1.05f);
        if (x == 9 && (y == 5 || y == 6)) c = new Color(0.13f, 0.07f, 0.04f); // knot
        c.a = 1f;
        return c;
    }

    private static Color MetalPixel(int x, int y, System.Random r)
    {
        Color c;
        if (y >= 13) c = new Color(0.9f, 0.9f, 0.93f);                     // honed edge (v ~0.97)
        else if (y >= 11) c = new Color(0.58f, 0.59f, 0.63f);
        else c = new Color(0.32f, 0.33f, 0.36f) * Pick(r, 0.85f, 1f, 1f, 1.12f);
        if (y < 11 && r.NextDouble() < 0.05) c = new Color(0.3f, 0.14f, 0.08f); // rust fleck
        c.a = 1f;
        return c;
    }
}
