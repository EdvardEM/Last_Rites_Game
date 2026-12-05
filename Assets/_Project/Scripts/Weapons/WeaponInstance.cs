using UnityEngine;

/// <summary>
/// A held weapon: asset reference + rarity + current (upgraded) stats + cooldown timer.
/// </summary>
public class WeaponInstance
{
    public WeaponData Data { get; }
    public Rarity Rarity { get; private set; }
    /// <summary>Level-up upgrades applied so far (HUD "+N").</summary>
    public int UpgradeCount { get; private set; }
    public WeaponStats Stats;
    public float CooldownTimer;

    /// <summary>HP removed from enemies by this weapon this run (overkill not counted). Pause menu.</summary>
    public float TotalDamage { get; private set; }
    /// <summary>Time.time (scaled: pauses and reward screens do not count) when the weapon was picked up.</summary>
    public float AcquiredTime { get; }
    /// <summary>Average damage per second since pickup.</summary>
    public float AverageDps => TotalDamage / Mathf.Max(1f, Time.time - AcquiredTime);

    internal void AddDamage(float amount) => TotalDamage += amount;

    /// <summary>Extra casts per attack (Multicast Madness relic). 0 = normal.</summary>
    public int Multicasts { get; private set; }
    /// <summary>Seconds between an attack and each repeat cast.</summary>
    public float RecastDelay { get; private set; } = 0.15f;
    /// <summary>Damage of each repeat cast as a fraction of the normal attack (0.5 = half).</summary>
    public float RecastDamage { get; private set; } = 1f;
    /// <summary>Repeat casts still to fire for the current attack (PlayerWeapons runs them).</summary>
    public int RecastsPending;
    public float RecastTimer;

    public void AddMulticast(int extraCasts, float recastDelay, float recastDamage)
    {
        Multicasts += Mathf.Max(1, extraCasts);
        RecastDelay = Mathf.Max(0f, recastDelay);
        RecastDamage = Mathf.Max(0f, recastDamage);
    }

    /// <summary>Boss rarity upgrade: new tier, damage x <paramref name="damageScale"/> (new / old tier multiplier).</summary>
    internal void SetRarity(Rarity rarity, float damageScale)
    {
        Rarity = rarity;
        Stats.damage *= damageScale;
    }

    /// <param name="damageMultiplier">Rarity multiplier on base damage (UpgradeSettings.RarityTier).</param>
    public WeaponInstance(WeaponData data, Rarity rarity = Rarity.Common, float damageMultiplier = 1f)
    {
        Data = data;
        Rarity = rarity;
        Stats = data.baseStats;
        Stats.damage *= damageMultiplier;
        CooldownTimer = 0.2f; // short delay before first shot
        AcquiredTime = Time.time;
    }

    /// <summary>False when the stat is capped, so a card for it would do nothing.</summary>
    public bool CanUpgrade(WeaponStat stat, UpgradeSettings caps) => stat switch
    {
        WeaponStat.FireRate => Stats.cooldown > caps.minCooldown,
        WeaponStat.ProjectileCount => Stats.projectileCount < caps.maxProjectileCount,
        _ => true,
    };

    public void ApplyUpgrade(WeaponStat stat, float amount, UpgradeSettings caps)
    {
        UpgradeCount++;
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
            case WeaponStat.Knockback:
                Stats.knockback *= 1f + amount;
                break;
            case WeaponStat.Duration:
                Stats.duration *= 1f + amount;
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
        WeaponStat.Knockback => $"Knockback +{amount * 100f:0}%",
        WeaponStat.Duration => $"Duration +{amount * 100f:0}%",
        _ => stat.ToString(),
    };
}
