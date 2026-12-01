using UnityEngine;

public enum RelicKind
{
    /// <summary>Player picks a weapon; it casts its attack again (extraCasts times) after recastDelay.</summary>
    MulticastMadness,
    /// <summary>+damagePerStep total weapon damage per killsPerStep kills after pickup, up to maxDamageBonus.</summary>
    GrimoireOfForbiddenKnowledge,
}

/// <summary>
/// One relic (passive item). Dropped by elite enemies in a chest; the chest screen spins a reel
/// and lands on one. The player may hold any number of relics. Effects live in RelicInventory
/// (and PlayerWeapons for multicast); tuning numbers live here.
/// </summary>
[CreateAssetMenu(fileName = "Relic", menuName = "Survivors/Relic")]
public class RelicData : ScriptableObject
{
    public string displayName = "Relic";
    [TextArea] public string description;
    public RelicKind kind;
    [Tooltip("Colour of the reel fluid + text (UpgradeSettings rarity colours).")]
    public Rarity rarity = Rarity.Epic;
    [Tooltip("Can be found once per run.")]
    public bool unique;

    [Header("Multicast Madness")]
    [Min(1)] public int extraCasts = 1;
    [Tooltip("Seconds between the cast and each repeat.")]
    [Min(0f)] public float recastDelay = 0.15f;

    [Header("Grimoire of Forbidden Knowledge")]
    [Min(1)] public int killsPerStep = 100;
    [Tooltip("Damage bonus per step (0.05 = +5%).")]
    [Min(0f)] public float damagePerStep = 0.05f;
    [Tooltip("Highest total bonus (0.25 = +25%).")]
    [Min(0f)] public float maxDamageBonus = 0.25f;
}
