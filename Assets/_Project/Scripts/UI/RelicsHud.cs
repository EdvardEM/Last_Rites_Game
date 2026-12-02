using System.Text;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// HUD list of held relics under the weapon slots, in rarity colours:
/// "Grimoire of Forbidden Knowledge +10%", "Multicast Madness: Crossbow". Then held artifacts in the
/// artifact colour: "Artifact of Ruin  Lv 3  Damage +9%".
/// Rebuilt only when relics, artifacts, a Grimoire tier or the weapons change (no per-frame strings).
/// </summary>
public class RelicsHud : MonoBehaviour
{
    [SerializeField] private RelicInventory relics;
    [SerializeField] private PlayerWeapons weapons;
    [SerializeField] private UpgradeSettings upgradeSettings;
    [SerializeField] private Text label;
    [SerializeField] private ArtifactInventory artifacts;

    private readonly StringBuilder sb = new();

    private void OnEnable()
    {
        if (relics != null)
            relics.Changed += Refresh;
        if (weapons != null)
            weapons.WeaponsChanged += Refresh;
        if (artifacts != null)
            artifacts.Changed += Refresh;
        Refresh();
    }

    private void OnDisable()
    {
        if (relics != null)
            relics.Changed -= Refresh;
        if (weapons != null)
            weapons.WeaponsChanged -= Refresh;
        if (artifacts != null)
            artifacts.Changed -= Refresh;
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
        if (artifacts != null)
        {
            string hex = ColorUtility.ToHtmlStringRGB(Color.Lerp(artifacts.CardColor, Color.white, 0.25f));
            foreach (ArtifactInventory.Held h in artifacts.Owned)
            {
                sb.Append("<color=#").Append(hex).Append('>').Append(h.data.displayName).Append("</color>");
                sb.Append("  Lv ").Append(h.level);
                if (h.level >= h.data.MaxLevel)
                    sb.Append(" (max)");
                sb.Append("  ").Append(h.data.statLabel).Append(' ').Append(h.data.BonusText(h.level)).Append('\n');
            }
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
