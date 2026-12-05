using UnityEngine;

public enum ArtifactKind
{
    /// <summary>+amount weapon damage per level (0.03 = +3%).</summary>
    Ruin,
    /// <summary>+amount experience per level.</summary>
    Knowledge,
    /// <summary>+amount weapon size per level.</summary>
    Expansion,
    /// <summary>+amount fire rate per level (cooldowns / (1 + bonus)).</summary>
    Agility,
    /// <summary>+amount max health per level.</summary>
    Vitality,
    /// <summary>+amount projectiles per level on every weapon.</summary>
    Creation,
    /// <summary>+amount weapon damage against bosses and elites per level.</summary>
    Slaying,
    /// <summary>+amount projectile flight speed per level.</summary>
    Haste,
    /// <summary>+amount knockback per level (multiplier: only weapons with knockback, i.e. Pentagram + Grimoire).</summary>
    Force,
    /// <summary>+amount weapon duration per level (orbiting books). Offered new only while a held weapon has a duration.</summary>
    Eternity,
}

/// <summary>
/// One artifact: a player stat boost offered on the 4th level-up card. Picking it the first time = level 1,
/// each later pick = one upgrade, up to maxUpgrades (level 1 + maxUpgrades). Held count is capped by
/// ArtifactSettings.maxHeld. Effects live in ArtifactInventory.
/// </summary>
[CreateAssetMenu(fileName = "Artifact", menuName = "Survivors/Artifact")]
public class ArtifactData : ScriptableObject
{
    public string displayName = "Artifact";
    [Tooltip("128 x 128 pixel-art icon (HUD slot, level-up card, relic reel). Baked by Tools/Survivors/Bake Item Icons.")]
    public Sprite icon;
    public ArtifactKind kind;
    [Tooltip("Stat name on the card + HUD, e.g. \"Damage\".")]
    public string statLabel = "Damage";
    [Tooltip("Bonus per level. Percent kinds: 0.03 = +3%. Creation: projectiles.")]
    [Min(0f)] public float amountPerLevel = 0.03f;
    [Tooltip("Upgrades after the first pick. 5 = max level 6.")]
    [Min(0)] public int maxUpgrades = 5;

    public int MaxLevel => 1 + maxUpgrades;
    /// <summary>Name without "Artifact of " for the small HUD slots ("Ruin").</summary>
    public string ShortName => displayName.StartsWith("Artifact of ") ? displayName.Substring(12) : displayName;
    public bool IsPercent => kind != ArtifactKind.Creation;

    /// <summary>Card / HUD text for the total bonus at <paramref name="level"/>, e.g. "+9%" or "+2".</summary>
    public string BonusText(int level)
    {
        float total = amountPerLevel * level;
        return IsPercent ? $"+{total * 100f:0.#}%" : $"+{Mathf.RoundToInt(total)}";
    }
}
