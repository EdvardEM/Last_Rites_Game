using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// HUD row of the 4 artifact slots, right under the weapon slots (Megabonk-style grid). Bone-stone frame, the
/// artifact's pixel-art icon, inner glow in the artifact colour (gold once maxed), badge "Lv 3" / "MAX".
/// Refreshes only when ArtifactInventory raises Changed (no per-frame strings).
/// </summary>
public class ArtifactSlotsHud : MonoBehaviour
{
    [SerializeField] private ArtifactInventory artifacts;
    [SerializeField] private WeaponSlotsHud.Slot[] slots = new WeaponSlotsHud.Slot[4];
    [Tooltip("Frame tint of an empty slot.")]
    [SerializeField] private Color emptyColor = new(0.55f, 0.55f, 0.55f, 0.85f);
    [Tooltip("Glow colour once an artifact reaches its max level.")]
    [SerializeField] private Color maxedColor = new(1f, 0.82f, 0.35f);
    [Range(0f, 1f)] [SerializeField] private float glowAlpha = 0.85f;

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
            Color glow = !filled ? Color.clear : maxed ? maxedColor : artifacts.CardColor;
            string badge = !filled ? "" : maxed ? "MAX" : $"Lv {held[i].level}";
            WeaponSlotsHud.SetSlot(slots[i], filled ? held[i].data.icon : null, glow, glowAlpha, emptyColor, badge);
        }
    }

    /// <summary>"Ruin  Lv 3", or "Ruin  MAX".</summary>
    public static string Describe(in ArtifactInventory.Held artifact) =>
        artifact.level >= artifact.data.MaxLevel
            ? $"{artifact.data.ShortName}  MAX"
            : $"{artifact.data.ShortName}  Lv {artifact.level}";
}
