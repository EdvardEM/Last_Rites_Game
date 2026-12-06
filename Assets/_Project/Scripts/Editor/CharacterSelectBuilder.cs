using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Start menu (user 2026-12-06): HUD/CharacterSelect, drawn over everything (last HUD child):
/// Panel = dark veil + red halo (Survivors/UI/HellAura, M_UI_CharacterAura) + title "Pick your character" +
/// Card (Button: lit iron slot frame, pulsing red glow ring, 128 px Reaper icon shown 2x) + name + line + prompt.
/// Wires CharacterSelectScreen. Bakes the Reaper icon first. Re-run safe. Menu: Tools/Survivors/Build Character Select.
/// </summary>
public static class CharacterSelectBuilder
{
    private const string AuraPath = "Assets/_Project/Materials/UI/M_UI_CharacterAura.mat";
    private const float CardSize = 340f, IconSize = 256f;

    [MenuItem("Tools/Survivors/Build Character Select")]
    public static void Build()
    {
        ItemIconGenerator.BakeCharacters();
        var hud = GameObject.Find("HUD");
        if (hud == null)
        {
            Debug.LogError("Character select: no HUD in the open scene.");
            return;
        }
        Font font = GameFont.Load();
        var frame = AssetDatabase.LoadAssetAtPath<Sprite>(ItemIconGenerator.FrameWeaponPath);
        var glow = AssetDatabase.LoadAssetAtPath<Sprite>(ItemIconGenerator.FrameGlowPath);
        var reaper = AssetDatabase.LoadAssetAtPath<Sprite>(ItemIconGenerator.ReaperIconPath);

        var aura = AssetDatabase.LoadAssetAtPath<Material>(AuraPath);
        if (aura == null)
        {
            ItemIconGenerator.EnsureFolders("Assets/_Project/Materials/UI");
            aura = new Material(Shader.Find("Survivors/UI/HellAura")) { name = "M_UI_CharacterAura" };
            aura.SetColor("_Color", new Color(0.5f, 0.04f, 0.02f, 1f));
            aura.SetFloat("_Halo", 1f);
            aura.SetFloat("_Embers", 0f);
            aura.SetVector("_Center", new Vector4(0.5f, 0.5f, 0f, 0f));
            aura.SetFloat("_Radius", 0.42f);
            aura.SetFloat("_Flames", 1f);
            aura.SetFloat("_Floor", 0.3f);
            aura.SetFloat("_FloorHeight", 0.4f);
            aura.SetFloat("_EdgeFade", 0f);
            aura.SetVector("_RectSize", new Vector4(1920f, 1080f, 0f, 0f));
            AssetDatabase.CreateAsset(aura, AuraPath);
        }

        var root = Child<RectTransform>(hud.transform, "CharacterSelect");
        Stretch(root);
        root.SetAsLastSibling();
        var screen = root.GetComponent<CharacterSelectScreen>();
        if (screen == null)
            screen = root.gameObject.AddComponent<CharacterSelectScreen>();

        var panel = Child<Image>(root, "Panel");
        Stretch(panel.rectTransform);
        panel.sprite = null;
        panel.color = new Color(0.015f, 0.006f, 0.01f, 0.96f);
        panel.raycastTarget = true; // blocks clicks to anything under it

        var halo = Child<Image>(panel.transform, "Aura");
        Stretch(halo.rectTransform);
        halo.material = aura;
        halo.color = Color.white;
        halo.raycastTarget = false;

        var title = Child<Text>(panel.transform, "Title");
        Place(title.rectTransform, new Vector2(0f, 330f), new Vector2(1400f, 96f));
        Style(title, font, 72, new Color(0.95f, 0.88f, 0.8f));
        title.text = "Pick your character";
        Outline(title, new Color(0.45f, 0.02f, 0.02f, 1f), 3f);

        var card = Child<Button>(panel.transform, "ReaperCard");
        var cardRt = (RectTransform)card.transform;
        Place(cardRt, new Vector2(0f, 20f), new Vector2(CardSize, CardSize));
        var frameImg = card.GetComponent<Image>();
        if (frameImg == null)
            frameImg = card.gameObject.AddComponent<Image>();
        frameImg.sprite = frame;
        frameImg.color = Color.white;
        frameImg.raycastTarget = true;
        card.targetGraphic = frameImg;
        card.transition = Selectable.Transition.None;
        card.navigation = new Navigation { mode = Navigation.Mode.None };

        var cardGlow = Child<Image>(card.transform, "Glow");
        Stretch(cardGlow.rectTransform);
        cardGlow.sprite = glow;
        cardGlow.color = new Color(0.9f, 0.1f, 0.05f, 0.6f);
        cardGlow.raycastTarget = false;

        var icon = Child<Image>(card.transform, "Icon");
        Place(icon.rectTransform, new Vector2(0f, 4f), new Vector2(IconSize, IconSize));
        icon.sprite = reaper;
        icon.preserveAspect = true;
        icon.color = Color.white;
        icon.raycastTarget = false;

        var name = Child<Text>(panel.transform, "Name");
        Place(name.rectTransform, new Vector2(0f, -205f), new Vector2(900f, 64f));
        Style(name, font, 48, new Color(0.9f, 0.16f, 0.1f));
        name.text = "The Reaper";
        Outline(name, new Color(0f, 0f, 0f, 0.9f), 2f);

        var line = Child<Text>(panel.transform, "Description");
        Place(line.rectTransform, new Vector2(0f, -262f), new Vector2(1000f, 44f));
        Style(line, font, 26, new Color(0.85f, 0.8f, 0.75f));
        line.text = "Starts with the Reaper's Scythe";

        var prompt = Child<Text>(panel.transform, "Prompt");
        Place(prompt.rectTransform, new Vector2(0f, -400f), new Vector2(900f, 44f));
        Style(prompt, font, 28, new Color(1f, 0.42f, 0.3f));
        prompt.text = "Click the Reaper to begin";

        panel.gameObject.SetActive(true);

        var so = new SerializedObject(screen);
        so.FindProperty("panel").objectReferenceValue = panel.gameObject;
        so.FindProperty("reaperCard").objectReferenceValue = card;
        so.FindProperty("cardVisual").objectReferenceValue = cardRt;
        so.FindProperty("cardGlow").objectReferenceValue = cardGlow;
        so.FindProperty("prompt").objectReferenceValue = prompt;
        so.ApplyModifiedPropertiesWithoutUndo();

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(hud.scene);
        Debug.Log("Character select built.");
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
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        rt.localScale = Vector3.one;
    }

    private static void Place(RectTransform rt, Vector2 pos, Vector2 size)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        rt.localScale = Vector3.one;
    }

    private static void Style(Text t, Font font, int size, Color color)
    {
        if (font != null) t.font = font;
        t.fontSize = size;
        t.alignment = TextAnchor.MiddleCenter;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.color = color;
        t.raycastTarget = false;
    }

    private static void Outline(Text t, Color color, float size)
    {
        var o = t.GetComponent<UnityEngine.UI.Outline>();
        if (o == null)
            o = t.gameObject.AddComponent<UnityEngine.UI.Outline>();
        o.effectColor = color;
        o.effectDistance = new Vector2(size, -size);
    }
}
