using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Gold coins (user 2026-12-04): enemies drop coins on kill, picked up like XP, counted in a HUD
/// element right of the HP bar. Builds, in place:
///  - Art/Pickups/Coin/Coin_Mesh: faceted coin, raised rim, recessed field, centre boss; upright
///    (face normal = local Z), diameter 0.42 m (about an XP soul). Material M_Coin (Survivors/GoldCoin).
///  - Art/UI/Icons/Coin/Icon_Coin.png: 16 px pixel-art coin (point filtered sprite) for the HUD.
///  - Prefabs/Pickups/Coin.prefab: Coin (pickup layer, trigger sphere, kinematic body) -> Visual
///    (spin + bob) -> Model.
///  - Player.prefab gets a PlayerWallet.
///  - Open scene: CoinDropper object (next to XpGemDropper), PickupDropper magnet hook, HUD/CoinCounter
///    (icon + count, right of HUD/HealthBar). Enemy coin values are set by SetEnemyCoinValues once.
/// Materials made once. Menu: Tools/Survivors/Build Coins.
/// </summary>
public static class CoinGenerator
{
    private const string ArtFolder = "Assets/_Project/Art/Pickups/Coin";
    private const string IconFolder = "Assets/_Project/Art/UI/Icons/Coin";
    private const string PrefabPath = "Assets/_Project/Prefabs/Pickups/Coin.prefab";
    private const string PlayerPrefabPath = "Assets/_Project/Prefabs/Player/Player.prefab";
    private const int PickupLayer = 11;

    [MenuItem("Tools/Survivors/Build Coins")]
    public static void Build()
    {
        CharacterGenUtil.EnsureFolder("Assets/_Project/Art/Pickups");
        CharacterGenUtil.EnsureFolder(ArtFolder);
        CharacterGenUtil.EnsureFolder(IconFolder);

        var mesh = CharacterGenUtil.SaveMesh(ArtFolder, "Coin_Mesh", CharacterGenUtil.ToMesh(BuildCoinMesh()));
        var mat = AssetDatabase.LoadAssetAtPath<Material>(ArtFolder + "/M_Coin.mat");
        if (mat == null)
        {
            mat = new Material(Shader.Find("Survivors/GoldCoin")) { name = "M_Coin" };
            AssetDatabase.CreateAsset(mat, ArtFolder + "/M_Coin.mat");
        }
        var icon = BakeIcon();
        var coin = BuildPrefab(mesh, mat);
        EnsureWalletOnPlayer();
        WireScene(coin, icon);
        AssetDatabase.SaveAssets();
        Debug.Log("Coins built.");
    }

    /// <summary>Coins per kill (user 2026-12-04). Only run on request: overwrites EnemyData.coinValue.</summary>
    [MenuItem("Tools/Survivors/Set Enemy Coin Values")]
    public static void SetEnemyCoinValues()
    {
        Set("Imp", 1);
        Set("Bloater", 2);
        Set("Caster", 2);
        Set("Hellknight", 5);
        Set("Archfiend", 300);
        AssetDatabase.SaveAssets();

        static void Set(string asset, int coins)
        {
            var data = AssetDatabase.LoadAssetAtPath<EnemyData>($"Assets/_Project/ScriptableObjects/Enemies/{asset}.asset");
            if (data == null)
            {
                Debug.LogWarning($"EnemyData {asset} not found.");
                return;
            }
            data.coinValue = coins;
            EditorUtility.SetDirty(data);
        }
    }

    // ---------- Mesh ----------

    private static LowPolyMesh BuildCoinMesh()
    {
        var m = new LowPolyMesh(1) { UvTile = 0.25f };
        // Lathe axis (local +y) -> local +Z: the coin stands upright facing +-Z and spins around Y.
        Matrix4x4 axis = Matrix4x4.Rotate(Quaternion.Euler(90f, 0f, 0f));
        Vector2 V(float r, float z) => new(r, z);
        m.Lathe(0, new[]
        {
            V(0f, -0.028f), V(0.045f, -0.028f), V(0.055f, -0.017f), V(0.15f, -0.017f), V(0.165f, -0.03f),
            V(0.2f, -0.03f), V(0.21f, 0f), V(0.2f, 0.03f), V(0.165f, 0.03f), V(0.15f, 0.017f),
            V(0.055f, 0.017f), V(0.045f, 0.028f), V(0f, 0.028f),
        }, 14, axis);
        return m;
    }

    // ---------- Icon ----------

    private static Sprite BakeIcon()
    {
        const int size = 16;
        string path = IconFolder + "/Icon_Coin.png";
        var outline = new Color(0.17f, 0.07f, 0.02f);
        var deep = new Color(0.4f, 0.19f, 0.04f);
        var dark = new Color(0.66f, 0.38f, 0.08f);
        var mid = new Color(0.93f, 0.66f, 0.2f);
        var light = new Color(1f, 0.87f, 0.48f);
        var shine = new Color(1f, 0.98f, 0.86f);
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        var lightDir = new Vector2(-0.7f, 0.7f);
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            var p = new Vector2(x - 7.5f, y - 7.5f);
            float d = p.magnitude;
            Color c;
            if (d > 7.4f)
                c = new Color(0f, 0f, 0f, 0f);
            else if (d > 6.5f)
                c = outline;
            else if (d > 5.1f)
            {
                // Raised rim, lit from the top left.
                float lit = Vector2.Dot(p / Mathf.Max(d, 0.01f), lightDir);
                c = lit > 0.45f ? light : lit > -0.2f ? mid : dark;
            }
            else if (d > 4.3f)
            {
                // Recess wall: inner edge shaded opposite to the rim.
                float lit = Vector2.Dot(p / Mathf.Max(d, 0.01f), lightDir);
                c = lit > 0.2f ? deep : dark;
            }
            else
            {
                // Field + diamond boss in the middle.
                float boss = Mathf.Abs(p.x) + Mathf.Abs(p.y);
                if (boss <= 2.6f)
                    c = p.x + -p.y < -0.5f ? light : p.x + -p.y > 0.5f ? dark : mid;
                else
                    c = p.y - p.x > 1.5f ? mid : dark * 1.15f;
            }
            tex.SetPixel(x, y, c);
        }
        // Glints on the upper-left rim.
        tex.SetPixel(4, 12, shine);
        tex.SetPixel(3, 11, shine);
        tex.SetPixel(5, 13, light);
        tex.Apply();
        System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(path);
        var imp = (TextureImporter)AssetImporter.GetAtPath(path);
        imp.textureType = TextureImporterType.Sprite;
        imp.spriteImportMode = SpriteImportMode.Single;
        imp.filterMode = FilterMode.Point;
        imp.mipmapEnabled = false;
        imp.alphaIsTransparency = true;
        imp.textureCompression = TextureImporterCompression.Uncompressed;
        imp.spritePixelsPerUnit = 16;
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    // ---------- Prefab ----------

    private static Coin BuildPrefab(Mesh mesh, Material mat)
    {
        bool existing = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) != null;
        GameObject root = existing ? PrefabUtility.LoadPrefabContents(PrefabPath) : new GameObject("Coin");
        try
        {
            root.layer = PickupLayer;
            if (!root.TryGetComponent(out SphereCollider col))
                col = root.AddComponent<SphereCollider>();
            col.isTrigger = true;
            col.radius = 0.35f;
            if (!root.TryGetComponent(out Rigidbody body))
                body = root.AddComponent<Rigidbody>();
            body.isKinematic = true; // moving trigger (see Perf notes)
            body.useGravity = false;

            var visual = root.transform.Find("Visual");
            if (visual == null)
            {
                visual = new GameObject("Visual").transform;
                visual.SetParent(root.transform, false);
            }
            visual.gameObject.layer = PickupLayer;
            var model = visual.Find("Model");
            if (model == null)
            {
                model = new GameObject("Model", typeof(MeshFilter), typeof(MeshRenderer)).transform;
                model.SetParent(visual, false);
            }
            model.gameObject.layer = PickupLayer;
            model.GetComponent<MeshFilter>().sharedMesh = mesh;
            var r = model.GetComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;

            if (!root.TryGetComponent(out Coin coin))
                coin = root.AddComponent<Coin>();
            var so = new SerializedObject(coin);
            so.FindProperty("visual").objectReferenceValue = visual;
            so.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        }
        finally
        {
            if (existing)
                PrefabUtility.UnloadPrefabContents(root);
            else
                Object.DestroyImmediate(root);
        }
        return AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath).GetComponent<Coin>();
    }

    private static PlayerWallet EnsureWalletOnPlayer()
    {
        var root = PrefabUtility.LoadPrefabContents(PlayerPrefabPath);
        try
        {
            if (!root.TryGetComponent(out PlayerWallet _))
            {
                root.AddComponent<PlayerWallet>();
                PrefabUtility.SaveAsPrefabAsset(root, PlayerPrefabPath);
            }
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
        return AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath).GetComponent<PlayerWallet>();
    }

    // ---------- Scene ----------

    private static void WireScene(Coin coinPrefab, Sprite icon)
    {
        var xp = Object.FindAnyObjectByType<XpGemDropper>(FindObjectsInactive.Include);
        var wallet = Object.FindAnyObjectByType<PlayerWallet>(FindObjectsInactive.Include);
        var pickups = Object.FindAnyObjectByType<PickupDropper>(FindObjectsInactive.Include);
        var health = Object.FindAnyObjectByType<HealthBar>(FindObjectsInactive.Include);
        if (xp == null || wallet == null || pickups == null || health == null)
        {
            Debug.LogWarning("Build Coins: open the Cathedral scene (needs XpGemDropper, Player with PlayerWallet, PickupDropper, HUD/HealthBar).");
            return;
        }

        // Coin dropper next to the XP dropper, same enemy spawner.
        var dropper = Object.FindAnyObjectByType<CoinDropper>(FindObjectsInactive.Include);
        if (dropper == null)
        {
            var go = new GameObject("CoinDropper");
            go.transform.SetParent(xp.transform.parent, false);
            go.transform.SetSiblingIndex(xp.transform.GetSiblingIndex() + 1);
            dropper = go.AddComponent<CoinDropper>();
        }
        var xpSo = new SerializedObject(xp);
        var dSo = new SerializedObject(dropper);
        dSo.FindProperty("spawner").objectReferenceValue = xpSo.FindProperty("spawner").objectReferenceValue;
        dSo.FindProperty("coinPrefab").objectReferenceValue = coinPrefab;
        dSo.ApplyModifiedPropertiesWithoutUndo();

        var pSo = new SerializedObject(pickups);
        pSo.FindProperty("coins").objectReferenceValue = dropper;
        pSo.FindProperty("playerWallet").objectReferenceValue = wallet;
        pSo.ApplyModifiedPropertiesWithoutUndo();

        BuildCounter(health, wallet, icon);
        EditorSceneManager.MarkSceneDirty(health.gameObject.scene);
        EditorSceneManager.SaveScene(health.gameObject.scene);
    }

    /// <summary>HUD/CoinCounter: coin icon + count, right of the HP bar, vertically centred on it.</summary>
    private static void BuildCounter(HealthBar health, PlayerWallet wallet, Sprite icon)
    {
        var hud = health.transform.parent;
        var hpRect = (RectTransform)health.transform;
        var label = health.transform.Find("Label") != null ? health.transform.Find("Label").GetComponent<Text>() : null;

        var root = hud.Find("CoinCounter") as RectTransform;
        if (root == null)
        {
            root = new GameObject("CoinCounter", typeof(RectTransform)).GetComponent<RectTransform>();
            root.SetParent(hud, false);
            root.SetSiblingIndex(health.transform.GetSiblingIndex() + 1);
        }
        root.gameObject.layer = hud.gameObject.layer;
        root.anchorMin = root.anchorMax = new Vector2(0f, 1f);
        root.pivot = new Vector2(0f, 0.5f);
        float right = hpRect.anchoredPosition.x + hpRect.sizeDelta.x;
        float midY = hpRect.anchoredPosition.y - hpRect.sizeDelta.y * 0.5f;
        root.anchoredPosition = new Vector2(right + 14f, midY);
        root.sizeDelta = new Vector2(240f, 56f);

        var iconRect = Child(root, "Icon");
        iconRect.anchorMin = iconRect.anchorMax = new Vector2(0f, 0.5f);
        iconRect.pivot = new Vector2(0.5f, 0.5f);
        iconRect.anchoredPosition = new Vector2(24f, 0f);
        iconRect.sizeDelta = new Vector2(44f, 44f);
        var image = Get<Image>(iconRect);
        image.sprite = icon;
        image.preserveAspect = true;
        image.raycastTarget = false;
        var iconShadow = Get<Shadow>(iconRect);
        iconShadow.effectColor = new Color(0f, 0f, 0f, 0.8f);
        iconShadow.effectDistance = new Vector2(2f, -2f);

        var countRect = Child(root, "Count");
        countRect.anchorMin = new Vector2(0f, 0f);
        countRect.anchorMax = new Vector2(1f, 1f);
        countRect.pivot = new Vector2(0f, 0.5f);
        countRect.offsetMin = new Vector2(56f, 0f);
        countRect.offsetMax = Vector2.zero;
        var text = Get<Text>(countRect);
        text.font = label != null ? label.font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = 30;
        text.fontStyle = FontStyle.Bold;
        text.alignment = TextAnchor.MiddleLeft;
        text.color = new Color(1f, 0.86f, 0.46f);
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.raycastTarget = false;
        text.text = "0";
        var outline = Get<Outline>(countRect);
        outline.effectColor = new Color(0.08f, 0.03f, 0f, 0.95f);
        outline.effectDistance = new Vector2(1.5f, -1.5f);

        var hudComp = Get<CoinCounterHud>(root);
        var so = new SerializedObject(hudComp);
        so.FindProperty("wallet").objectReferenceValue = wallet;
        so.FindProperty("count").objectReferenceValue = text;
        so.FindProperty("icon").objectReferenceValue = iconRect;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static T Get<T>(Component owner) where T : Component =>
        owner.TryGetComponent(out T c) ? c : owner.gameObject.AddComponent<T>();

    private static RectTransform Child(RectTransform parent, string name)
    {
        var t = parent.Find(name) as RectTransform;
        if (t == null)
        {
            t = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer)).GetComponent<RectTransform>();
            t.SetParent(parent, false);
        }
        t.gameObject.layer = parent.gameObject.layer;
        return t;
    }
}
