using UnityEditor;
using UnityEngine;
using static CharacterGenUtil;

/// <summary>
/// Builds the Reliquary Crossbow bolt look: a low-poly blessed arrow (dark wood shaft, gold
/// four-blade broadhead, small gold cross guard, gold bands + nock, ivory fletching; 16 px Simple Lit
/// textures like the characters) inside a soft golden aura (Survivors/HolyAura), a cross glint at the
/// head (Survivors/HolyGlint), a short golden trail (TrailRenderer, Survivors/HolyParticle strip) and
/// drifting gold motes (particles, HolyParticle sprite). Rewires Prefabs/Weapons/CrossbowBolt.prefab
/// in place: the Projectile component, its hit radius and the WeaponData reference stay untouched.
/// Mesh + textures rewritten each build, materials made once. Arrow axis = +Z (head forward).
/// Menu: Tools/Survivors/Build Holy Bolt.
/// </summary>
public static class HolyBoltGenerator
{
    private const string Folder = "Assets/_Project/Art/Weapons/HolyBolt";
    private const string PrefabPath = "Assets/_Project/Prefabs/Weapons/CrossbowBolt.prefab";

    private const int SubWood = 0, SubGold = 1, SubFeather = 2;

    [MenuItem("Tools/Survivors/Build Holy Bolt")]
    public static void Build()
    {
        EnsureFolder("Assets/_Project/Art/Weapons");
        EnsureFolder(Folder);

        var wood = LitOnce(Folder, "M_Bolt_Wood", Tex(Folder, "T_Bolt_Wood", WoodPixel));
        var gold = LitOnce(Folder, "M_Bolt_Gold", Tex(Folder, "T_Bolt_Gold", GoldPixel), 0.55f);
        var feather = LitOnce(Folder, "M_Bolt_Feather", Tex(Folder, "T_Bolt_Feather", FeatherPixel));
        var arrow = SaveMesh(Folder, "HolyBolt_Arrow", ToMesh(BuildArrow()));

        var aura = FxOnce("M_HolyAura", "Survivors/HolyAura", null);
        var glint = FxOnce("M_HolyGlint", "Survivors/HolyGlint", null);
        var trail = FxOnce("M_HolyTrail", "Survivors/HolyParticle", m => m.SetFloat("_Shape", 0f));
        var mote = FxOnce("M_HolyMote", "Survivors/HolyParticle", m =>
        {
            m.SetFloat("_Shape", 1f);
            m.SetFloat("_Intensity", 1.3f);
        });

        WirePrefab(arrow, new[] { wood, gold, feather }, aura, glint, trail, mote);
        AssetDatabase.SaveAssets();
        Debug.Log("Holy Bolt built.");
    }

    // ---------- Arrow mesh ----------

    private static LowPolyMesh BuildArrow()
    {
        var m = new LowPolyMesh(3) { UvTile = 0.25f };
        // Lathe axis (local +y) -> arrow axis +z.
        Matrix4x4 axis = Matrix4x4.Rotate(Quaternion.Euler(90f, 0f, 0f));

        // Shaft.
        m.Lathe(SubWood, new[] { V(0.019f, -0.44f), V(0.019f, 0.29f) }, 6, axis);
        // Gold nock (closed end) and two gold bands.
        m.Lathe(SubGold, new[] { V(0f, -0.5f), V(0.026f, -0.49f), V(0.026f, -0.445f), V(0.019f, -0.435f) }, 6, axis);
        Band(m, axis, -0.12f);
        Band(m, axis, 0.13f);
        // Socket, then the four-blade broadhead (4-sided lathe = diamond blades on x and y).
        m.Lathe(SubGold, new[] { V(0.019f, 0.28f), V(0.031f, 0.3f), V(0.031f, 0.36f) }, 6, axis);
        m.Lathe(SubGold, new[] { V(0.031f, 0.36f), V(0.088f, 0.41f), V(0.05f, 0.47f), V(0f, 0.6f) }, 4, axis);
        // Small cross guard behind the head (reliquary cross).
        m.Box(SubGold, new Vector3(0f, 0f, 0.235f), new Vector3(0.15f, 0.022f, 0.022f), Quaternion.identity);
        m.Box(SubGold, new Vector3(0f, 0f, 0.235f), new Vector3(0.022f, 0.15f, 0.022f), Quaternion.identity);

        // Three ivory vanes, one on top, two-sided.
        for (int i = 0; i < 3; i++)
        {
            float a = (90f + i * 120f) * Mathf.Deg2Rad;
            var d = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
            Vector3 bl = d * 0.019f + Vector3.forward * -0.43f;
            Vector3 br = d * 0.019f + Vector3.forward * -0.19f;
            Vector3 tr = d * 0.06f + Vector3.forward * -0.27f;
            Vector3 tl = d * 0.088f + Vector3.forward * -0.45f;
            Vector3 side = Vector3.Cross(d, Vector3.forward);
            m.Quad(SubFeather, bl, br, tr, tl, side);
            m.Quad(SubFeather, bl, br, tr, tl, -side);
        }
        return m;
    }

    private static void Band(LowPolyMesh m, Matrix4x4 axis, float z)
    {
        m.Lathe(SubGold, new[] { V(0.019f, z - 0.02f), V(0.027f, z - 0.012f), V(0.027f, z + 0.012f), V(0.019f, z + 0.02f) }, 6, axis);
    }

    // ---------- 16 px textures ----------

    private static Color WoodPixel(int x, int y, System.Random r)
    {
        float grain = 0.75f + 0.25f * Mathf.Sin(x * 1.7f + (float)r.NextDouble() * 0.8f);
        float n = 0.85f + (float)r.NextDouble() * 0.15f;
        return new Color(0.22f, 0.12f, 0.07f) * grain * n * 1.3f;
    }

    private static Color GoldPixel(int x, int y, System.Random r)
    {
        float n = (float)r.NextDouble();
        float shine = (x + y) % 7 == 0 ? 1.25f : 1f;
        var c = Color.Lerp(new Color(0.62f, 0.42f, 0.14f), new Color(0.92f, 0.72f, 0.32f), 0.4f + 0.5f * n) * shine;
        c.a = 1f;
        return c;
    }

    private static Color FeatherPixel(int x, int y, System.Random r)
    {
        // Ivory barbs with a faint gold edge stripe.
        float barb = (x + y / 2) % 3 == 0 ? 0.88f : 1f;
        float n = 0.92f + (float)r.NextDouble() * 0.08f;
        Color c = y >= 13 ? new Color(0.85f, 0.66f, 0.3f) : new Color(0.86f, 0.82f, 0.72f);
        return c * barb * n;
    }

    // ---------- FX materials (made once) ----------

    private static Material FxOnce(string name, string shader, System.Action<Material> init)
    {
        string path = $"{Folder}/{name}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m != null)
            return m;
        m = new Material(Shader.Find(shader)) { name = name };
        AssetDatabase.CreateAsset(m, path);
        init?.Invoke(m);
        EditorUtility.SetDirty(m);
        return m;
    }

    // ---------- Prefab ----------

    private static void WirePrefab(Mesh arrow, Material[] arrowMats, Material aura, Material glint, Material trail, Material mote)
    {
        Mesh sphere = BuiltinMesh(PrimitiveType.Sphere);
        Mesh quad = BuiltinMesh(PrimitiveType.Quad);

        var root = PrefabUtility.LoadPrefabContents(PrefabPath);
        try
        {
            int layer = root.layer;
            var visual = root.transform.Find("Visual");
            if (visual == null)
            {
                visual = new GameObject("Visual", typeof(MeshFilter), typeof(MeshRenderer)).transform;
                visual.SetParent(root.transform, false);
            }
            visual.localPosition = Vector3.zero;
            visual.localRotation = Quaternion.identity;
            visual.localScale = Vector3.one;
            Render(visual, arrow, layer, arrowMats);

            var auraT = Child(root.transform, "Aura", layer);
            auraT.localPosition = new Vector3(0f, 0f, 0.06f);
            auraT.localScale = new Vector3(0.28f, 0.28f, 1.3f);
            Render(auraT, sphere, layer, aura);

            var glintT = Child(root.transform, "Glint", layer);
            glintT.localPosition = new Vector3(0f, 0f, 0.42f);
            glintT.localScale = Vector3.one;
            Render(glintT, quad, layer, glint);

            var trailT = Child(root.transform, "Trail", layer);
            trailT.localPosition = new Vector3(0f, 0f, -0.42f);
            BuildTrail(trailT.gameObject, trail);

            var motesT = Child(root.transform, "Motes", layer);
            motesT.localPosition = Vector3.zero;
            BuildMotes(motesT.gameObject, mote);

            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private static Mesh BuiltinMesh(PrimitiveType type)
    {
        var go = GameObject.CreatePrimitive(type);
        Mesh mesh = go.GetComponent<MeshFilter>().sharedMesh;
        Object.DestroyImmediate(go);
        return mesh;
    }

    private static Transform Child(Transform parent, string name, int layer)
    {
        var t = parent.Find(name);
        if (t == null)
        {
            t = new GameObject(name).transform;
            t.SetParent(parent, false);
        }
        t.localRotation = Quaternion.identity;
        t.gameObject.layer = layer;
        return t;
    }

    private static void Render(Transform t, Mesh mesh, int layer, params Material[] mats)
    {
        t.gameObject.layer = layer;
        if (!t.TryGetComponent(out MeshFilter f))
            f = t.gameObject.AddComponent<MeshFilter>();
        f.sharedMesh = mesh;
        if (!t.TryGetComponent(out MeshRenderer r))
            r = t.gameObject.AddComponent<MeshRenderer>();
        r.sharedMaterials = mats;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
        r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
        r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
    }

    /// <summary>Short golden streak: ~2 m at 30 m/s. Cleared by Projectile.Launch on reuse.</summary>
    private static void BuildTrail(GameObject go, Material mat)
    {
        if (!go.TryGetComponent(out TrailRenderer t))
            t = go.AddComponent<TrailRenderer>();
        t.time = 0.07f;
        t.minVertexDistance = 0.08f;
        t.widthMultiplier = 0.16f;
        t.widthCurve = new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0.1f));
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(new Color(1f, 0.9f, 0.7f), 0f), new GradientColorKey(new Color(1f, 0.75f, 0.4f), 1f) },
                  new[] { new GradientAlphaKey(0.9f, 0f), new GradientAlphaKey(0f, 1f) });
        t.colorGradient = g;
        t.textureMode = LineTextureMode.Stretch;
        t.alignment = LineAlignment.View;
        t.numCapVertices = 2;
        t.sharedMaterial = mat;
        t.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        t.receiveShadows = false;
        t.emitting = true;
    }

    /// <summary>Gold motes shed along the flight, drifting up and fading (world space).</summary>
    private static void BuildMotes(GameObject go, Material mat)
    {
        if (!go.TryGetComponent(out ParticleSystem ps))
            ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.duration = 1f;
        main.loop = true;
        main.playOnAwake = true;
        main.startSpeed = 0f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.25f, 0.55f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.13f);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.8f, 0.45f, 1f), new Color(0.95f, 0.62f, 0.25f, 1f));
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.scalingMode = ParticleSystemScalingMode.Hierarchy;
        main.maxParticles = 60;

        var emission = ps.emission;
        emission.rateOverTime = 55f;
        emission.rateOverDistance = 0f;

        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(0.18f, 0.18f, 0.9f);

        var vel = ps.velocityOverLifetime;
        vel.enabled = true;
        vel.space = ParticleSystemSimulationSpace.World;
        vel.x = new ParticleSystem.MinMaxCurve(-0.25f, 0.25f);
        vel.y = new ParticleSystem.MinMaxCurve(0.3f, 0.9f);
        vel.z = new ParticleSystem.MinMaxCurve(-0.25f, 0.25f);

        var size = ps.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.4f), new Keyframe(0.25f, 1f), new Keyframe(1f, 0f)));

        var col = ps.colorOverLifetime;
        col.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                  new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(0f, 1f) });
        col.color = g;

        var r = go.GetComponent<ParticleSystemRenderer>();
        r.renderMode = ParticleSystemRenderMode.Billboard;
        r.sharedMaterial = mat;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
    }
}
