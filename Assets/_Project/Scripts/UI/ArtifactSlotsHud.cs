using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// HUD row of the 4 artifact slots, right under the weapon slots (Megabonk-style grid). Same look as
/// WeaponSlotsHud: frame tinted in the artifact colour, label "Ruin  Lv 3" ("Ruin  MAX" at max level).
/// Refreshes only when ArtifactInventory raises Changed (no per-frame strings).
/// </summary>
public class ArtifactSlotsHud : MonoBehaviour
{
    [SerializeField] private ArtifactInventory artifacts;
    [SerializeField] private WeaponSlotsHud.Slot[] slots = new WeaponSlotsHud.Slot[4];
    [SerializeField] private Color emptyColor = new(0.25f, 0.25f, 0.25f, 0.6f);
    [SerializeField] private string emptyText = "Empty";
    [Tooltip("Frame colour once an artifact reaches its max level.")]
    [SerializeField] private Color maxedColor = new(1f, 0.82f, 0.35f);

    private void OnEnable()
    {
        if (artifacts != null)
            artifacts.Changed += Refresh;
        Refresh();
    }

    private void OnDisable()
    {
        if (artifacts != null)
            artifacts.Changed -= Refresh;
    }

    private void Refresh()
    {
        if (artifacts == null)
            return;

        var held = artifacts.Owned;
        for (int i = 0; i < slots.Length; i++)
        {
            bool filled = i < held.Count;
            bool maxed = filled && held[i].level >= held[i].data.MaxLevel;
            if (slots[i].frame != null)
                slots[i].frame.color = !filled ? emptyColor : maxed ? maxedColor : artifacts.CardColor;
            if (slots[i].label != null)
                slots[i].label.text = filled ? Describe(held[i]) : emptyText;
        }
    }

    /// <summary>"Ruin  Lv 3", or "Ruin  MAX".</summary>
    public static string Describe(in ArtifactInventory.Held artifact) =>
        artifact.level >= artifact.data.MaxLevel
            ? $"{artifact.data.ShortName}  MAX"
            : $"{artifact.data.ShortName}  Lv {artifact.level}";
}
