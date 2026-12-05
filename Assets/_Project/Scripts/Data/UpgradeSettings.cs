using System;
using UnityEngine;

public enum Rarity
{
    Common,
    Rare,
    Epic,
    Legendary,
}

/// <summary>
/// Level-up rules: weapon pool, rarity tiers (Weapons.md 3), upgrade sizes per stat and
/// rarity + global caps (Weapons.md 4.1).
/// </summary>
[CreateAssetMenu(fileName = "UpgradeSettings", menuName = "Survivors/Upgrade Settings")]
public class UpgradeSettings : ScriptableObject
{
    [Serializable]
    public struct StatUpgrade
    {
        public WeaponStat stat;
        [Tooltip("Percent as 0.1 = +10%. Pierce / ProjectileCount = flat amount. 0 = not offered at this rarity.")]
        public float common, rare, epic, legendary;

        public float Amount(Rarity rarity) => rarity switch
        {
            Rarity.Common => common,
            Rarity.Rare => rare,
            Rarity.Epic => epic,
            _ => legendary,
        };
    }

    [Serializable]
    public struct RarityTier
    {
        public Rarity rarity;
        public Color color;
        [Tooltip("Relative chance on level-up cards (weights sum 100 = percent). 0 = never rolled on level-up.")]
        [Min(0f)] public float weight;
        [Tooltip("Multiplies a new weapon's base damage at this rarity.")]
        [Min(0f)] public float weaponDamageMultiplier;
    }

    [Header("New weapons")]
    [Tooltip("Weapons level-up cards may offer. Scythe is not in here (starting weapon).")]
    public WeaponData[] weaponPool = Array.Empty<WeaponData>();
    [Tooltip("New-weapon cards per offer while a slot is free. Rest = upgrades.")]
    [Range(0, 3)] public int newWeaponCards = 2;

    [Header("Rarity")]
    public RarityTier[] rarityTiers =
    {
        new() { rarity = Rarity.Common,    color = new Color(0.62f, 0.62f, 0.62f), weight = 60f, weaponDamageMultiplier = 1.00f },
        new() { rarity = Rarity.Rare,      color = new Color(0.30f, 0.55f, 1.00f), weight = 28f, weaponDamageMultiplier = 1.25f },
        new() { rarity = Rarity.Epic,      color = new Color(0.70f, 0.35f, 1.00f), weight = 10f, weaponDamageMultiplier = 1.50f },
        new() { rarity = Rarity.Legendary, color = new Color(1.00f, 0.78f, 0.20f), weight = 0f,  weaponDamageMultiplier = 2.00f },
    };

    [Header("Upgrades")]
    public StatUpgrade[] upgrades =
    {
        new() { stat = WeaponStat.Damage,          common = 0.10f, rare = 0.20f, epic = 0.35f, legendary = 0.60f },
        new() { stat = WeaponStat.FireRate,        common = 0.05f, rare = 0.10f, epic = 0.15f, legendary = 0.25f },
        new() { stat = WeaponStat.ProjectileSpeed, common = 0.10f, rare = 0.20f, epic = 0.30f, legendary = 0.50f },
        new() { stat = WeaponStat.Size,            common = 0.10f, rare = 0.15f, epic = 0.25f, legendary = 0.40f },
        new() { stat = WeaponStat.Pierce,          common = 0f,    rare = 1f,    epic = 1f,    legendary = 2f },
        new() { stat = WeaponStat.ProjectileCount, common = 0f,    rare = 0f,    epic = 1f,    legendary = 2f },
        new() { stat = WeaponStat.Knockback,       common = 0.15f, rare = 0.25f, epic = 0.40f, legendary = 0.60f },
        new() { stat = WeaponStat.Duration,        common = 0.10f, rare = 0.15f, epic = 0.25f, legendary = 0.40f },
    };

    [Header("Caps")]
    [Min(0.01f)] public float minCooldown = 0.15f;
    [Min(1)] public int maxProjectileCount = 12;

    public RarityTier Tier(Rarity rarity)
    {
        foreach (var t in rarityTiers)
            if (t.rarity == rarity)
                return t;
        return new RarityTier { rarity = rarity, color = Color.white, weight = 0f, weaponDamageMultiplier = 1f };
    }

    public Color RarityColor(Rarity rarity) => Tier(rarity).color;

    private static float LuckyWeight(RarityTier tier, float luck) =>
        Mathf.Max(0f, tier.weight) * (1f + Mathf.Max(0f, luck) * (int)tier.rarity);

    /// <summary>Weighted random rarity for a level-up card.</summary>
    /// <param name="luck">Lucky Devil: tier weight x (1 + luck x tier index). 0 = normal odds.</param>
    public Rarity RollRarity(float luck = 0f)
    {
        float total = 0f;
        foreach (var t in rarityTiers)
            total += LuckyWeight(t, luck);
        if (total <= 0f)
            return Rarity.Common;

        float roll = UnityEngine.Random.value * total;
        foreach (var t in rarityTiers)
        {
            float w = LuckyWeight(t, luck);
            roll -= w;
            if (roll < 0f && w > 0f)
                return t.rarity;
        }
        return Rarity.Common;
    }

    public float Amount(WeaponStat stat, Rarity rarity)
    {
        foreach (var u in upgrades)
            if (u.stat == stat)
                return u.Amount(rarity);
        return 0f;
    }
}
