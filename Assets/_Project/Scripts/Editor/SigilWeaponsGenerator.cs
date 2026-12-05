using UnityEditor;
using UnityEngine;

/// <summary>
/// Builds the Unholy Pentagram + Cursed Grimoire weapons once (never overwrites: stats may be hand-tuned,
/// prefabs may be referenced):
///  - Material M_Pentagram (Survivors/Pentagram).
///  - Prefabs/Weapons/Pentagram.prefab: AuraProjectile + flat quad (radius 2.4 at size 1) + light.
///    Purple fog look + tick fog burst: Tools/Survivors/Build Pentagram Fog (PentagramFogGenerator).
///  - Prefabs/Weapons/CursedBook.prefab: OrbitProjectile + trail; look = GrimoireModelGenerator (ruined
///    book with an eye, foggy black + purple trail).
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

        AuraProjectile pentagram = BuildPentagram(pentagramMat);
        OrbitProjectile book = BuildBook();

        WeaponData pentaData = Weapon("UnholyPentagram", w =>
        {
            w.displayName = "Unholy Pentagram";
            w.description = "Sigil under you.\nBurns foes inside.";
            w.projectilePrefab = pentagram;
            w.firePattern = WeaponFirePattern.Aura;
            w.baseStats = new WeaponStats
            {
                damage = 8f, projectileSpeed = 0f, cooldown = 1f, projectileCount = 1, spreadAngle = 0f,
                pierce = 0, range = 0f, size = 1f, knockback = 3f, duration = 0f,
            };
            w.upgradableStats = new[] { WeaponStat.Damage, WeaponStat.FireRate, WeaponStat.Size, WeaponStat.Knockback };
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
                WeaponStat.Knockback, WeaponStat.Duration,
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

    /// <summary>
    /// Makes CursedBook.prefab once (root + Visual + OrbitProjectile + trail); the look (ruined book with an
    /// eye, foggy trail) is built in place by GrimoireModelGenerator, also on every rerun.
    /// </summary>
    private static OrbitProjectile BuildBook()
    {
        string path = PrefabFolder + "/CursedBook.prefab";
        if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null)
        {
            var root = new GameObject("CursedBook") { layer = ProjectileLayer };
            var visual = new GameObject("Visual") { layer = ProjectileLayer };
            visual.transform.SetParent(root.transform, false);
            root.AddComponent<TrailRenderer>();
            var orbit = root.AddComponent<OrbitProjectile>();
            var so = new SerializedObject(orbit);
            so.FindProperty("visual").objectReferenceValue = visual.transform;
            so.FindProperty("baseHitRadius").floatValue = 0.6f;
            so.FindProperty("baseOrbitRadius").floatValue = 3f; // outside the pentagram rim (2.4)
            so.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
        }
        GrimoireModelGenerator.Build();
        return AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponent<OrbitProjectile>();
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
}
