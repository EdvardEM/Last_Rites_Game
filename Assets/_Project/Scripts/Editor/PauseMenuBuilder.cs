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
/// No headings or placeholder labels (user). Every item box is one size (SlotSize). The damage table spans exactly
/// from the top of Continue to the bottom of Quit. Buttons, row plates and the table frame use the grim stone art from
/// PauseMenuArtGenerator (baked here). Re-running is safe (finds or creates, rewires refs).
/// Run Tools/Survivors/Bake Item Icons first (slot frames). Menu: Tools/Survivors/Build Pause Menu.
/// </summary>
public static class PauseMenuBuilder
{
    private const float SlotSize = 104f, SlotGap = 24f, SlotIcon = 70f;
    private const float LeftX = 56f, WeaponRowY = -210f, ArtifactRowY = -380f;
    private const int RelicCols = 4, RelicRows = 3;
    private const float RelicSize = SlotSize, RelicGap = SlotGap, RelicIcon = SlotSize - 8f, RelicX = LeftX, RelicY = -550f;
    private const float ButtonW = 560f, ButtonH = 100f;
    private static readonly float[] ButtonY = { -258f, -526f, -783f };
    // Table: top of Continue to bottom of Quit. Art T_PauseTable is 297 x 313 px shown 2x.
    private const float TableRight = -40f, TableW = 594f;
    private static float TableTop => ButtonY[0] + ButtonH * 0.5f;
    private static float TableH => (ButtonY[0] + ButtonH * 0.5f) - (ButtonY[2] - ButtonH * 0.5f);
    private const float TablePad = 38f, RowH = 132f, PlateH = 116f; // pad clears the 32 px stone border

    private static readonly Color Bone = new(0.93f, 0.86f, 0.72f);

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
        PauseMenuArtGenerator.Bake();
        var buttonArt = AssetDatabase.LoadAssetAtPath<Sprite>(PauseMenuArtGenerator.ButtonPath);
        var plateArt = AssetDatabase.LoadAssetAtPath<Sprite>(PauseMenuArtGenerator.PlatePath);
        var tableArt = AssetDatabase.LoadAssetAtPath<Sprite>(PauseMenuArtGenerator.TablePath);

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
        var weaponsHud = Row<WeaponSlotsHud>(p, "Weapons", WeaponRowY, weaponFrame, glow, font, menu, PauseTooltipTarget.Kind.Weapon);
        var artifactsHud = Row<ArtifactSlotsHud>(p, "Artifacts", ArtifactRowY, artifactFrame, glow, font, menu, PauseTooltipTarget.Kind.Artifact);
        var hudWeapons = hud.GetComponentInChildren<WeaponSlotsHud>(true);
        var upgradeSettings = hudWeapons != null
            ? new SerializedObject(hudWeapons).FindProperty("upgradeSettings").objectReferenceValue as UpgradeSettings
            : null;
        var playerWeapons = Object.FindAnyObjectByType<PlayerWeapons>(FindObjectsInactive.Include);
        var artifactInv = Object.FindAnyObjectByType<ArtifactInventory>(FindObjectsInactive.Include);
        SetRef(weaponsHud, "weapons", playerWeapons);
        SetRef(weaponsHud, "upgradeSettings", upgradeSettings);
        SetRef(artifactsHud, "artifacts", artifactInv);

        // Left: relic grid = bare icons on a soft dark disc (like the in-game relic row), 4 columns, no frames,
        // no empty cells. PauseMenu clones more cells when needed and shrinks the grid to fit.
        var grid = Child<RectTransform>(p, "Relics");
        Place(grid, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(RelicX, RelicY),
              new Vector2(RelicCols * RelicSize + (RelicCols - 1) * RelicGap, RelicRows * RelicSize + (RelicRows - 1) * RelicGap));
        var layout = Comp<GridLayoutGroup>(grid.gameObject);
        layout.cellSize = new Vector2(RelicSize, RelicSize);
        layout.spacing = new Vector2(RelicGap, RelicGap);
        layout.startCorner = GridLayoutGroup.Corner.UpperLeft;
        layout.startAxis = GridLayoutGroup.Axis.Horizontal;
        layout.childAlignment = TextAnchor.UpperLeft;
        layout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        layout.constraintCount = RelicCols;
        var shadowSprite = AssetDatabase.LoadAssetAtPath<Sprite>(ItemIconGenerator.IconShadowPath);
        var relicIcons = new Image[RelicCols * RelicRows];
        for (int i = 0; i < relicIcons.Length; i++)
        {
            var cell = Child<RectTransform>(grid, "Relic" + i);
            var oldFrame = cell.GetComponent<Image>(); // earlier version: framed cell
            if (oldFrame != null)
                Object.DestroyImmediate(oldFrame);
            cell.localScale = Vector3.one;
            var shadow = Child<Image>(cell, "Shadow");
            Place(shadow.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -3f), new Vector2(RelicIcon * 1.2f, RelicIcon * 1.2f));
            shadow.sprite = shadowSprite;
            shadow.color = Color.white;
            shadow.raycastTarget = false;
            var icon = Child<Image>(cell, "Icon");
            Place(icon.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(RelicIcon, RelicIcon));
            icon.preserveAspect = true;
            icon.raycastTarget = true; // hover -> tooltip
            icon.enabled = true;
            Target(cell.gameObject, menu, PauseTooltipTarget.Kind.Relic, i);
            shadow.transform.SetSiblingIndex(0);
            icon.transform.SetSiblingIndex(1);
            cell.gameObject.SetActive(false);
            relicIcons[i] = icon;
        }

        // Centre: buttons.
        var cont = MenuButton(p, "ContinueButton", "Continue", ButtonY[0], font, buttonArt);
        var restart = MenuButton(p, "RestartButton", "Restart", ButtonY[1], font, buttonArt);
        var quit = MenuButton(p, "QuitButton", "Quit", ButtonY[2], font, buttonArt);
        var nav = new Navigation { mode = Navigation.Mode.Explicit };
        nav.selectOnDown = restart; cont.navigation = nav;
        nav = new Navigation { mode = Navigation.Mode.Explicit, selectOnUp = cont, selectOnDown = quit }; restart.navigation = nav;
        nav = new Navigation { mode = Navigation.Mode.Explicit, selectOnUp = restart }; quit.navigation = nav;

        // Right: damage table, one row per weapon slot.
        var table = Child<Image>(p, "DamageTable");
        Place(table.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(TableRight, TableTop), new Vector2(TableW, TableH));
        table.sprite = tableArt;
        table.color = Color.white;
        table.raycastTarget = false;
        NoEdge(table.gameObject);
        float innerW = TableW - 2f * TablePad;
        float rowStep = (TableH - 2f * TablePad - RowH) / (PlayerWeapons.MaxSlots - 1); // rows fill the frame evenly

        var so = new SerializedObject(menu);
        SerializedProperty rows = so.FindProperty("statRows");
        rows.arraySize = PlayerWeapons.MaxSlots;
        for (int i = 0; i < PlayerWeapons.MaxSlots; i++)
        {
            var row = Child<RectTransform>(table.transform, "Row" + i);
            Place(row, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(TablePad, -TablePad - i * rowStep), new Vector2(innerW, RowH));

            var slot = SlotCell(row, "Icon", weaponFrame, glow, font, SlotSize, SlotIcon);
            Place((RectTransform)slot.frame.transform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(6f, 0f), new Vector2(SlotSize, SlotSize));
            slot.frame.raycastTarget = true;
            Target(slot.frame.gameObject, menu, PauseTooltipTarget.Kind.Weapon, i);

            var stats = Child<Image>(row, "Stats");
            float plateX = SlotSize + 18f, plateW = innerW - plateX;
            Place(stats.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(plateX, 0f), new Vector2(plateW, PlateH));
            stats.sprite = plateArt;
            stats.color = Color.white;
            stats.raycastTarget = false;
            NoEdge(stats.gameObject);

            var dmg = Label(stats.transform, "Damage", font, 38, TextAnchor.MiddleLeft, Bone);
            Place(dmg.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(30f, 22f), new Vector2(plateW - 110f, 50f));
            dmg.rectTransform.pivot = new Vector2(0f, 0.5f);
            dmg.text = "";
            var dps = Label(stats.transform, "Dps", font, 30, TextAnchor.MiddleLeft, new Color(0.88f, 0.5f, 0.42f));
            Place(dps.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(30f, -24f), new Vector2(plateW - 110f, 44f));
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

        // Tooltip: dark grim card beside the hovered item, sized to its text, never catches the pointer.
        var tip = Child<Image>(p, "Tooltip");
        tip.rectTransform.anchorMin = tip.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        tip.rectTransform.pivot = new Vector2(0f, 1f);
        tip.rectTransform.sizeDelta = new Vector2(TooltipW, 0f);
        tip.rectTransform.localScale = Vector3.one;
        tip.sprite = null;
        tip.color = new Color(0.06f, 0.05f, 0.06f, 0.97f);
        tip.raycastTarget = false;
        var tipEdge = Comp<Outline>(tip.gameObject);
        tipEdge.effectColor = new Color(0.5f, 0.5f, 0.53f, 0.95f);
        tipEdge.effectDistance = new Vector2(2f, -2f);
        tipEdge.useGraphicAlpha = false;
        var vlg = Comp<VerticalLayoutGroup>(tip.gameObject);
        vlg.padding = new RectOffset(18, 18, 14, 16);
        vlg.spacing = 4f;
        vlg.childAlignment = TextAnchor.UpperLeft;
        vlg.childControlWidth = vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;
        var fit = Comp<ContentSizeFitter>(tip.gameObject);
        fit.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        var tipTitle = TipText(tip.transform, "Title", font, 30, Bone);
        var tipSub = TipText(tip.transform, "Sub", font, 20, new Color(0.62f, 0.62f, 0.66f));
        var tipBody = TipText(tip.transform, "Body", font, 24, new Color(0.86f, 0.82f, 0.74f));
        tipTitle.transform.SetSiblingIndex(0);
        tipSub.transform.SetSiblingIndex(1);
        tipBody.transform.SetSiblingIndex(2);
        tip.transform.SetAsLastSibling();
        tip.gameObject.SetActive(false);
        so.FindProperty("tooltip").objectReferenceValue = tip.rectTransform;
        so.FindProperty("tooltipTitle").objectReferenceValue = tipTitle;
        so.FindProperty("tooltipSub").objectReferenceValue = tipSub;
        so.FindProperty("tooltipBody").objectReferenceValue = tipBody;
        so.FindProperty("artifacts").objectReferenceValue = artifactInv;

        so.FindProperty("panel").objectReferenceValue = panel.gameObject;
        so.FindProperty("timerText").objectReferenceValue = timer;
        so.FindProperty("continueButton").objectReferenceValue = cont;
        so.FindProperty("restartButton").objectReferenceValue = restart;
        so.FindProperty("quitButton").objectReferenceValue = quit;
        so.FindProperty("relicGrid").objectReferenceValue = grid;
        so.FindProperty("relicMaxHeight").floatValue = 1080f + RelicY - 40f; // to 40 px above the bottom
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
        // Health bar stays (dimmed under the veil, user 2026-12-05). Boss bar stays too, in place and dimmed under
        // the veil like the rest (user 2026-12-06, no copy in the menu).
        string[] hide = { "CoinCounter", "WeaponSlots", "ArtifactSlots", "RelicList", "XpBar", "RunHud" };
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

    private static T Row<T>(Transform parent, string name, float y, Sprite frame, Sprite glow, Font font,
                            PauseMenu menu, PauseTooltipTarget.Kind kind) where T : MonoBehaviour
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
            slot.frame.raycastTarget = true; // hover -> tooltip
            Target(slot.frame.gameObject, menu, kind, i);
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

    /// <summary>Grey cracked stone slab with skulls (art), tinted brighter on hover / select.</summary>
    private static Button MenuButton(Transform parent, string name, string text, float y, Font font, Sprite art)
    {
        var img = Child<Image>(parent, name);
        Place(img.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, y), new Vector2(ButtonW, ButtonH));
        img.sprite = art;
        img.color = Color.white; // Button tint below sets the colour
        img.raycastTarget = true;
        NoEdge(img.gameObject);
        var button = Comp<Button>(img.gameObject);
        button.targetGraphic = img;
        button.transition = Selectable.Transition.ColorTint;
        var colors = ColorBlock.defaultColorBlock;
        colors.normalColor = new Color(0.72f, 0.72f, 0.72f, 1f);
        colors.highlightedColor = Color.white;
        colors.selectedColor = new Color(0.9f, 0.88f, 0.88f, 1f);
        colors.pressedColor = new Color(0.55f, 0.5f, 0.5f, 1f);
        colors.disabledColor = new Color(0.35f, 0.35f, 0.35f, 0.6f);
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

    private const float TooltipW = 400f;

    private static void Target(GameObject go, PauseMenu menu, PauseTooltipTarget.Kind kind, int index)
    {
        var t = Comp<PauseTooltipTarget>(go);
        t.menu = menu;
        t.kind = kind;
        t.index = index;
        EditorUtility.SetDirty(t);
    }

    private static Text TipText(Transform parent, string name, Font font, int size, Color color)
    {
        var t = Child<Text>(parent, name);
        t.font = font;
        t.fontSize = size;
        t.alignment = TextAnchor.UpperLeft;
        t.color = color;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.lineSpacing = 0.95f;
        t.raycastTarget = false;
        t.text = "";
        var shadow = Comp<Shadow>(t.gameObject);
        shadow.effectColor = new Color(0f, 0f, 0f, 0.9f);
        shadow.effectDistance = new Vector2(1.5f, -1.5f);
        return t;
    }

    /// <summary>Drops the flat outline of the old plain boxes (the stone art has its own edge).</summary>
    private static void NoEdge(GameObject go)
    {
        var o = go.GetComponent<Outline>();
        if (o != null)
            Object.DestroyImmediate(o);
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
