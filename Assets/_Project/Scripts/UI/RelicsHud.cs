using System.Text;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// HUD list of held relics under the weapon slots, in rarity colours:
/// "Grimoire of Forbidden Knowledge +10%", "Multicast Madness: Crossbow".
/// Rebuilt only when relics, a Grimoire tier or the weapons change (no per-frame strings).
/// </summary>
public class RelicsHud : MonoBehaviour
{
    [SerializeField] private RelicInventory relics;
    [SerializeField] private PlayerWeapons weapons;
    [SerializeField] private UpgradeSettings upgradeSettings;
    [SerializeField] private Text label;

    private readonly StringBuilder sb = new();

    private void OnEnable()
    {
        if (relics != null)
            relics.Changed += Refresh;
        if (weapons != null)
            weapons.WeaponsChanged += Refresh;
        Refresh();
    }

    private void OnDisable()
    {
        if (relics != null)
            relics.Changed -= Refresh;
        if (weapons != null)
            weapons.WeaponsChanged -= Refresh;
    }

    private void Refresh()
    {
        if (label == null || relics == null)
            return;
        sb.Clear();
        foreach (RelicData relic in relics.Owned)
        {
            if (relic == null)
                continue;
            if (relic.kind == RelicKind.MulticastMadness)
                continue; // listed per weapon below
            Line(relic);
            if (relic.kind == RelicKind.GrimoireOfForbiddenKnowledge)
                sb.Append($"  +{relics.GrimoireBonus * 100f:0}% damage");
            sb.Append('\n');
        }
        if (weapons != null)
            foreach (WeaponInstance w in weapons.Weapons)
                if (w.Multicasts > 0)
                {
                    RelicData multicast = FindKind(RelicKind.MulticastMadness);
                    if (multicast != null)
                        Line(multicast);
                    else
                        sb.Append("Multicast");
                    sb.Append(": ").Append(w.Data.displayName);
                    if (w.Multicasts > 1)
                        sb.Append(" x").Append(w.Multicasts + 1);
                    sb.Append('\n');
                }
        label.text = sb.ToString();
    }

    private void Line(RelicData relic)
    {
        Color c = upgradeSettings != null ? Color.Lerp(upgradeSettings.RarityColor(relic.rarity), Color.white, 0.25f) : Color.white;
        sb.Append("<color=#").Append(ColorUtility.ToHtmlStringRGB(c)).Append('>').Append(relic.displayName).Append("</color>");
    }

    private RelicData FindKind(RelicKind kind)
    {
        foreach (RelicData r in relics.Owned)
            if (r != null && r.kind == kind)
                return r;
        return null;
    }
}
