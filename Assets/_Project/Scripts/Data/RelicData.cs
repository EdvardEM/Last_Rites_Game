using UnityEngine;

public enum RelicKind
{
    /// <summary>Player picks a weapon; it casts its attack again (extraCasts times, recastDamage x damage) after recastDelay.</summary>
    MulticastMadness,
    /// <summary>+damagePerStep total weapon damage per killsPerStep kills after pickup, up to maxDamageBonus.</summary>
    GrimoireOfForbiddenKnowledge,
    /// <summary>+xpBonus experience from every gem.</summary>
    UnlimitedPotential,
    /// <summary>+extraProjectiles projectiles per volley on every weapon.</summary>
    EnhancedWeaponry,
    /// <summary>+moveSpeedBonus movement speed.</summary>
    BootsOfSwiftness,
    /// <summary>Each weapon hit has markChance to make the hit enemy explode (Mark of the Abyss).</summary>
    MarkOfTheAbyss,
    /// <summary>Higher rarity tiers weigh more on level-up cards (rarityLuck).</summary>
    LuckyDevil,
    /// <summary>Regenerates regenPerSecond HP every second (user 2026-12-06).</summary>
    VitalitysEmbrace,
    /// <summary>+goldBonus coins from every coin picked up (user 2026-12-06).</summary>
    GildedFortune,
}

/// <summary>
/// One relic (passive item). Dropped by elite enemies in a chest; the chest screen spins a reel
/// and lands on one. Any number of relics, but each relic only once per run. Effects live in RelicInventory
/// (and PlayerWeapons for multicast); tuning numbers live here.
/// </summary>
[CreateAssetMenu(fileName = "Relic", menuName = "Survivors/Relic")]
public class RelicData : ScriptableObject
{
    public string displayName = "Relic";
    [Tooltip("128 x 128 pixel-art icon (HUD slot, level-up card, relic reel). Baked by Tools/Survivors/Bake Item Icons.")]
    public Sprite icon;
    [TextArea] public string description;
    public RelicKind kind;
    [Tooltip("Colour of the reel fluid + text (UpgradeSettings rarity colours).")]
    public Rarity rarity = Rarity.Epic;

    [Header("Multicast Madness")]
    [Min(1)] public int extraCasts = 1;
    [Tooltip("Seconds between the cast and each repeat.")]
    [Min(0f)] public float recastDelay = 0.15f;
    [Tooltip("Damage of each repeat as a fraction of the normal attack (0.5 = 50%).")]
    [Range(0f, 1f)] public float recastDamage = 0.5f;

    [Header("Grimoire of Forbidden Knowledge")]
    [Min(1)] public int killsPerStep = 100;
    [Tooltip("Damage bonus per step (0.05 = +5%).")]
    [Min(0f)] public float damagePerStep = 0.05f;
    [Tooltip("Highest total bonus (0.25 = +25%).")]
    [Min(0f)] public float maxDamageBonus = 0.25f;

    [Header("Unlimited Potential")]
    [Tooltip("Extra experience (0.1 = +10%).")]
    [Min(0f)] public float xpBonus = 0.1f;

    [Header("Enhanced Weaponry")]
    [Min(0)] public int extraProjectiles = 1;

    [Header("Boots of Swiftness")]
    [Tooltip("Extra movement speed (0.25 = +25%).")]
    [Min(0f)] public float moveSpeedBonus = 0.25f;

    [Header("Mark of the Abyss")]
    [Tooltip("Chance per weapon hit that the hit enemy explodes (0.05 = 5%). User 2026-12-06, was a 5 s timer.")]
    [Range(0f, 1f)] public float markChance = 0.05f;
    [Min(0.5f)] public float markExplosionRadius = 4f;
    [Tooltip("Blast damage = exploding enemy max HP x this (x global damage multiplier). Bosses + elites use the minimum only.")]
    [Min(0f)] public float markExplosionHealthFraction = 0.6f;
    [Tooltip("Blast damage never below this.")]
    [Min(0f)] public float markExplosionMinDamage = 40f;
    [Min(0f)] public float markExplosionKnockback = 6f;

    [Header("Lucky Devil")]
    [Tooltip("Rarity tier i weight x (1 + rarityLuck x i): 0.35 turns 57/28/10/5 into about 47/31/14/8.")]
    [Min(0f)] public float rarityLuck = 0.35f;

    [Header("Vitality's Embrace")]
    [Tooltip("HP regenerated per second (applied in short ticks).")]
    [Min(0f)] public float regenPerSecond = 0.5f;

    [Header("Gilded Fortune")]
    [Tooltip("Extra gold from coins (0.25 = +25%). Fractions carry over to the next coin.")]
    [Min(0f)] public float goldBonus = 0.25f;
}
