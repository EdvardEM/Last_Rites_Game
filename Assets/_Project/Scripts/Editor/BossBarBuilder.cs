using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Boss HP bar look (user 2026-12-06: hellish magma outline, magma fluid fill, not too bright): replaces the plain
/// Background / Fill under HUD/BossHud/BossBar with one "MagmaBar" Image (Survivors/UI/BossMagmaBar) and wires
/// BossHealthBar.magmaBar. Material M_UI_BossMagmaBar is made once (tuning survives); layout props (_RectSize,
/// _PixelSize, _Margin) are re-applied every run. Re-run safe. Menu: Tools/Survivors/Build Boss Bar.
/// </summary>
public static class BossBarBuilder
{
    private const string MatPath = "Assets/_Project/Materials/UI/M_UI_BossMagmaBar.mat";
    private const float BarWidth = 780f, BarHeight = 68f, PixelSize = 2f, Margin = 6f, Border = 5f;
    private const float RootHeight = 86f, NameHeight = 40f;

    [MenuItem("Tools/Survivors/Build Boss Bar")]
    public static void Build()
    {
        var hud = Object.FindAnyObjectByType<BossHealthBar>(FindObjectsInactive.Include);
        if (hud == null)
        {
            Debug.LogError("Boss bar: no BossHealthBar in the open scene.");
            return;
        }
        var so = new SerializedObject(hud);
        var root = so.FindProperty("root").objectReferenceValue as GameObject;
        if (root == null)
        {
            Debug.LogError("Boss bar: BossHealthBar has no root.");
            return;
        }
        var rootRt = (RectTransform)root.transform;
        rootRt.sizeDelta = new Vector2(rootRt.sizeDelta.x, RootHeight);

        Transform old = root.transform.Find("Background");
        if (old != null)
            Object.DestroyImmediate(old.gameObject);

        var mat = AssetDatabase.LoadAssetAtPath<Material>(MatPath);
        if (mat == null)
        {
            ItemIconGenerator.EnsureFolders("Assets/_Project/Materials/UI");
            mat = new Material(Shader.Find("Survivors/UI/BossMagmaBar")) { name = "M_UI_BossMagmaBar" };
            AssetDatabase.CreateAsset(mat, MatPath);
        }
        mat.SetVector("_RectSize", new Vector4(BarWidth, BarHeight, 0f, 0f));
        mat.SetFloat("_PixelSize", PixelSize);
        mat.SetFloat("_Margin", Margin);
        mat.SetFloat("_Border", Border);
        EditorUtility.SetDirty(mat);

        Transform t = root.transform.Find("MagmaBar");
        var go = t != null ? t.gameObject : new GameObject("MagmaBar", typeof(RectTransform));
        go.transform.SetParent(root.transform, false);
        go.layer = root.layer;
        var img = go.GetComponent<Image>();
        if (img == null)
            img = go.AddComponent<Image>();
        img.sprite = null;
        img.material = mat;
        img.color = Color.white;
        img.raycastTarget = false;
        var rt = (RectTransform)go.transform;
        // Bottom of the root; the visible crust box sits Margin art px inside the rect.
        rt.anchorMin = new Vector2(0.5f, 0f);
        rt.anchorMax = new Vector2(0.5f, 0f);
        rt.pivot = new Vector2(0.5f, 0f);
        rt.sizeDelta = new Vector2(BarWidth, BarHeight);
        rt.anchoredPosition = new Vector2(0f, -Margin * PixelSize);
        rt.localScale = Vector3.one;

        var name = so.FindProperty("nameLabel").objectReferenceValue as Text;
        if (name != null)
        {
            var nrt = name.rectTransform;
            nrt.sizeDelta = new Vector2(nrt.sizeDelta.x, NameHeight);
            nrt.anchoredPosition = Vector2.zero;
            name.transform.SetAsLastSibling();
        }

        // The wave banner sat right under the old 68 px bar: keep it clear of the taller magma bar.
        var hudRoot = hud.transform.root;
        foreach (var text in hudRoot.GetComponentsInChildren<Text>(true))
        {
            if (text.name != "WaveBanner")
                continue;
            var brt = text.rectTransform;
            brt.anchoredPosition = new Vector2(brt.anchoredPosition.x, rootRt.anchoredPosition.y - RootHeight - 10f);
        }

        so.FindProperty("magmaBar").objectReferenceValue = img;
        so.FindProperty("fill").objectReferenceValue = null;
        so.ApplyModifiedPropertiesWithoutUndo();
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(root.scene);
        Debug.Log("Boss bar built.");
    }
}
