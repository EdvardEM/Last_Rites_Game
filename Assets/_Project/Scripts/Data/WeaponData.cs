using System;
using UnityEngine;

public enum WeaponStat
{
    Damage,
    FireRate,
    ProjectileSpeed,
    Size,
    Pierce,
    ProjectileCount,
    /// <summary>Push on hit (percent). Appended: enum values are serialized as ints.</summary>
    Knockback,
    /// <summary>Time the attack stays out (percent, orbiting books).</summary>
    Duration,
}

/// <summary>How PlayerWeapons spawns a volley.</summary>
public enum WeaponFirePattern
{
    /// <summary>Fan of projectiles toward the aim (spreadAngle between them).</summary>
    Aimed,
    /// <summary>Projectiles evenly around the player (orbiting books). Count = projectileCount.</summary>
    Orbit,
    /// <summary>One area around the player per volley (pentagram). Projectile count is ignored.</summary>
    Aura,
}

[Serializable]
public struct WeaponStats
{
    [Tooltip("Damage per hit.")]
    public float damage;
    [Tooltip("m/s.")]
    public float projectileSpeed;
    [Tooltip("Seconds between volleys.")]
    public float cooldown;
    [Tooltip("Projectiles per volley.")]
    public int projectileCount;
    [Tooltip("Degrees between projectiles in a volley.")]
    public float spreadAngle;
    [Tooltip("Enemies passed through before the projectile dies (0 = dies on first hit).")]
    public int pierce;
    [Tooltip("Metres before despawn.")]
    public float range;
    [Tooltip("Projectile scale (hitbox + visual).")]
    public float size;
    [Tooltip("Push on hit (m/s at the start of the push). Enemy slides back knockback x 0.1 m (Enemy.knockbackTime 0.2 s) and staggers.")]
    public float knockback;
    [Tooltip("Seconds the attack stays out before the cooldown starts (orbiting books). 0 = instant.")]
    public float duration;
}

/// <summary>
/// One weapon type. Runtime copies live in WeaponInstance so upgrades never touch the asset.
/// </summary>
[CreateAssetMenu(fileName = "WeaponData", menuName = "Survivors/Weapon Data")]
public class WeaponData : ScriptableObject
{
    public string displayName = "Weapon";
    [Tooltip("128 x 128 pixel-art icon (HUD slot, level-up card, relic reel). Baked by Tools/Survivors/Bake Item Icons.")]
    public Sprite icon;
    [TextArea] public string description;
    [Tooltip("Flight behaviour lives on the prefab: Projectile (straight), HomingProjectile, LobProjectile.")]
    public Projectile projectilePrefab;
    [Tooltip("Aimed = fan toward the cursor. Orbit = evenly around the player. Aura = one area under the player.")]
    public WeaponFirePattern firePattern = WeaponFirePattern.Aimed;

    public WeaponStats baseStats = new()
    {
        damage = 10f,
        projectileSpeed = 12f,
        cooldown = 1f,
        projectileCount = 1,
        spreadAngle = 15f,
        pierce = 0,
        range = 10f,
        size = 1f,
        knockback = 0f,
    };

    [Tooltip("Stats that level-up cards may improve for this weapon.")]
    public WeaponStat[] upgradableStats =
    {
        WeaponStat.Damage, WeaponStat.FireRate, WeaponStat.ProjectileSpeed,
        WeaponStat.Size, WeaponStat.Pierce, WeaponStat.ProjectileCount,
    };
}
