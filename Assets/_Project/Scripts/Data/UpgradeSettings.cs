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
/// Level-up upgrade sizes per stat and rarity + global caps (Weapons.md 4.1).
/// M3 rolls Common only. M4 adds rarity rolls.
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

    public StatUpgrade[] upgrades =
    {
        new() { stat = WeaponStat.Damage,          common = 0.10f, rare = 0.20f, epic = 0.35f, legendary = 0.60f },
        new() { stat = WeaponStat.FireRate,        common = 0.05f, rare = 0.10f, epic = 0.15f, legendary = 0.25f },
        new() { stat = WeaponStat.ProjectileSpeed, common = 0.10f, rare = 0.20f, epic = 0.30f, legendary = 0.50f },
        new() { stat = WeaponStat.Size,            common = 0.10f, rare = 0.15f, epic = 0.25f, legendary = 0.40f },
        new() { stat = WeaponStat.Pierce,          common = 0f,    rare = 1f,    epic = 1f,    legendary = 2f },
        new() { stat = WeaponStat.ProjectileCount, common = 0f,    rare = 0f,    epic = 1f,    legendary = 2f },
    };

    [Header("Caps")]
    [Min(0.01f)] public float minCooldown = 0.15f;
    [Min(1)] public int maxProjectileCount = 12;

    public float Amount(WeaponStat stat, Rarity rarity)
    {
        foreach (var u in upgrades)
            if (u.stat == stat)
                return u.Amount(rarity);
        return 0f;
    }
}
