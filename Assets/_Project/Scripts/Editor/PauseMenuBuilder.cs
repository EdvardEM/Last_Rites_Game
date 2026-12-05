using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Builds HUD/PauseMenu in the open Cathedral scene, laid out after the user's sketch (2026-12-05), 1920 x 1080 reference:
/// - top centre: run timer
/// - left: 4 weapon slots, 4 artifact slots (WeaponSlotsHud / ArtifactSlotsHud copies), 4 x 3 relic grid
/// - centre: Continue / Restart / Quit
/// - right: 4 rows of weapon icon + total damage / average DPS
/// No headings or placeholder labels (user). Re-running is safe (finds or creates, rewires refs).
/// Run Tools/Survivors/Bake Item Icons first (slot frames). Menu: Tools/Survivors/Build Pause Menu.
/// </summary>
public static class PauseMenuBuilder
{
    private const float SlotSize = 104f, SlotGap = 24f, SlotIcon = 70f;
    private const float LeftX = 56f, WeaponRowY = -210f, ArtifactRowY = -380f;
    private const int RelicCols = 4, RelicRows = 3;
    private const float RelicSize = 80f, RelicGap = 22f, RelicIcon = 58f, RelicX = 110f, RelicY = -575f;
    private const float ButtonW = 560f, ButtonH = 100f;
    private static readonly float[] ButtonY = { -258f, -526f, -783f };
    private const float TableRight = -40f, TableW = 570f, TableTop = -205f, RowH = 172f, RowGap = 12f, RowIcon = 140f;

    private static readonly Color Bone = new(0.93f, 0.86f, 0.72f);
    private static readonly Color Crimson = new(0.24f, 0.04f, 0.05f, 0.96f);
    private static readonly Color GoldEdge = new(0.72f, 0.52f, 0.24f, 0.9f);

    [MenuItem("Tools/Survivors/Build Pause Menu")]
    public static void Build()
    {
        var hud = GameObject.Find("HUD");
        if (hud == null)
        {
            Debug.LogError("Pause menu: no HUD in the open scene.");
            return;
        }
        var weaponFrame = AssetDatabase.LoadAssetAtPath<Sprite>(ItemIconGenerator.FrameWeaponPath);
        var artifactFrame = AssetDatabase.LoadAssetAtPath<Sprite>(ItemIconGenerator.FrameArtifactPath);
        var glow = AssetDatabase.LoadAssetAtPath<Sprite>(ItemIconGenerator.FrameGlowPath);
        if (weaponFrame == null || artifactFrame == null || glow == null)
        {
            Debug.LogError("Pause menu: frame sprites missing. Run Tools/Survivors/Bake Item Icons first.");
            return;
        }
        Font font = GameFont.Load();

        var rootRt = Child<RectTransform>(hud.transform, "PauseMenu");
        Stretch(rootRt);
        rootRt.SetAsLastSibling();
        var menu = Comp<PauseMenu>(rootRt.gameObject);

        // Panel = dark veil over the frozen game, blocks clicks to the HUD below.
        var panel = Child<Image>(rootRt, "Panel");
        Stretch(panel.rectTransform);
        panel.color = new Color(0.02f, 0.01f, 0.015f, 0.9f);
        panel.raycastTarget = true;
        Transform p = panel.transform;

        // Timer.
        var timer = Label(p, "Timer", font, 72, TextAnchor.MiddleCenter, Bone);
        Place(timer.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -72f), new Vector2(600f, 100f));
        timer.text = "00:00";

        // Left: weapon + artifact rows (same components as the HUD rows, own slots).
        var weaponsHud = Row<WeaponSlotsHud>(p, "Weapons", WeaponRowY, weaponFrame, glow, font);
        var artifactsHud = Row<ArtifactSlotsHud>(p, "Artifacts", ArtifactRowY, artifactFrame, glow, font);
        var hudWeapons = hud.GetComponentInChildren<WeaponSlotsHud>(true);
        var upgradeSettings = hudWeapons != null
            ? new SerializedObject(hudWeapons).FindProperty("upgradeSettings").objectReferenceValue as UpgradeSettings
            : null;
        var playerWeapons = Object.FindAnyObjectByType<PlayerWeapons>(FindObjectsInactive.Include);
        var artifactInv = Object.FindAnyObjectByType<ArtifactInventory>(FindObjectsInactive.Include);
        SetRef(weaponsHud, "weapons", playerWeapons);
        SetRef(weaponsHud, "upgradeSettings", upgradeSettings);
        SetRef(artifactsHud, "artifacts", artifactInv);

        // Left: relic grid, frames always shown.
        var grid = Child<RectTransform>(p, "Relics");
        Place(grid, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(RelicX, RelicY),
              new Vector2(RelicCols * RelicSize + (RelicCols - 1) * RelicGap, RelicRows * RelicSize + (RelicRows - 1) * RelicGap));
        var relicIcons = new Image[RelicCols * RelicRows];
        for (int i = 0; i < relicIcons.Length; i++)
        {
            int col = i % RelicCols, row = i / RelicCols;
            var cell = Child<Image>(grid, "Relic" + i);
            Place(cell.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                  new Vector2(col * (RelicSize + RelicGap), -row * (RelicSize + RelicGap)), new Vector2(RelicSize, RelicSize));
            cell.sprite = weaponFrame;
            cell.color = new Color(0.8f, 0.75f, 0.75f, 0.9f);
            cell.raycastTarget = false;
            var icon = Child<Image>(cell.transform, "Icon");
            Place(icon.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 1f), new Vector2(RelicIcon, RelicIcon));
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            icon.enabled = false;
            relicIcons[i] = icon;
        }

        // Centre: buttons.
        var cont = MenuButton(p, "ContinueButton", "Continue", ButtonY[0], font);
        var restart = MenuButton(p, "RestartButton", "Restart", ButtonY[1], font);
        var quit = MenuButton(p, "QuitButton", "Quit", ButtonY[2], font);
        var nav = new Navigation { mode = Navigation.Mode.Explicit };
        nav.selectOnDown = restart; cont.navigation = nav;
        nav = new Navigation { mode = Navigation.Mode.Explicit, selectOnUp = cont, selectOnDown = quit }; restart.navigation = nav;
        nav = new Navigation { mode = Navigation.Mode.Explicit, selectOnUp = restart }; quit.navigation = nav;

        // Right: damage table, one row per weapon slot.
        var table = Child<Image>(p, "DamageTable");
        float tableH = 4 * RowH + 3 * RowGap + 24f;
        Place(table.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(TableRight, TableTop + 12f), new Vector2(TableW + 24f, tableH));
        table.color = new Color(0.05f, 0.02f, 0.03f, 0.7f);
        table.raycastTarget = false;
        Edge(table.gameObject, new Color(0.45f, 0.1f, 0.1f, 0.9f), 2f);

        var so = new SerializedObject(menu);
        SerializedProperty rows = so.FindProperty("statRows");
        rows.arraySize = PlayerWeapons.MaxSlots;
        for (int i = 0; i < PlayerWeapons.MaxSlots; i++)
        {
            var row = Child<RectTransform>(table.transform, "Row" + i);
            Place(row, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(12f, -12f - i * (RowH + RowGap)), new Vector2(TableW, RowH));

            var slot = SlotCell(row, "Icon", weaponFrame, glow, font, RowIcon, RowIcon * 0.66f);
            Place((RectTransform)slot.frame.transform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0f), new Vector2(RowIcon + 16f, RowIcon + 16f));

            var stats = Child<Image>(row, "Stats");
            Place(stats.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(RowIcon + 32f, 0f), new Vector2(TableW - RowIcon - 32f, RowH - 12f));
            stats.color = new Color(0.09f, 0.04f, 0.06f, 0.92f);
            stats.raycastTarget = false;
            Edge(stats.gameObject, new Color(0.5f, 0.12f, 0.12f, 0.85f), 2f);

            var dmg = Label(stats.transform, "Damage", font, 40, TextAnchor.MiddleLeft, Bone);
            Place(dmg.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(26f, 28f), new Vector2(TableW - RowIcon - 80f, 56f));
            dmg.rectTransform.pivot = new Vector2(0f, 0.5f);
            dmg.text = "";
            var dps = Label(stats.transform, "Dps", font, 32, TextAnchor.MiddleLeft, new Color(0.85f, 0.45f, 0.38f));
            Place(dps.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(26f, -30f), new Vector2(TableW - RowIcon - 80f, 50f));
            dps.rectTransform.pivot = new Vector2(0f, 0.5f);
            dps.text = "";

            SerializedProperty r = rows.GetArrayElementAtIndex(i);
            SerializedProperty s = r.FindPropertyRelative("slot");
            s.FindPropertyRelative("frame").objectReferenceValue = slot.frame;
            s.FindPropertyRelative("label").objectReferenceValue = slot.label;
            s.FindPropertyRelative("icon").objectReferenceValue = slot.icon;
            s.FindPropertyRelative("glow").objectReferenceValue = slot.glow;
            r.FindPropertyRelative("damage").objectReferenceValue = dmg;
            r.FindPropertyRelative("dps").objectReferenceValue = dps;
        }

        so.FindProperty("panel").objectReferenceValue = panel.gameObject;
        so.FindProperty("timerText").objectReferenceValue = timer;
        so.FindProperty("continueButton").objectReferenceValue = cont;
        so.FindProperty("restartButton").objectReferenceValue = restart;
        so.FindProperty("quitButton").objectReferenceValue = quit;
        SerializedProperty icons = so.FindProperty("relicIcons");
        icons.arraySize = relicIcons.Length;
        for (int i = 0; i < relicIcons.Length; i++)
            icons.GetArrayElementAtIndex(i).objectReferenceValue = relicIcons[i];
        so.FindProperty("game").objectReferenceValue = Object.FindAnyObjectByType<GameManager>(FindObjectsInactive.Include);
        so.FindProperty("weapons").objectReferenceValue = playerWeapons;
        so.FindProperty("relics").objectReferenceValue = Object.FindAnyObjectByType<RelicInventory>(FindObjectsInactive.Include);
        so.FindProperty("levelUp").objectReferenceValue = hud.GetComponentInChildren<LevelUpController>(true);
        so.FindProperty("upgradeSettings").objectReferenceValue = upgradeSettings;
        // Gameplay HUD under the menu rows: hidden while paused (the menu shows its own copies).
        string[] hide = { "HealthBar", "CoinCounter", "WeaponSlots", "ArtifactSlots", "RelicList", "XpBar", "RunHud", "BossHud" };
        SerializedProperty hideProp = so.FindProperty("hideWhileOpen");
        hideProp.arraySize = 0;
        foreach (string n in hide)
        {
            Transform t = hud.transform.Find(n);
            if (t == null)
                continue;
            hideProp.arraySize++;
            hideProp.GetArrayElementAtIndex(hideProp.arraySize - 1).objectReferenceValue = t.gameObject;
        }
        so.ApplyModifiedPropertiesWithoutUndo();

        panel.gameObject.SetActive(false);
        EditorSceneManager.MarkSceneDirty(hud.scene);
        Debug.Log("Pause menu built: HUD/PauseMenu.");
    }

    // ---------- pieces ----------

    private static T Row<T>(Transform parent, string name, float y, Sprite frame, Sprite glow, Font font) where T : MonoBehaviour
    {
        var row = Child<RectTransform>(parent, name);
        Place(row, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(LeftX, y), new Vector2(4 * SlotSize + 3 * SlotGap, SlotSize));
        var hud = Comp<T>(row.gameObject);
        var so = new SerializedObject(hud);
        SerializedProperty slots = so.FindProperty("slots");
        slots.arraySize = 4;
        for (int i = 0; i < 4; i++)
        {
            var slot = SlotCell(row, "Slot" + i, frame, glow, font, SlotSize, SlotIcon);
            Place((RectTransform)slot.frame.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(i * (SlotSize + SlotGap), 0f), new Vector2(SlotSize, SlotSize));
            SerializedProperty s = slots.GetArrayElementAtIndex(i);
            s.FindPropertyRelative("frame").objectReferenceValue = slot.frame;
            s.FindPropertyRelative("label").objectReferenceValue = slot.label;
            s.FindPropertyRelative("icon").objectReferenceValue = slot.icon;
            s.FindPropertyRelative("glow").objectReferenceValue = slot.glow;
        }
        so.ApplyModifiedPropertiesWithoutUndo();
        return hud;
    }

    /// <summary>Frame (root) -> Glow -> Icon -> Badge, like the HUD slots (ItemSlotsUiBuilder). Caller places the root.</summary>
    private static WeaponSlotsHud.Slot SlotCell(Transform parent, string name, Sprite frame, Sprite glow, Font font, float size, float iconSize)
    {
        var frameImg = Child<Image>(parent, name);
        frameImg.rectTransform.pivot = new Vector2(0f, 1f);
        frameImg.sprite = frame;
        frameImg.color = Color.white;
        frameImg.raycastTarget = false;

        var glowImg = Child<Image>(frameImg.transform, "Glow");
        Stretch(glowImg.rectTransform);
        glowImg.sprite = glow;
        glowImg.raycastTarget = false;
        glowImg.enabled = false;

        var icon = Child<Image>(frameImg.transform, "Icon");
        Place(icon.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 1f), new Vector2(iconSize, iconSize));
        icon.preserveAspect = true;
        icon.raycastTarget = false;
        icon.enabled = false;

        var badge = Child<Text>(frameImg.transform, "Badge");
        var brt = badge.rectTransform;
        brt.anchorMin = new Vector2(0f, 0f);
        brt.anchorMax = new Vector2(1f, 0f);
        brt.pivot = new Vector2(1f, 0f);
        brt.anchoredPosition = new Vector2(-12f, 12f);
        brt.sizeDelta = new Vector2(-24f, 22f);
        brt.localScale = Vector3.one;
        badge.font = font;
        badge.fontSize = 18;
        badge.alignment = TextAnchor.LowerRight;
        badge.color = new Color(0.96f, 0.9f, 0.78f);
        badge.raycastTarget = false;
        badge.text = "";
        var outline = Comp<Outline>(badge.gameObject);
        outline.effectColor = new Color(0f, 0f, 0f, 0.95f);
        outline.effectDistance = new Vector2(1.5f, -1.5f);

        glowImg.transform.SetSiblingIndex(0);
        icon.transform.SetSiblingIndex(1);
        badge.transform.SetSiblingIndex(2);
        return new WeaponSlotsHud.Slot { frame = frameImg, glow = glowImg, icon = icon, label = badge };
    }

    private static Button MenuButton(Transform parent, string name, string text, float y, Font font)
    {
        var img = Child<Image>(parent, name);
        Place(img.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, y), new Vector2(ButtonW, ButtonH));
        img.sprite = null;
        img.color = Color.white; // Button tint below sets the colour
        img.raycastTarget = true;
        Edge(img.gameObject, GoldEdge, 2.5f);
        var button = Comp<Button>(img.gameObject);
        button.targetGraphic = img;
        button.transition = Selectable.Transition.ColorTint;
        var colors = ColorBlock.defaultColorBlock;
        colors.normalColor = Crimson;
        colors.highlightedColor = new Color(0.48f, 0.08f, 0.09f, 1f);
        colors.selectedColor = new Color(0.4f, 0.07f, 0.08f, 1f);
        colors.pressedColor = new Color(0.62f, 0.12f, 0.12f, 1f);
        colors.disabledColor = new Color(0.15f, 0.12f, 0.12f, 0.6f);
        colors.colorMultiplier = 1f;
        colors.fadeDuration = 0.08f;
        button.colors = colors;

        var label = Label(img.transform, "Label", font, 46, TextAnchor.MiddleCenter, Bone);
        Stretch(label.rectTransform);
        label.text = text;
        return button;
    }

    private static Text Label(Transform parent, string name, Font font, int size, TextAnchor align, Color color)
    {
        var t = Child<Text>(parent, name);
        t.font = font;
        t.fontSize = size;
        t.alignment = align;
        t.color = color;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        var shadow = Comp<Shadow>(t.gameObject);
        shadow.effectColor = new Color(0f, 0f, 0f, 0.9f);
        shadow.effectDistance = new Vector2(2f, -2f);
        return t;
    }

    private static void Edge(GameObject go, Color color, float width)
    {
        var o = Comp<Outline>(go.gameObject);
        o.effectColor = color;
        o.effectDistance = new Vector2(width, -width);
        o.useGraphicAlpha = false;
    }

    /// <summary>GetComponent or AddComponent. No "??": GetComponent can return Unity's fake null in the editor.</summary>
    private static T Comp<T>(GameObject go) where T : Component
    {
        var c = go.GetComponent<T>();
        return c != null ? c : go.AddComponent<T>();
    }

    private static void SetRef(Object owner, string prop, Object value)
    {
        var so = new SerializedObject(owner);
        so.FindProperty(prop).objectReferenceValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static T Child<T>(Transform parent, string name) where T : Component
    {
        Transform t = parent.Find(name);
        GameObject go = t != null ? t.gameObject : new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        go.layer = parent.gameObject.layer;
        var c = go.GetComponent<T>();
        return c != null ? c : go.AddComponent<T>();
    }

    private static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        rt.localScale = Vector3.one;
    }

    private static void Place(RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
    {
        rt.anchorMin = rt.anchorMax = anchor;
        rt.pivot = pivot;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        rt.localScale = Vector3.one;
    }
}
