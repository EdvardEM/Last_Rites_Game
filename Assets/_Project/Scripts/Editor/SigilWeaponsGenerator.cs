using UnityEditor;
using UnityEngine;

/// <summary>
/// Builds the Unholy Pentagram + Cursed Grimoire weapons once (never overwrites: stats may be hand-tuned,
/// prefabs may be referenced):
///  - Materials M_Pentagram (Survivors/Pentagram), M_BookCover, M_BookPages, M_BookGem.
///  - Prefabs/Weapons/Pentagram.prefab: AuraProjectile + flat quad (radius 2.4 at size 1) + light.
///    Purple fog look + tick fog burst: Tools/Survivors/Build Pentagram Fog (PentagramFogGenerator).
///  - Prefabs/Weapons/CursedBook.prefab: OrbitProjectile + low-poly upright book (crimson leather, pages,
///    gold clasp, glowing gem on the outer cover) + crimson trail.
///  - ScriptableObjects/Weapons/UnholyPentagram + CursedGrimoire, added to the UpgradeSettings weapon pool.
/// Menu: Tools/Survivors/Build Pentagram + Grimoire.
/// </summary>
public static class SigilWeaponsGenerator
{
    private const string MatFolder = "Assets/_Project/Materials";
    private const string PrefabFolder = "Assets/_Project/Prefabs/Weapons";
    private const string WeaponFolder = "Assets/_Project/ScriptableObjects/Weapons";
    private const int ProjectileLayer = 10;

    [MenuItem("Tools/Survivors/Build Pentagram + Grimoire")]
    public static void Build()
    {
        var pentagramMat = Mat("M_Pentagram", () => new Material(Shader.Find("Survivors/Pentagram")));
        var cover = Mat("M_BookCover", () => Lit(new Color(0.28f, 0.03f, 0.04f), 0.1f, 0.45f, Color.black));
        var pages = Mat("M_BookPages", () => Lit(new Color(0.82f, 0.74f, 0.58f), 0f, 0.2f, Color.black));
        var gem = Mat("M_BookGem", () => Lit(new Color(0.9f, 0.1f, 0.08f), 0f, 0.9f, new Color(3f, 0.2f, 0.12f)));
        var gold = AssetDatabase.LoadAssetAtPath<Material>(MatFolder + "/M_ChestGold.mat") ?? gem;

        AuraProjectile pentagram = BuildPentagram(pentagramMat);
        OrbitProjectile book = BuildBook(cover, pages, gold, gem);

        WeaponData pentaData = Weapon("UnholyPentagram", w =>
        {
            w.displayName = "Unholy Pentagram";
            w.description = "Sigil under you.\nBurns foes inside.";
            w.projectilePrefab = pentagram;
            w.firePattern = WeaponFirePattern.Aura;
            w.baseStats = new WeaponStats
            {
                damage = 8f, projectileSpeed = 0f, cooldown = 1f, projectileCount = 1, spreadAngle = 0f,
                pierce = 0, range = 0f, size = 1f, knockback = 0.5f, duration = 0f,
            };
            w.upgradableStats = new[] { WeaponStat.Damage, WeaponStat.FireRate, WeaponStat.Size };
        });
        WeaponData grimoireData = Weapon("CursedGrimoire", w =>
        {
            w.displayName = "Cursed Grimoire";
            w.description = "Two books circle you\nfor 3 s. Hit all they touch.";
            w.projectilePrefab = book;
            w.firePattern = WeaponFirePattern.Orbit;
            w.baseStats = new WeaponStats
            {
                damage = 12f, projectileSpeed = 7f, cooldown = 3f, projectileCount = 2, spreadAngle = 0f,
                pierce = 0, range = 0f, size = 1f, knockback = 3f, duration = 3f,
            };
            w.upgradableStats = new[]
            {
                WeaponStat.Damage, WeaponStat.FireRate, WeaponStat.ProjectileSpeed, WeaponStat.Size, WeaponStat.ProjectileCount,
            };
        });

        // Weapon pool: append if missing.
        string[] guids = AssetDatabase.FindAssets("t:UpgradeSettings");
        if (guids.Length > 0)
        {
            var settings = AssetDatabase.LoadAssetAtPath<UpgradeSettings>(AssetDatabase.GUIDToAssetPath(guids[0]));
            var pool = new System.Collections.Generic.List<WeaponData>(settings.weaponPool ?? new WeaponData[0]);
            bool changed = false;
            foreach (WeaponData w in new[] { pentaData, grimoireData })
                if (!pool.Contains(w))
                {
                    pool.Add(w);
                    changed = true;
                }
            if (changed)
            {
                settings.weaponPool = pool.ToArray();
                EditorUtility.SetDirty(settings);
            }
        }
        AssetDatabase.SaveAssets();
        Debug.Log("Pentagram + Grimoire ready.");
    }

    private static AuraProjectile BuildPentagram(Material mat)
    {
        string path = PrefabFolder + "/Pentagram.prefab";
        var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (existing != null)
            return existing.GetComponent<AuraProjectile>();

        var root = new GameObject("Pentagram") { layer = ProjectileLayer };
        var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
        quad.name = "Sigil";
        quad.layer = ProjectileLayer;
        Object.DestroyImmediate(quad.GetComponent<Collider>());
        quad.transform.SetParent(root.transform, false);
        quad.transform.localEulerAngles = new Vector3(90f, 0f, 0f);
        quad.transform.localScale = Vector3.one * 4.8f; // 2 x baseRadius
        var r = quad.GetComponent<MeshRenderer>();
        r.sharedMaterial = mat;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;

        var lightGo = new GameObject("Glow") { layer = ProjectileLayer };
        lightGo.transform.SetParent(root.transform, false);
        lightGo.transform.localPosition = new Vector3(0f, 0.6f, 0f);
        var light = lightGo.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = new Color(1f, 0.15f, 0.1f);
        light.range = 5f;
        light.intensity = 1.6f;
        light.shadows = LightShadows.None;

        var aura = root.AddComponent<AuraProjectile>();
        var so = new SerializedObject(aura);
        so.FindProperty("visual").objectReferenceValue = r;
        so.FindProperty("glow").objectReferenceValue = light;
        so.ApplyModifiedPropertiesWithoutUndo();
        PrefabUtility.SaveAsPrefabAsset(root, path);
        Object.DestroyImmediate(root);
        return AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponent<AuraProjectile>();
    }

    private static OrbitProjectile BuildBook(Material cover, Material pages, Material gold, Material gem)
    {
        string path = PrefabFolder + "/CursedBook.prefab";
        if (AssetDatabase.LoadAssetAtPath<GameObject>(path) != null)
        {
            // Rebuild the book model inside the existing prefab (keeps its GUID: WeaponData references it).
            GameObject contents = PrefabUtility.LoadPrefabContents(path);
            Transform old = contents.transform.Find("Visual");
            for (int i = old.childCount - 1; i >= 0; i--)
                Object.DestroyImmediate(old.GetChild(i).gameObject);
            BookModel(old, cover, pages, gold, gem);
            var orbitSo = new SerializedObject(contents.GetComponent<OrbitProjectile>());
            orbitSo.FindProperty("baseOrbitRadius").floatValue = 3f;
            orbitSo.FindProperty("baseHitRadius").floatValue = 0.6f;
            orbitSo.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(contents, path);
            PrefabUtility.UnloadPrefabContents(contents);
            return AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponent<OrbitProjectile>();
        }

        var root = new GameObject("CursedBook") { layer = ProjectileLayer };
        var visual = new GameObject("Visual") { layer = ProjectileLayer };
        visual.transform.SetParent(root.transform, false);
        BookModel(visual.transform, cover, pages, gold, gem);

        var trail = root.AddComponent<TrailRenderer>();
        trail.time = 0.25f;
        trail.widthMultiplier = 0.35f;
        trail.minVertexDistance = 0.05f;
        trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        var grad = new Gradient();
        grad.SetKeys(
            new[] { new GradientColorKey(new Color(1f, 0.15f, 0.1f), 0f), new GradientColorKey(new Color(0.4f, 0f, 0.02f), 1f) },
            new[] { new GradientAlphaKey(0.7f, 0f), new GradientAlphaKey(0f, 1f) });
        trail.colorGradient = grad;
        var wisp = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabFolder + "/CandleWisp.prefab");
        var wispTrail = wisp != null ? wisp.GetComponentInChildren<TrailRenderer>(true) : null;
        if (wispTrail != null)
            trail.sharedMaterial = wispTrail.sharedMaterial;

        var orbit = root.AddComponent<OrbitProjectile>();
        var so = new SerializedObject(orbit);
        so.FindProperty("visual").objectReferenceValue = visual.transform;
        so.FindProperty("baseHitRadius").floatValue = 0.6f;
        so.FindProperty("baseOrbitRadius").floatValue = 3f; // outside the pentagram rim (2.4)
        so.ApplyModifiedPropertiesWithoutUndo();
        PrefabUtility.SaveAsPrefabAsset(root, path);
        Object.DestroyImmediate(root);
        return AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponent<OrbitProjectile>();
    }

    /// <summary>
    /// Closed book lying flat, cover up (the iso camera sees the crimson cover + gold, not page edges).
    /// Local z = along the orbit, x = outward. Tilted 25 deg toward the outside so it reads as a book.
    /// </summary>
    private static void BookModel(Transform visual, Material cover, Material pages, Material gold, Material gem)
    {
        visual.localScale = Vector3.one * 1.9f;
        visual.localEulerAngles = new Vector3(0f, 0f, -25f);
        Part(PrimitiveType.Cube, "Cover", visual, Vector3.zero, Vector3.zero, new Vector3(0.38f, 0.1f, 0.5f), cover);
        Part(PrimitiveType.Cube, "Pages", visual, new Vector3(0.012f, 0f, 0f), Vector3.zero, new Vector3(0.36f, 0.08f, 0.47f), pages);
        Part(PrimitiveType.Cube, "Spine", visual, new Vector3(-0.19f, 0f, 0f), Vector3.zero, new Vector3(0.04f, 0.12f, 0.5f), cover);
        foreach (float z in new[] { -0.17f, 0.17f })
            Part(PrimitiveType.Cube, "Band", visual, new Vector3(-0.19f, 0f, z), Vector3.zero, new Vector3(0.05f, 0.13f, 0.035f), gold);
        Part(PrimitiveType.Cube, "Clasp", visual, new Vector3(0.19f, 0f, 0f), Vector3.zero, new Vector3(0.03f, 0.12f, 0.09f), gold);
        foreach (float y in new[] { -0.052f, 0.052f })
        {
            // Gold corner plate + glowing gem on both covers.
            Part(PrimitiveType.Cube, "Plate", visual, new Vector3(0f, y, 0f), new Vector3(0f, 45f, 0f), new Vector3(0.17f, 0.01f, 0.17f), gold);
            Part(PrimitiveType.Sphere, "Gem", visual, new Vector3(0f, y * 1.2f, 0f), Vector3.zero, new Vector3(0.09f, 0.04f, 0.09f), gem);
        }
    }

    private static WeaponData Weapon(string file, System.Action<WeaponData> init)
    {
        string path = WeaponFolder + "/" + file + ".asset";
        var w = AssetDatabase.LoadAssetAtPath<WeaponData>(path);
        if (w != null)
            return w;
        w = ScriptableObject.CreateInstance<WeaponData>();
        init(w);
        AssetDatabase.CreateAsset(w, path);
        return w;
    }

    private static Material Mat(string name, System.Func<Material> make)
    {
        string path = MatFolder + "/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m != null)
            return m;
        m = make();
        AssetDatabase.CreateAsset(m, path);
        return m;
    }

    private static Material Lit(Color color, float metallic, float smoothness, Color emission)
    {
        var m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        m.SetColor("_BaseColor", color);
        m.SetFloat("_Metallic", metallic);
        m.SetFloat("_Smoothness", smoothness);
        if (emission.maxColorComponent > 0f)
        {
            m.EnableKeyword("_EMISSION");
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            m.SetColor("_EmissionColor", emission);
        }
        return m;
    }

    private static void Part(PrimitiveType type, string name, Transform parent, Vector3 pos, Vector3 euler, Vector3 scale, Material mat)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.layer = ProjectileLayer;
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localEulerAngles = euler;
        go.transform.localScale = scale;
        var r = go.GetComponent<MeshRenderer>();
        r.sharedMaterial = mat;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
    }
}
