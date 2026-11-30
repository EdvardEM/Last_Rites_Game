using UnityEngine;

/// <summary>
/// A held weapon: asset reference + current (upgraded) stats + cooldown timer.
/// </summary>
public class WeaponInstance
{
    public WeaponData Data { get; }
    public WeaponStats Stats;
    public float CooldownTimer;

    public WeaponInstance(WeaponData data)
    {
        Data = data;
        Stats = data.baseStats;
        CooldownTimer = 0.2f; // short delay before first shot
    }

    public void ApplyUpgrade(WeaponStat stat, float amount, UpgradeSettings caps)
    {
        switch (stat)
        {
            case WeaponStat.Damage:
                Stats.damage *= 1f + amount;
                break;
            case WeaponStat.FireRate:
                Stats.cooldown = Mathf.Max(caps.minCooldown, Stats.cooldown * (1f - amount));
                break;
            case WeaponStat.ProjectileSpeed:
                Stats.projectileSpeed *= 1f + amount;
                break;
            case WeaponStat.Size:
                Stats.size *= 1f + amount;
                break;
            case WeaponStat.Pierce:
                Stats.pierce += Mathf.RoundToInt(amount);
                break;
            case WeaponStat.ProjectileCount:
                Stats.projectileCount = Mathf.Min(caps.maxProjectileCount, Stats.projectileCount + Mathf.RoundToInt(amount));
                break;
        }
    }

    /// <summary>Short player-facing text, e.g. "Damage +10%".</summary>
    public static string Describe(WeaponStat stat, float amount) => stat switch
    {
        WeaponStat.Damage => $"Damage +{amount * 100f:0}%",
        WeaponStat.FireRate => $"Fire rate +{amount * 100f:0}%",
        WeaponStat.ProjectileSpeed => $"Speed +{amount * 100f:0}%",
        WeaponStat.Size => $"Size +{amount * 100f:0}%",
        WeaponStat.Pierce => $"Pierce +{Mathf.RoundToInt(amount)}",
        WeaponStat.ProjectileCount => $"Projectiles +{Mathf.RoundToInt(amount)}",
        _ => stat.ToString(),
    };
}
