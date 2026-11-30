using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// HUD row of the 3 weapon slots: name + upgrade count, frame tinted by rarity.
/// Refreshes only when PlayerWeapons raises WeaponsChanged (no per-frame strings).
/// </summary>
public class WeaponSlotsHud : MonoBehaviour
{
    [System.Serializable]
    public struct Slot
    {
        public Image frame;
        public Text label;
    }

    [SerializeField] private PlayerWeapons weapons;
    [SerializeField] private UpgradeSettings upgradeSettings;
    [SerializeField] private Slot[] slots = new Slot[PlayerWeapons.MaxSlots];
    [SerializeField] private Color emptyColor = new(0.25f, 0.25f, 0.25f, 0.6f);
    [SerializeField] private string emptyText = "Empty";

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
            if (slots[i].frame != null)
                slots[i].frame.color = filled && upgradeSettings != null
                    ? upgradeSettings.RarityColor(held[i].Rarity)
                    : emptyColor;
            if (slots[i].label != null)
                slots[i].label.text = filled ? Describe(held[i]) : emptyText;
        }
    }

    /// <summary>"Crossbow +2". Shared with the Game Over panel.</summary>
    public static string Describe(WeaponInstance weapon) =>
        weapon.UpgradeCount > 0 ? $"{weapon.Data.displayName} +{weapon.UpgradeCount}" : weapon.Data.displayName;
}
