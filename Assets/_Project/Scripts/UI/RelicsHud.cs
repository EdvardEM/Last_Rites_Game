using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Held relics as a row of pixel-art icons at the bottom middle of the screen, in pickup order, no text.
/// The row is a centred HorizontalLayoutGroup: each new relic enables the next icon and the row stays centred.
/// Icons are pre-made children; at load the row clones its last cell until there is one per relic in the pool
/// (never instantiated mid-play), so new relics need no scene rebuild.
/// Rebuilt only when RelicInventory raises Changed.
/// </summary>
public class RelicsHud : MonoBehaviour
{
    [SerializeField] private RelicInventory relics;
    [Tooltip("Pre-made icon images (row children). Enabled in pickup order.")]
    [SerializeField] private Image[] icons = new Image[0];

    private void Awake()
    {
        int needed = relics != null && relics.Settings != null && relics.Settings.relicPool != null
            ? relics.Settings.relicPool.Length : 0;
        if (icons.Length == 0 || icons.Length >= needed || icons[icons.Length - 1] == null)
            return;
        Image template = icons[icons.Length - 1];
        GameObject cell = Holder(template);
        // Path from the cell to its icon, to find the icon in each clone.
        string iconPath = cell == template.gameObject ? null : template.transform.name;
        var grown = new Image[needed];
        System.Array.Copy(icons, grown, icons.Length);
        for (int i = icons.Length; i < needed; i++)
        {
            GameObject copy = Instantiate(cell, cell.transform.parent);
            copy.name = "Relic" + i;
            grown[i] = iconPath == null ? copy.GetComponent<Image>() : copy.transform.Find(iconPath).GetComponent<Image>();
        }
        icons = grown;
    }

    private void OnEnable()
    {
        if (relics != null)
            relics.Changed += Refresh;
        Refresh();
    }

    private void OnDisable()
    {
        if (relics != null)
            relics.Changed -= Refresh;
    }

    private void Refresh()
    {
        int shown = 0;
        if (relics != null)
            foreach (RelicData relic in relics.Owned)
            {
                if (relic == null || relic.icon == null || shown >= icons.Length)
                    continue;
                icons[shown].sprite = relic.icon;
                Holder(icons[shown]).SetActive(true);
                shown++;
            }
        for (int i = shown; i < icons.Length; i++)
            if (icons[i] != null)
                Holder(icons[i]).SetActive(false);
    }

    /// <summary>The row cell of an icon: its parent (cell with the shadow disc) or the icon itself.</summary>
    private GameObject Holder(Image icon) =>
        icon.transform.parent != null && icon.transform.parent != transform ? icon.transform.parent.gameObject : icon.gameObject;
}
