using UnityEditor;
using UnityEngine;

/// <summary>
/// Creates the relic content once (never overwrites: values may be hand-tuned, prefab may be referenced):
///  - ScriptableObjects/Relics: one RelicData per relic (Multicast Madness ... Vitality's Embrace, Gilded Fortune)
///    + RelicSettings (missing relics are appended to its pool).
///  - Prefabs/Pickups/RelicChest.prefab: low-poly reliquary chest (dark wood, gold bands, glowing gem,
///    warm point light) with a Pickup (kind Chest) on the root, visual on a child like the other pickups.
///  - Materials M_ChestWood / M_ChestGold / M_ChestGem.
/// Menu: Tools/Survivors/Build Relic Assets.
/// </summary>
public static class RelicAssetsGenerator
{
    private const string RelicFolder = "Assets/_Project/ScriptableObjects/Relics";
    private const string ChestPath = "Assets/_Project/Prefabs/Pickups/RelicChest.prefab";
    private const string MatFolder = "Assets/_Project/Materials";
    private const string EnemyFolder = "Assets/_Project/ScriptableObjects/Enemies/";

    [MenuItem("Tools/Survivors/Build Relic Assets")]
    public static void Build()
    {
        if (!AssetDatabase.IsValidFolder(RelicFolder))
            AssetDatabase.CreateFolder("Assets/_Project/ScriptableObjects", "Relics");

        RelicData multicast = EnsureRelic("MulticastMadness", r =>
        {
            r.displayName = "Multicast Madness";
            r.description = "Pick a weapon.\nIt casts its attack twice.\nRepeat hits 50% damage.";
            r.kind = RelicKind.MulticastMadness;
            r.rarity = Rarity.Legendary;
        });
        RelicData grimoire = EnsureRelic("GrimoireOfForbiddenKnowledge", r =>
        {
            r.displayName = "Grimoire of Forbidden Knowledge";
            r.description = "+5% damage per 100 kills.\nMax +25%.";
            r.kind = RelicKind.GrimoireOfForbiddenKnowledge;
            r.rarity = Rarity.Epic;
        });

        RelicData potential = EnsureRelic("UnlimitedPotential", r =>
        {
            r.displayName = "Unlimited Potential";
            r.description = "+10% EXP.";
            r.kind = RelicKind.UnlimitedPotential;
            r.rarity = Rarity.Rare;
        });
        RelicData weaponry = EnsureRelic("EnhancedWeaponry", r =>
        {
            r.displayName = "Enhanced Weaponry";
            r.description = "+1 projectile\nfor all weapons.";
            r.kind = RelicKind.EnhancedWeaponry;
            r.rarity = Rarity.Legendary;
        });
        RelicData boots = EnsureRelic("BootsOfSwiftness", r =>
        {
            r.displayName = "Boots of Swiftness";
            r.description = "+25% move speed.";
            r.kind = RelicKind.BootsOfSwiftness;
            r.rarity = Rarity.Rare;
        });
        RelicData eye = EnsureRelic("MarkOfTheAbyss", r =>
        {
            r.displayName = "Mark of the Abyss";
            r.description = "5% per hit: foe explodes."; // chance per weapon hit (user 2026-12-06), was a timer
            r.kind = RelicKind.MarkOfTheAbyss;
            r.rarity = Rarity.Epic;
        });
        RelicData lucky = EnsureRelic("LuckyDevil", r =>
        {
            r.displayName = "Lucky Devil";
            r.description = "Higher rarity upgrades\nshow up more often.";
            r.kind = RelicKind.LuckyDevil;
            r.rarity = Rarity.Epic;
        });
        RelicData regen = EnsureRelic("VitalitysEmbrace", r =>
        {
            r.displayName = "Vitality's Embrace";
            r.description = "Regenerates 0.5 HP\nper second."; // user 2026-12-06
            r.kind = RelicKind.VitalitysEmbrace;
            r.rarity = Rarity.Rare;
            r.regenPerSecond = 0.5f;
        });
        RelicData gilded = EnsureRelic("GildedFortune", r =>
        {
            r.displayName = "Gilded Fortune";
            r.description = "+25% gold gain."; // user 2026-12-06
            r.kind = RelicKind.GildedFortune;
            r.rarity = Rarity.Rare;
            r.goldBonus = 0.25f;
        });
        RelicData[] all = { multicast, grimoire, potential, weaponry, boots, eye, lucky, regen, gilded };

        string settingsPath = RelicFolder + "/RelicSettings.asset";
        var existing = AssetDatabase.LoadAssetAtPath<RelicSettings>(settingsPath);
        if (existing != null)
        {
            // Append relics missing from the pool; keep the order + anything hand-added.
            var pool = new System.Collections.Generic.List<RelicData>(existing.relicPool ?? new RelicData[0]);
            bool changed = false;
            foreach (RelicData r in all)
                if (!pool.Contains(r))
                {
                    pool.Add(r);
                    changed = true;
                }
            if (changed)
            {
                existing.relicPool = pool.ToArray();
                EditorUtility.SetDirty(existing);
            }
        }
        else
        {
            var s = ScriptableObject.CreateInstance<RelicSettings>();
            s.relicPool = all;
            s.eliteTypes = new[]
            {
                AssetDatabase.LoadAssetAtPath<EnemyData>(EnemyFolder + "Imp.asset"),
                AssetDatabase.LoadAssetAtPath<EnemyData>(EnemyFolder + "Caster.asset"),
                AssetDatabase.LoadAssetAtPath<EnemyData>(EnemyFolder + "Hellknight.asset"),
            };
            AssetDatabase.CreateAsset(s, settingsPath);
        }

        if (AssetDatabase.LoadAssetAtPath<GameObject>(ChestPath) == null)
            BuildChest();

        AssetDatabase.SaveAssets();
        Debug.Log("Relic assets ready: " + RelicFolder + ", " + ChestPath);
    }

    private static RelicData EnsureRelic(string file, System.Action<RelicData> init)
    {
        string path = RelicFolder + "/" + file + ".asset";
        var relic = AssetDatabase.LoadAssetAtPath<RelicData>(path);
        if (relic != null)
            return relic;
        relic = ScriptableObject.CreateInstance<RelicData>();
        init(relic);
        AssetDatabase.CreateAsset(relic, path);
        return relic;
    }

    private static Material EnsureMaterial(string name, Color color, float metallic, float smoothness, Color emission)
    {
        string path = MatFolder + "/" + name + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat != null)
            return mat;
        mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        mat.SetColor("_BaseColor", color);
        mat.SetFloat("_Metallic", metallic);
        mat.SetFloat("_Smoothness", smoothness);
        if (emission.maxColorComponent > 0f)
        {
            mat.EnableKeyword("_EMISSION");
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            mat.SetColor("_EmissionColor", emission);
        }
        AssetDatabase.CreateAsset(mat, path);
        return mat;
    }

    private static void BuildChest()
    {
        Material wood = EnsureMaterial("M_ChestWood", new Color(0.16f, 0.09f, 0.06f), 0f, 0.25f, Color.black);
        Material gold = EnsureMaterial("M_ChestGold", new Color(0.85f, 0.62f, 0.22f), 1f, 0.7f, new Color(0.25f, 0.16f, 0.03f));
        Material gem = EnsureMaterial("M_ChestGem", new Color(1f, 0.8f, 0.35f), 0f, 0.9f, new Color(3.2f, 2.1f, 0.6f));

        var root = new GameObject("RelicChest");
        root.layer = 11; // Pickup
        var visual = new GameObject("Visual");
        visual.transform.SetParent(root.transform, false);
        visual.layer = 11;

        // Body 0.8 x 0.45 x 0.5 from y -0.25, rounded lid (cylinder along x) on top.
        Part(PrimitiveType.Cube, "Base", visual.transform, new Vector3(0f, -0.025f, 0f), Vector3.zero, new Vector3(0.8f, 0.45f, 0.5f), wood);
        Part(PrimitiveType.Cylinder, "Lid", visual.transform, new Vector3(0f, 0.2f, 0f), new Vector3(0f, 0f, 90f), new Vector3(0.5f, 0.42f, 0.5f), wood);
        // Gold bands over body + lid, rim along the seam, corner posts.
        foreach (float x in new[] { -0.26f, 0.26f })
        {
            Part(PrimitiveType.Cube, "Band", visual.transform, new Vector3(x, -0.025f, 0f), Vector3.zero, new Vector3(0.07f, 0.47f, 0.52f), gold);
            Part(PrimitiveType.Cylinder, "LidBand", visual.transform, new Vector3(x, 0.2f, 0f), new Vector3(0f, 0f, 90f), new Vector3(0.52f, 0.035f, 0.52f), gold);
        }
        Part(PrimitiveType.Cube, "Rim", visual.transform, new Vector3(0f, 0.2f, 0f), Vector3.zero, new Vector3(0.84f, 0.05f, 0.54f), gold);
        foreach (float x in new[] { -0.4f, 0.4f })
            foreach (float z in new[] { -0.25f, 0.25f })
                Part(PrimitiveType.Cube, "Corner", visual.transform, new Vector3(x, -0.025f, z), Vector3.zero, new Vector3(0.06f, 0.47f, 0.06f), gold);
        // Lock plate + glowing gem on the front (-z faces the iso camera side well enough; both sides get one).
        foreach (float z in new[] { -0.265f, 0.265f })
        {
            Part(PrimitiveType.Cube, "Lock", visual.transform, new Vector3(0f, 0.1f, z), Vector3.zero, new Vector3(0.16f, 0.18f, 0.03f), gold);
            Part(PrimitiveType.Sphere, "Gem", visual.transform, new Vector3(0f, 0.1f, z * 1.06f), Vector3.zero, new Vector3(0.09f, 0.09f, 0.05f), gem);
        }
        Part(PrimitiveType.Sphere, "TopGem", visual.transform, new Vector3(0f, 0.46f, 0f), Vector3.zero, new Vector3(0.12f, 0.12f, 0.12f), gem);

        var lightGo = new GameObject("Glow");
        lightGo.transform.SetParent(visual.transform, false);
        lightGo.transform.localPosition = new Vector3(0f, 0.6f, 0f);
        var light = lightGo.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = new Color(1f, 0.78f, 0.35f);
        light.intensity = 2.5f;
        light.range = 3.5f;
        light.shadows = LightShadows.None;

        var pickup = root.AddComponent<Pickup>();
        var so = new SerializedObject(pickup);
        so.FindProperty("kind").enumValueIndex = (int)PickupKind.Chest;
        so.FindProperty("visual").objectReferenceValue = visual.transform;
        so.FindProperty("spinSpeed").floatValue = 40f;
        so.FindProperty("bobHeight").floatValue = 0.1f;
        so.FindProperty("pulseAmount").floatValue = 0.04f;
        so.FindProperty("collectDistance").floatValue = 0.9f;
        so.ApplyModifiedPropertiesWithoutUndo();

        PrefabUtility.SaveAsPrefabAsset(root, ChestPath);
        Object.DestroyImmediate(root);
    }

    private static void Part(PrimitiveType type, string name, Transform parent, Vector3 pos, Vector3 euler, Vector3 scale, Material mat)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.layer = 11;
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
