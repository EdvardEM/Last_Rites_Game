using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Held relics as a row of pixel-art icons at the bottom middle of the screen, in pickup order, no text.
/// The row is a centred HorizontalLayoutGroup: each new relic enables the next icon and the row stays centred.
/// Icons are pre-made children (one per relic in the pool, never instantiated mid-play).
/// Rebuilt only when RelicInventory raises Changed.
/// </summary>
public class RelicsHud : MonoBehaviour
{
    [SerializeField] private RelicInventory relics;
    [Tooltip("Pre-made icon images (row children). Enabled in pickup order.")]
    [SerializeField] private Image[] icons = new Image[0];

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
