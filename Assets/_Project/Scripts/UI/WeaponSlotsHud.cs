using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// HUD row of the 4 weapon slots under the health bar: iron frame, the weapon's pixel-art icon, an inner glow
/// in the rarity colour, and a small "+2" badge for upgrades. Empty slots show the dark recess only.
/// Refreshes only when PlayerWeapons raises WeaponsChanged (no per-frame strings).
/// </summary>
public class WeaponSlotsHud : MonoBehaviour
{
    [System.Serializable]
    public struct Slot
    {
        [Tooltip("Slot frame image (frame sprite with the dark recess).")]
        public Image frame;
        [Tooltip("Small badge text (upgrade count / level).")]
        public Text label;
        [Tooltip("Item icon inside the frame.")]
        public Image icon;
        [Tooltip("Inner glow ring, tinted with the rarity colour.")]
        public Image glow;
    }

    [SerializeField] private PlayerWeapons weapons;
    [SerializeField] private UpgradeSettings upgradeSettings;
    [SerializeField] private Slot[] slots = new Slot[PlayerWeapons.MaxSlots];
    [Tooltip("Frame tint of an empty slot.")]
    [SerializeField] private Color emptyColor = new(0.55f, 0.55f, 0.55f, 0.85f);
    [Tooltip("Rarity glow strength (alpha).")]
    [Range(0f, 1f)] [SerializeField] private float glowAlpha = 0.85f;

    private void OnEnable()
    {
        if (weapons != null)
            weapons.WeaponsChanged += Refresh;
        Refresh();
    }

    private void OnDisable()
    {
        if (weapons != null)
            weapons.WeaponsChanged -= Refresh;
    }

    private void Refresh()
    {
        if (weapons == null)
            return;

        var held = weapons.Weapons;
        for (int i = 0; i < slots.Length; i++)
        {
            bool filled = i < held.Count;
            Color rarity = filled && upgradeSettings != null ? upgradeSettings.RarityColor(held[i].Rarity) : Color.clear;
            SetSlot(slots[i], filled ? held[i].Data.icon : null, rarity, glowAlpha, emptyColor,
                    filled && held[i].UpgradeCount > 0 ? $"+{held[i].UpgradeCount}" : "");
        }
    }

    /// <summary>Shared by the artifact row: frame tint, icon, rarity glow, badge text.</summary>
    public static void SetSlot(in Slot slot, Sprite icon, Color glowColor, float glowAlpha, Color emptyColor, string badge)
    {
        bool filled = glowColor.a > 0f || icon != null;
        if (slot.frame != null)
            slot.frame.color = filled ? Color.white : emptyColor;
        if (slot.icon != null)
        {
            slot.icon.sprite = icon;
            slot.icon.enabled = icon != null;
        }
        if (slot.glow != null)
        {
            slot.glow.enabled = filled;
            glowColor.a = glowAlpha;
            slot.glow.color = glowColor;
        }
        if (slot.label != null)
            slot.label.text = badge;
    }

    /// <summary>"Crossbow +2". Shared with the Game Over panel.</summary>
    public static string Describe(WeaponInstance weapon) =>
        weapon.UpgradeCount > 0 ? $"{weapon.Data.displayName} +{weapon.UpgradeCount}" : weapon.Data.displayName;
}
