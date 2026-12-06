using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Rebuilds the item UI in the open Cathedral scene (run after Tools/Survivors/Bake Item Icons):
/// - HUD/WeaponSlots + HUD/ArtifactSlots: rows of 4 square 96 px slots under the health bar (frame sprite with the
///   dark recess, rarity glow ring, 64 px icon, small badge text).
/// - HUD/RelicList: held relics as a centred row of bare 64 px icons at the bottom middle of the screen (no text).
/// - Level-up cards: an "Icon" image (112 px) between the rarity line and the title; texts re-laid around it.
/// - Relic chest: big "RelicIcon" next to the name, and an icon on every reel item (icon above a small name).
/// Wires the new references into WeaponSlotsHud, ArtifactSlotsHud, LevelUpController and RelicChestScreen.
/// Re-running is safe (finds or creates). Menu: Tools/Survivors/Build Item Slot UI.
/// </summary>
public static class ItemSlotsUiBuilder
{
    private const float SlotSize = 96f, SlotGap = 8f, IconSize = 64f;
    private const float WeaponRowY = -128f, ArtifactRowY = WeaponRowY - SlotSize - 10f;
    private const int RelicIcons = 8;               // >= relics in the pool (7)
    private const float RelicIconSize = 64f, RelicGap = 10f, RelicRowBottom = 22f;

    [MenuItem("Tools/Survivors/Build Item Slot UI")]
    public static void Build()
    {
        var hud = GameObject.Find("HUD");
        if (hud == null)
        {
            Debug.LogError("Item slot UI: no HUD in the open scene.");
            return;
        }
        var weaponFrame = AssetDatabase.LoadAssetAtPath<Sprite>(ItemIconGenerator.FrameWeaponPath);
        var artifactFrame = AssetDatabase.LoadAssetAtPath<Sprite>(ItemIconGenerator.FrameArtifactPath);
        var glow = AssetDatabase.LoadAssetAtPath<Sprite>(ItemIconGenerator.FrameGlowPath);
        if (weaponFrame == null || artifactFrame == null || glow == null)
        {
            Debug.LogError("Item slot UI: frame sprites missing. Run Tools/Survivors/Bake Item Icons first.");
            return;
        }

        Font font = FindFont(hud);
        Row(hud.transform.Find("WeaponSlots"), WeaponRowY, weaponFrame, glow, font, hud.GetComponentInChildren<WeaponSlotsHud>(true));
        Row(hud.transform.Find("ArtifactSlots"), ArtifactRowY, artifactFrame, glow, font, hud.GetComponentInChildren<ArtifactSlotsHud>(true));
        RelicRow(hud.GetComponentInChildren<RelicsHud>(true));

        Cards(hud.GetComponentInChildren<LevelUpController>(true));
        RelicScreen(hud.GetComponentInChildren<RelicChestScreen>(true));

        EditorSceneManager.MarkSceneDirty(hud.scene);
        Debug.Log("Item slot UI built.");
    }

    private static Font FindFont(GameObject hud)
    {
        return GameFont.Load();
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
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        rt.localScale = Vector3.one;
    }

    private static void Centre(RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        rt.anchorMin = rt.anchorMax = anchor;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        rt.localScale = Vector3.one;
    }

    // ---------- HUD rows ----------

    private static void Row(Transform row, float y, Sprite frame, Sprite glow, Font font, MonoBehaviour owner)
    {
        if (row == null || owner == null)
            return;
        var rowRt = (RectTransform)row;
        rowRt.anchoredPosition = new Vector2(rowRt.anchoredPosition.x, y);
        rowRt.sizeDelta = new Vector2(4 * SlotSize + 3 * SlotGap, SlotSize);

        var so = new SerializedObject(owner);
        SerializedProperty slots = so.FindProperty("slots");
        slots.arraySize = 4;
        for (int i = 0; i < 4; i++)
        {
            var slotRt = Child<RectTransform>(row, "Slot" + i);
            slotRt.anchorMin = slotRt.anchorMax = new Vector2(0f, 1f);
            slotRt.pivot = new Vector2(0f, 1f);
            slotRt.anchoredPosition = new Vector2(i * (SlotSize + SlotGap), 0f);
            slotRt.sizeDelta = new Vector2(SlotSize, SlotSize);
            slotRt.localScale = Vector3.one;

            Transform old = slotRt.Find("Inner"); // old text-only slot
            if (old != null)
                Object.DestroyImmediate(old.gameObject);

            var frameImg = slotRt.GetComponent<Image>();
            if (frameImg == null)
                frameImg = slotRt.gameObject.AddComponent<Image>();
            frameImg.sprite = frame;
            frameImg.color = Color.white;
            frameImg.raycastTarget = false;

            var glowImg = Child<Image>(slotRt, "Glow");
            Stretch(glowImg.rectTransform);
            glowImg.sprite = glow;
            glowImg.raycastTarget = false;

            var icon = Child<Image>(slotRt, "Icon");
            Centre(icon.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 1f), new Vector2(IconSize, IconSize));
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            icon.enabled = false;

            var badge = Child<Text>(slotRt, "Badge");
            var brt = badge.rectTransform;
            brt.anchorMin = new Vector2(0f, 0f);
            brt.anchorMax = new Vector2(1f, 0f);
            brt.pivot = new Vector2(1f, 0f);
            brt.anchoredPosition = new Vector2(-12f, 12f);
            brt.sizeDelta = new Vector2(-24f, 22f);
            badge.font = font;
            badge.fontSize = 17;
            badge.fontStyle = FontStyle.Bold;
            badge.alignment = TextAnchor.LowerRight;
            badge.color = new Color(0.96f, 0.9f, 0.78f);
            badge.raycastTarget = false;
            badge.text = "";
            var outline = badge.GetComponent<Outline>();
            if (outline == null)
                outline = badge.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.95f);
            outline.effectDistance = new Vector2(1.5f, -1.5f);

            // Draw order: frame (root) -> glow -> icon -> badge.
            glowImg.transform.SetSiblingIndex(0);
            icon.transform.SetSiblingIndex(1);
            badge.transform.SetSiblingIndex(2);

            SerializedProperty s = slots.GetArrayElementAtIndex(i);
            s.FindPropertyRelative("frame").objectReferenceValue = frameImg;
            s.FindPropertyRelative("label").objectReferenceValue = badge;
            s.FindPropertyRelative("icon").objectReferenceValue = icon;
            s.FindPropertyRelative("glow").objectReferenceValue = glowImg;
        }
        // Old colour defaults were for tinted text slots.
        so.FindProperty("emptyColor").colorValue = new Color(0.55f, 0.55f, 0.55f, 0.85f);
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // ---------- Relic row ----------

    /// <summary>Turns the old text list into a bottom-centre icon row (centred layout, pre-made icons).</summary>
    private static void RelicRow(RelicsHud hud)
    {
        if (hud == null)
            return;
        var go = hud.gameObject;
        var oldOutline = go.GetComponent<Outline>();
        if (oldOutline != null)
            Object.DestroyImmediate(oldOutline);
        var oldText = go.GetComponent<Text>();
        if (oldText != null)
            Object.DestroyImmediate(oldText);

        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);
        rt.pivot = new Vector2(0.5f, 0f);
        rt.anchoredPosition = new Vector2(0f, RelicRowBottom);
        rt.sizeDelta = new Vector2(RelicIcons * (RelicIconSize + RelicGap), RelicIconSize);

        var layout = go.GetComponent<HorizontalLayoutGroup>();
        if (layout == null)
            layout = go.AddComponent<HorizontalLayoutGroup>();
        layout.childAlignment = TextAnchor.LowerCenter;
        layout.spacing = RelicGap;
        layout.childControlWidth = layout.childControlHeight = false;
        layout.childForceExpandWidth = layout.childForceExpandHeight = false;

        var so = new SerializedObject(hud);
        SerializedProperty icons = so.FindProperty("icons");
        icons.arraySize = RelicIcons;
        for (int i = 0; i < RelicIcons; i++)
        {
            // Cell (layout size) -> Shadow (soft dark disc, bigger than the icon) -> Icon.
            var cell = Child<RectTransform>(go.transform, "Relic" + i);
            var oldImg = cell.GetComponent<Image>(); // earlier version: the cell was the icon
            if (oldImg != null)
                Object.DestroyImmediate(oldImg);
            cell.sizeDelta = new Vector2(RelicIconSize, RelicIconSize);
            cell.localScale = Vector3.one;

            var shadow = Backing(cell, "Shadow", new Vector2(0.5f, 0.5f), new Vector2(0f, -2f), RelicIconSize * 1.3f);
            shadow.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(ItemIconGenerator.IconShadowPath);
            var img = Child<Image>(cell, "Icon");
            Centre(img.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(RelicIconSize, RelicIconSize));
            img.preserveAspect = true;
            img.raycastTarget = false;
            shadow.transform.SetSiblingIndex(0);
            img.transform.SetSiblingIndex(1);
            cell.gameObject.SetActive(false);
            icons.GetArrayElementAtIndex(i).objectReferenceValue = img;
        }
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // ---------- Level-up cards ----------

    private static void Cards(LevelUpController controller)
    {
        if (controller == null)
            return;
        var so = new SerializedObject(controller);
        SerializedProperty cards = so.FindProperty("cards");
        for (int i = 0; i < cards.arraySize; i++)
        {
            SerializedProperty card = cards.GetArrayElementAtIndex(i);
            var button = card.FindPropertyRelative("button").objectReferenceValue as Button;
            if (button == null)
                continue;
            Transform root = button.transform;
            // Tag line ("WEAPON · NEW · RARE", "ARTIFACT · NEW"): one line only. The band is too short for two
            // lines at the 9 px minimum, so best fit shrinks long tags instead of wrapping them (2026-12-06).
            SetBand(root, "Rarity", 0.8092f, 0.8508f);
            Transform tagT = root.Find("Rarity");
            if (tagT != null && tagT.TryGetComponent(out Text tag))
            {
                tag.resizeTextForBestFit = true;
                tag.resizeTextMinSize = 9;
                tag.resizeTextMaxSize = 17;
                tag.horizontalOverflow = HorizontalWrapMode.Wrap;
                tag.verticalOverflow = VerticalWrapMode.Truncate;
            }
            SetBand(root, "Title", 0.43f, 0.555f);
            SetBand(root, "Description", 0.11f, 0.43f);

            var back = Backing(root, "IconBack", new Vector2(0.5f, 0.675f), Vector2.zero, 170f);
            var icon = Child<Image>(root, "Icon");
            Centre(icon.rectTransform, new Vector2(0.5f, 0.675f), Vector2.zero, new Vector2(128f, 128f));
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            Transform trim = root.Find("Trim");
            int at = trim != null ? trim.GetSiblingIndex() + 1 : root.childCount - 1;
            back.transform.SetSiblingIndex(at);
            icon.transform.SetSiblingIndex(at + 1);
            card.FindPropertyRelative("icon").objectReferenceValue = icon;
        }
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    /// <summary>Dark soft disc behind a big icon.</summary>
    private static Image Backing(Transform parent, string name, Vector2 anchor, Vector2 pos, float size)
    {
        var img = Child<Image>(parent, name);
        Centre(img.rectTransform, anchor, pos, new Vector2(size, size));
        img.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(ItemIconGenerator.IconBackingPath);
        img.color = Color.white;
        img.raycastTarget = false;
        return img;
    }

    private static void SetBand(Transform root, string name, float y0, float y1)
    {
        var rt = root.Find(name) as RectTransform;
        if (rt == null)
            return;
        rt.anchorMin = new Vector2(rt.anchorMin.x, y0);
        rt.anchorMax = new Vector2(rt.anchorMax.x, y1);
    }

    // ---------- Relic chest ----------

    private static void RelicScreen(RelicChestScreen screen)
    {
        if (screen == null)
            return;
        var so = new SerializedObject(screen);
        var panel = so.FindProperty("panel").objectReferenceValue as GameObject;
        if (panel == null)
            return;

        var back = Backing(panel.transform, "RelicIconBack", new Vector2(0.5f, 0.5f), new Vector2(200f, 175f), 230f);
        var icon = Child<Image>(panel.transform, "RelicIcon");
        Centre(icon.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(200f, 175f), new Vector2(192f, 192f));
        icon.transform.SetSiblingIndex(back.transform.GetSiblingIndex() + 1);
        icon.preserveAspect = true;
        icon.raycastTarget = false;
        icon.enabled = false;
        so.FindProperty("relicIcon").objectReferenceValue = icon;

        void Move(string prop, float y, float h)
        {
            var t = so.FindProperty(prop).objectReferenceValue as Text;
            if (t == null) return;
            t.rectTransform.anchoredPosition = new Vector2(t.rectTransform.anchoredPosition.x, y);
            t.rectTransform.sizeDelta = new Vector2(t.rectTransform.sizeDelta.x, h);
        }
        Move("relicName", 40f, 80f);
        Move("description", -80f, 150f);

        // Reel items: icon on top, smaller name under it. The Text box is only the 25 px strip under the icon
        // (pivot below the box keeps the reel's slot centre where RelicChestScreen puts it), so long names in
        // the all-caps Exocet shrink (best fit 9-18) instead of climbing under the icon (2026-12-06).
        var template = so.FindProperty("reelItemTemplate").objectReferenceValue as Text;
        if (template != null)
        {
            template.fontSize = 15;
            template.alignment = TextAnchor.LowerCenter;
            template.resizeTextForBestFit = true;
            template.resizeTextMinSize = 9;
            template.resizeTextMaxSize = 18;
            template.verticalOverflow = VerticalWrapMode.Truncate;
            template.rectTransform.pivot = new Vector2(0.5f, 38f / 25f); // slot spans 76 px: text = bottom 25
            template.rectTransform.sizeDelta = new Vector2(template.rectTransform.sizeDelta.x, 25f);
            var itemIcon = Child<Image>(template.transform, "Icon");
            Centre(itemIcon.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, 25f), new Vector2(50f, 50f));
            itemIcon.preserveAspect = true;
            itemIcon.raycastTarget = false;
        }
        so.ApplyModifiedPropertiesWithoutUndo();
    }
}
