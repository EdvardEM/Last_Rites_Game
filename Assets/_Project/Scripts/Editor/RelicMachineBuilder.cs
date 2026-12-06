using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using M = RelicMachineArtGenerator;

/// <summary>
/// Builds the hell slot machine relic chest screen (user 2026-12-06) under HUD/RelicChest/Panel in the open scene and
/// wires RelicChestScreen. Bakes the art first (RelicMachineArtGenerator). Removes the old fluid-column parts
/// (Frame, Column, RelicIconBack, RelicIcon). Materials in Art/UI/RelicMachine are made once (tuning survives);
/// textures + rect sizes are re-applied every run. Re-run safe. Menu: Tools/Survivors/Build Relic Machine.
/// Panel (veil, Button = claim)
///   Header
///   Aura (HellAura, full screen: halo + floor glow)
///   Machine (shakes / breathes)
///     Lever - WindowBack (ReelWindow) - SelectGlow (HellAura) - Reel (RectMask2D: Item = Ghost + Icon)
///     - WindowFront (ReelWindow front) - Body (HellMachine, Button = start / skip / claim) - Embers (HellAura) - MagmaPool
///   Info (CanvasGroup: RelicName, Description)
///   Prompt
/// </summary>
public static class RelicMachineBuilder
{
    private const string MatFolder = M.Folder;
    private const float MachineY = 100f;
    private const float IconSize = 128f;

    [MenuItem("Tools/Survivors/Build Relic Machine")]
    public static void Build()
    {
        M.Bake();
        var screen = Object.FindAnyObjectByType<RelicChestScreen>(FindObjectsInactive.Include);
        if (screen == null)
        {
            Debug.LogError("Relic machine: no RelicChestScreen in the open scene.");
            return;
        }
        var so = new SerializedObject(screen);
        var panel = so.FindProperty("panel").objectReferenceValue as GameObject;
        if (panel == null)
        {
            Debug.LogError("Relic machine: RelicChestScreen has no panel.");
            return;
        }
        Transform p = panel.transform;
        foreach (string old in new[] { "Frame", "Column", "RelicIconBack", "RelicIcon" })
        {
            Transform t = p.Find(old);
            if (t != null)
                Object.DestroyImmediate(t.gameObject);
        }

        var bodySprite = AssetDatabase.LoadAssetAtPath<Sprite>(M.BodyPath);
        var leverSprite = AssetDatabase.LoadAssetAtPath<Sprite>(M.LeverPath);
        var fxTex = AssetDatabase.LoadAssetAtPath<Texture2D>(M.FxPath);
        var glowTex = AssetDatabase.LoadAssetAtPath<Texture2D>(M.GlowPath);

        var matBody = Mat("M_UI_HellMachine", "Survivors/UI/HellMachine", null);
        matBody.SetTexture("_FxTex", fxTex);
        matBody.SetTexture("_GlowTex", glowTex);
        var matAura = Mat("M_UI_MachineAura", "Survivors/UI/HellAura", m =>
        {
            m.SetColor("_Color", new Color(0.42f, 0.03f, 0.012f, 1f));
            m.SetFloat("_Halo", 1f);
            m.SetFloat("_Embers", 0f);
            m.SetVector("_Center", new Vector4(0.5f, 0.42f, 0f, 0f));
            m.SetFloat("_Radius", 0.42f);
            m.SetFloat("_Flames", 1.2f);
        });
        var matEmbers = Mat("M_UI_MachineEmbers", "Survivors/UI/HellAura", m =>
        {
            m.SetFloat("_Halo", 0f);
            m.SetFloat("_Embers", 1.2f);
            m.SetFloat("_EmberHeight", 0.85f);
        });
        var matSelect = Mat("M_UI_SelectGlow", "Survivors/UI/HellAura", m =>
        {
            m.SetColor("_Color", Color.white);
            m.SetFloat("_Halo", 1.1f);
            m.SetFloat("_Embers", 0f);
            m.SetVector("_Center", new Vector4(0.5f, 0.5f, 0f, 0f));
            m.SetFloat("_Radius", 0.33f);
            m.SetFloat("_Flames", 0.6f);
            m.SetFloat("_Core", 0.5f);
        });
        var matBack = Mat("M_UI_ReelBack", "Survivors/UI/ReelWindow", m => m.SetFloat("_Front", 0f));
        var matFront = Mat("M_UI_ReelFront", "Survivors/UI/ReelWindow", m => m.SetFloat("_Front", 1f));
        var matPool = Mat("M_UI_MagmaPool", "Survivors/UI/MagmaPool", null);

        // Layout (machine-local px). Body = art x Scale; window + socket from the art constants (y down -> up).
        float s = M.Scale;
        var bodySize = new Vector2(M.W * s, M.H * s);
        Vector2 ArtToLocal(float x, float y) => new((x - M.W * 0.5f) * s, -(y - M.H * 0.5f) * s);
        Vector2 winCentre = ArtToLocal((M.WinX0 + M.WinX1) * 0.5f, (M.WinY0 + M.WinY1) * 0.5f);
        var winSize = new Vector2((M.WinX1 - M.WinX0) * s, (M.WinY1 - M.WinY0) * s);

        var veil = panel.GetComponent<Image>();
        var veilButton = Comp<Button>(panel);
        Passive(veilButton, veil);

        var machine = Child<RectTransform>(p, "Machine");
        Centre(machine, new Vector2(0f, MachineY), bodySize);

        // Aura fills the whole screen (behind the machine, not shaking): halo on the machine + magma light
        // rising from the bottom edge, so the red never ends in a visible box (user 2026-12-06).
        Transform oldAura = machine.Find("Aura");
        if (oldAura != null)
            Object.DestroyImmediate(oldAura.gameObject);
        var aura = Child<Image>(p, "Aura");
        Stretch(aura.rectTransform);
        Graphic(aura, null, matAura);
        RectSize(matAura, new Vector2(1920f, 1080f));
        matAura.SetVector("_Center", new Vector4(0.5f, 0.5f + (MachineY - 40f) / 1080f, 0f, 0f));
        matAura.SetFloat("_Radius", 0.45f);
        matAura.SetFloat("_Floor", 0.3f);
        matAura.SetFloat("_FloorHeight", 0.4f);
        matAura.SetFloat("_EdgeFade", 0f);

        var lever = Child<Image>(machine, "Lever");
        Vector2 socket = ArtToLocal(M.SocketX, M.SocketY);
        lever.rectTransform.anchorMin = lever.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        lever.rectTransform.pivot = new Vector2(0.5f, (M.LeverH - M.LeverPivotY) / M.LeverH);
        lever.rectTransform.sizeDelta = new Vector2(M.LeverW * s, M.LeverH * s);
        lever.rectTransform.anchoredPosition = socket;
        lever.rectTransform.localScale = Vector3.one;
        Graphic(lever, leverSprite, null);

        var back = Child<Image>(machine, "WindowBack");
        Centre(back.rectTransform, winCentre, winSize);
        Graphic(back, null, matBack);
        RectSize(matBack, back.rectTransform);

        var select = Child<Image>(machine, "SelectGlow");
        Centre(select.rectTransform, winCentre, new Vector2(320f, 320f));
        Graphic(select, null, matSelect);
        RectSize(matSelect, select.rectTransform);
        select.color = new Color(1f, 0.12f, 0.04f, 0.45f);

        var reel = Child<RectMask2D>(machine, "Reel");
        Centre((RectTransform)reel.transform, winCentre, winSize);
        reel.softness = new Vector2Int(48, 0);
        // Old reel items (text template) go; one fresh template stays.
        for (int i = reel.transform.childCount - 1; i >= 0; i--)
        {
            Transform t = reel.transform.GetChild(i);
            if (t.name != "Item" || t.GetComponent<Text>() != null)
                Object.DestroyImmediate(t.gameObject);
        }
        var item = Child<RectTransform>(reel.transform, "Item");
        Centre(item, Vector2.zero, new Vector2(IconSize, IconSize));
        var ghost = Child<Image>(item, "Ghost");
        Stretch(ghost.rectTransform);
        Graphic(ghost, null, null);
        ghost.preserveAspect = true;
        ghost.color = new Color(1f, 0.35f, 0.25f, 0f);
        var icon = Child<Image>(item, "Icon");
        Stretch(icon.rectTransform);
        Graphic(icon, null, null);
        icon.preserveAspect = true;
        icon.color = Color.white;

        var front = Child<Image>(machine, "WindowFront");
        Centre(front.rectTransform, winCentre, winSize);
        Graphic(front, null, matFront);
        RectSize(matFront, front.rectTransform);

        var body = Child<Image>(machine, "Body");
        Centre(body.rectTransform, Vector2.zero, bodySize);
        Graphic(body, bodySprite, matBody);
        body.raycastTarget = true;
        var bodyButton = Comp<Button>(body.gameObject);
        Passive(bodyButton, body);

        var embers = Child<Image>(machine, "Embers");
        Centre(embers.rectTransform, new Vector2(0f, -60f), new Vector2(1250f, 640f));
        Graphic(embers, null, matEmbers);
        RectSize(matEmbers, embers.rectTransform);

        var pool = Child<Image>(machine, "MagmaPool");
        Centre(pool.rectTransform, new Vector2(0f, -bodySize.y * 0.5f + 14f), new Vector2(1240f, 150f));
        Graphic(pool, null, matPool);
        RectSize(matPool, pool.rectTransform);
        matPool.SetFloat("_Surface", 0.62f);

        string[] order = { "Lever", "WindowBack", "SelectGlow", "Reel", "WindowFront", "Body", "Embers", "MagmaPool" };
        for (int i = 0; i < order.Length; i++)
            machine.Find(order[i]).SetSiblingIndex(i);

        // Texts outside the machine.
        var header = so.FindProperty("header").objectReferenceValue as Text;
        var relicName = so.FindProperty("relicName").objectReferenceValue as Text;
        var description = so.FindProperty("description").objectReferenceValue as Text;
        var prompt = so.FindProperty("prompt").objectReferenceValue as Text;
        Font font = GameFont.Load();

        if (header != null)
        {
            header.transform.SetParent(p, false);
            Centre(header.rectTransform, new Vector2(0f, 490f), new Vector2(900f, 60f));
            TextStyle(header, font, 38, false, new Color(1f, 0.55f, 0.4f));
            header.text = "Reliquary opened!";
            header.gameObject.SetActive(false); // the crest is the title; the top of the screen holds the HUD timer
        }

        var info = Child<CanvasGroup>(p, "Info");
        var infoRt = (RectTransform)info.transform;
        Centre(infoRt, new Vector2(0f, -385f), new Vector2(1100f, 150f));
        info.alpha = 0f;
        info.interactable = false;
        info.blocksRaycasts = false;
        if (relicName != null)
        {
            relicName.transform.SetParent(infoRt, false);
            Centre(relicName.rectTransform, new Vector2(0f, 38f), new Vector2(1100f, 64f));
            TextStyle(relicName, font, 46, false, Color.white);
        }
        if (description != null)
        {
            description.transform.SetParent(infoRt, false);
            Centre(description.rectTransform, new Vector2(0f, -32f), new Vector2(1000f, 76f));
            TextStyle(description, font, 26, true, new Color(0.93f, 0.86f, 0.8f));
        }
        if (prompt != null)
        {
            prompt.transform.SetParent(p, false);
            Centre(prompt.rectTransform, new Vector2(0f, -495f), new Vector2(800f, 44f));
            TextStyle(prompt, font, 26, false, new Color(1f, 0.42f, 0.3f));
        }
        aura.transform.SetSiblingIndex(0);
        if (header != null) header.transform.SetSiblingIndex(1);
        machine.SetSiblingIndex(2);
        info.transform.SetSiblingIndex(3);
        if (prompt != null) prompt.transform.SetSiblingIndex(4);

        so.FindProperty("info").objectReferenceValue = info;
        so.FindProperty("machineButton").objectReferenceValue = bodyButton;
        so.FindProperty("veilButton").objectReferenceValue = veilButton;
        so.FindProperty("machine").objectReferenceValue = machine;
        so.FindProperty("lever").objectReferenceValue = lever.rectTransform;
        so.FindProperty("selectGlow").objectReferenceValue = select;
        so.FindProperty("reelContent").objectReferenceValue = reel.transform;
        so.FindProperty("reelItemTemplate").objectReferenceValue = item;
        so.ApplyModifiedPropertiesWithoutUndo();

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(panel.scene);
        Debug.Log("Relic machine built.");
    }

    // ---------- helpers ----------

    private static Material Mat(string name, string shader, System.Action<Material> init)
    {
        string path = $"{MatFolder}/{name}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m != null)
            return m;
        m = new Material(Shader.Find(shader)) { name = name };
        init?.Invoke(m);
        AssetDatabase.CreateAsset(m, path);
        return m;
    }

    private static void RectSize(Material m, RectTransform rt) => RectSize(m, rt.sizeDelta);

    private static void RectSize(Material m, Vector2 size)
    {
        m.SetVector("_RectSize", new Vector4(size.x, size.y, 0f, 0f));
        m.SetFloat("_PixelSize", M.Scale);
        EditorUtility.SetDirty(m);
    }

    private static T Comp<T>(GameObject go) where T : Component
    {
        var c = go.GetComponent<T>();
        return c != null ? c : go.AddComponent<T>();
    }

    private static T Child<T>(Transform parent, string name) where T : Component
    {
        Transform t = parent.Find(name);
        GameObject go = t != null ? t.gameObject : new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        go.layer = parent.gameObject.layer;
        go.SetActive(true);
        return Comp<T>(go);
    }

    private static void Centre(RectTransform rt, Vector2 pos, Vector2 size)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        rt.localScale = Vector3.one;
        rt.localRotation = Quaternion.identity;
    }

    private static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        rt.localScale = Vector3.one;
    }

    private static void Graphic(Image img, Sprite sprite, Material mat)
    {
        img.sprite = sprite;
        img.material = mat;
        img.type = Image.Type.Simple;
        img.raycastTarget = false;
        img.color = Color.white;
    }

    private static void Passive(Button b, Graphic target)
    {
        b.transition = Selectable.Transition.None;
        b.targetGraphic = target;
        b.navigation = new Navigation { mode = Navigation.Mode.None };
    }

    private static void TextStyle(Text t, Font font, int size, bool bestFit, Color color)
    {
        if (font != null) t.font = font;
        t.fontSize = size;
        t.alignment = TextAnchor.MiddleCenter;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = bestFit ? VerticalWrapMode.Truncate : VerticalWrapMode.Overflow;
        t.resizeTextForBestFit = bestFit;
        t.resizeTextMinSize = 14;
        t.resizeTextMaxSize = size;
        t.color = color;
        t.raycastTarget = false;
    }
}
