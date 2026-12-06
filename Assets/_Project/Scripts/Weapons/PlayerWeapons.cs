using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

/// <summary>
/// Holds up to 4 weapons (slot 0 = Scythe, never replaced) and auto-fires each
/// toward the aim direction. Projectiles are pooled per prefab.
/// No duplicates: one instance per WeaponData.
/// </summary>
public class PlayerWeapons : MonoBehaviour
{
    public const int MaxSlots = 4;

    [SerializeField] private WeaponData startingWeapon;
    [SerializeField] private PlayerAim aim;
    [SerializeField] private LayerMask enemyMask;
    [SerializeField] private LayerMask wallMask;
    [Tooltip("Projectile spawn height above the player's feet.")]
    [SerializeField] private float fireHeight = 0.8f;
    [Tooltip("Projectiles created up front per weapon, so firing never calls Instantiate.")]
    [SerializeField] private int projectilePrewarm = 32;

    private readonly List<WeaponInstance> weapons = new();
    private readonly Dictionary<Projectile, ObjectPool<Projectile>> pools = new();
    private Transform poolRoot;

    public IReadOnlyList<WeaponInstance> Weapons => weapons;
    public bool HasFreeSlot => weapons.Count < MaxSlots;
    /// <summary>Global damage multiplier on every weapon (relics, e.g. Grimoire). Applied at fire time.</summary>
    public float DamageMultiplier { get; set; } = 1f;
    /// <summary>Extra projectiles per volley on every weapon (Enhanced Weaponry, Artifact of Creation). Beyond the upgrade cap.</summary>
    public int ExtraProjectiles { get; set; }
    /// <summary>Artifact of Ruin: extra weapon damage (0.03 = +3%), stacks with DamageMultiplier.</summary>
    public float ArtifactDamageBonus { get; set; }
    /// <summary>Artifact of Expansion: weapon size multiplier. Applied at fire time.</summary>
    public float SizeMultiplier { get; set; } = 1f;
    /// <summary>Artifact of Agility: fire rate multiplier (cooldowns divided by it).</summary>
    public float FireRateMultiplier { get; set; } = 1f;
    /// <summary>Artifact of Haste: projectile flight speed multiplier. Applied at fire time.</summary>
    public float ProjectileSpeedMultiplier { get; set; } = 1f;
    /// <summary>Artifact of Force: x knockback on every weapon.</summary>
    public float KnockbackMultiplier { get; set; } = 1f;
    /// <summary>Artifact of Eternity: x duration (orbiting books stay out longer).</summary>
    public float DurationMultiplier { get; set; } = 1f;
    /// <summary>Artifact of Slaying: weapon damage multiplier against bosses and elites.</summary>
    public float EliteDamageMultiplier { get; set; } = 1f;

    /// <summary>All global damage bonuses (relics + artifacts) on top of each weapon's own damage.</summary>
    public float TotalDamageMultiplier => DamageMultiplier * (1f + ArtifactDamageBonus);

    /// <summary>Damage factor for a hit on <paramref name="enemy"/> (Slaying vs bosses and elites).</summary>
    public float DamageAgainst(Enemy enemy) =>
        enemy != null && (enemy.IsElite || enemy.IsBoss) ? EliteDamageMultiplier : 1f;

    /// <summary>Weapon cooldown after fire-rate bonuses.</summary>
    public float Cooldown(WeaponInstance weapon) => weapon.Stats.cooldown / Mathf.Max(0.01f, FireRateMultiplier);

    /// <summary>Raised after a weapon is added, replaced or upgraded (HUD refresh).</summary>
    public event Action WeaponsChanged;
    /// <summary>Raised when a weapon fires. Args = slot (0 = Scythe), weapon. Drives the swing animation.</summary>
    public event Action<int, WeaponInstance> WeaponFired;
    /// <summary>A pentagram tick or a grimoire book hurt at least one enemy. Args = weapon, enemies hit. Sound hook.</summary>
    public event Action<WeaponData, int> DamageTick;

    /// <summary>A weapon projectile hurt an enemy (Projectile.Hit). Args = enemy, weapon. Mark of the Abyss rolls on it.</summary>
    public event Action<Enemy, WeaponData> EnemyHit;

    /// <summary>Called by Projectile.Hit after damage landed.</summary>
    public void ReportHit(Enemy enemy, WeaponData source) => EnemyHit?.Invoke(enemy, source);

    /// <summary>Called by aura / orbit projectiles after a tick or touch that hit something.</summary>
    public void ReportDamageTick(WeaponData source, int enemiesHit) => DamageTick?.Invoke(source, enemiesHit);

    /// <summary>Called by projectiles per hit: books the HP removed on the held weapon that fired it (no duplicates held).</summary>
    public void ReportDamage(WeaponData source, float dealt)
    {
        for (int i = 0; i < weapons.Count; i++)
            if (weapons[i].Data == source)
            {
                weapons[i].AddDamage(dealt);
                return;
            }
    }

    private void Awake()
    {
        poolRoot = new GameObject("ProjectilePool").transform;
        if (startingWeapon != null)
            AddWeapon(startingWeapon);
    }

    private void OnDestroy()
    {
        if (poolRoot != null)
            Destroy(poolRoot.gameObject);
    }

    public bool HasWeapon(WeaponData data)
    {
        foreach (WeaponInstance w in weapons)
            if (w.Data == data)
                return true;
        return false;
    }

    /// <param name="damageMultiplier">Rarity multiplier on base damage (UpgradeSettings.Tier).</param>
    public bool AddWeapon(WeaponData data, Rarity rarity = Rarity.Common, float damageMultiplier = 1f)
    {
        if (weapons.Count >= MaxSlots || data == null || HasWeapon(data))
            return false;
        weapons.Add(new WeaponInstance(data, rarity, damageMultiplier));
        PrepareProjectiles(data);
        WeaponsChanged?.Invoke();
        return true;
    }

    /// <summary>
    /// Boss drop: raise the weapon in <paramref name="slot"/> one rarity tier (scythe too). Damage is
    /// rescaled from the old tier multiplier to the new one, upgrades already taken stay.
    /// False when the slot is empty or already Legendary.
    /// </summary>
    public bool UpgradeRarity(int slot, UpgradeSettings tiers)
    {
        if (slot < 0 || slot >= weapons.Count || tiers == null)
            return false;
        WeaponInstance weapon = weapons[slot];
        if (weapon.Rarity >= Rarity.Legendary)
            return false;
        Rarity next = weapon.Rarity + 1;
        float oldMult = Mathf.Max(0.01f, tiers.Tier(weapon.Rarity).weaponDamageMultiplier);
        float newMult = tiers.Tier(next).weaponDamageMultiplier;
        weapon.SetRarity(next, newMult / oldMult);
        WeaponsChanged?.Invoke();
        return true;
    }

    public void ApplyUpgrade(WeaponInstance weapon, WeaponStat stat, float amount, UpgradeSettings caps)
    {
        weapon.ApplyUpgrade(stat, amount, caps);
        WeaponsChanged?.Invoke();
    }

    /// <summary>
    /// Multicast Madness: the weapon in <paramref name="slot"/> repeats each attack.
    /// Repeats deal <paramref name="recastDamage"/> x normal damage.
    /// </summary>
    public bool AddMulticast(int slot, int extraCasts, float recastDelay, float recastDamage)
    {
        if (slot < 0 || slot >= weapons.Count)
            return false;
        weapons[slot].AddMulticast(extraCasts, recastDelay, recastDamage);
        WeaponsChanged?.Invoke();
        return true;
    }

    /// <summary>Build + prewarm the pool now (load, or the level-up pause) instead of on first shot.</summary>
    private void PrepareProjectiles(WeaponData data)
    {
        if (data.projectilePrefab != null)
            GetPool(data.projectilePrefab);
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f)
            return;

        for (int slot = 0; slot < weapons.Count; slot++)
        {
            WeaponInstance weapon = weapons[slot];

            // Multicast repeats of the last attack.
            if (weapon.RecastsPending > 0)
            {
                weapon.RecastTimer -= dt;
                if (weapon.RecastTimer <= 0f)
                {
                    weapon.RecastsPending--;
                    weapon.RecastTimer += RecastDelay(weapon);
                    Fire(weapon, weapon.RecastDamage);
                    WeaponFired?.Invoke(slot, weapon);
                }
            }

            weapon.CooldownTimer -= dt;
            if (weapon.CooldownTimer > 0f)
                continue;
            // Orbiting books: the cooldown starts once they are gone (duration), upgrades only shorten the rest.
            weapon.CooldownTimer += Cooldown(weapon) + Mathf.Max(0f, weapon.Stats.duration * DurationMultiplier);
            Fire(weapon);
            WeaponFired?.Invoke(slot, weapon);
            if (weapon.Multicasts > 0)
            {
                weapon.RecastsPending = weapon.Multicasts;
                weapon.RecastTimer = RecastDelay(weapon);
            }
        }
    }

    /// <summary>Repeats always fit inside one cooldown, so fast weapons never drop a recast.</summary>
    private float RecastDelay(WeaponInstance weapon) =>
        Mathf.Min(weapon.RecastDelay, Cooldown(weapon) / (weapon.Multicasts + 1));

    /// <param name="damageScale">Extra damage factor (multicast repeats fire weaker).</param>
    private void Fire(WeaponInstance weapon, float damageScale = 1f)
    {
        Projectile prefab = weapon.Data.projectilePrefab;
        if (prefab == null)
            return;

        ObjectPool<Projectile> pool = GetPool(prefab);
        Vector3 origin = transform.position + Vector3.up * fireHeight;
        Vector3 forward = aim != null ? aim.AimDirection : transform.forward;
        Vector3 aimPoint = aim != null ? aim.AimPoint : transform.position + forward * 5f;

        WeaponStats stats = weapon.Stats;
        stats.damage *= TotalDamageMultiplier * damageScale;
        stats.size *= SizeMultiplier;
        stats.projectileSpeed *= ProjectileSpeedMultiplier;
        stats.knockback *= KnockbackMultiplier;
        stats.duration *= DurationMultiplier;

        if (weapon.Data.firePattern == WeaponFirePattern.Aura)
        {
            Launch(pool, weapon.Data, transform.position, forward, aimPoint, stats); // one area, count ignored
            return;
        }

        int count = Mathf.Max(1, stats.projectileCount + ExtraProjectiles);
        bool orbit = weapon.Data.firePattern == WeaponFirePattern.Orbit;
        float spread = orbit ? 360f / count : stats.spreadAngle;
        for (int i = 0; i < count; i++)
        {
            float angle = orbit ? i * spread : (i - (count - 1) * 0.5f) * spread;
            Vector3 dir = Quaternion.AngleAxis(angle, Vector3.up) * (orbit ? Vector3.forward : forward);
            Launch(pool, weapon.Data, origin, dir, aimPoint, stats);
        }
    }

    private void Launch(ObjectPool<Projectile> pool, WeaponData source, Vector3 origin, Vector3 dir, Vector3 aimPoint,
                        in WeaponStats stats)
    {
        Projectile p = pool.Get();
        p.Owner = transform;
        p.Source = source;
        p.Launcher = this;
        p.Launch(origin, dir, aimPoint, stats, enemyMask, wallMask, pool);
    }

    private ObjectPool<Projectile> GetPool(Projectile prefab)
    {
        if (pools.TryGetValue(prefab, out var pool))
            return pool;

        pool = new ObjectPool<Projectile>(
            createFunc: () =>
            {
                Projectile p = Instantiate(prefab, poolRoot);
                p.gameObject.SetActive(false);
                return p;
            },
            actionOnGet: null, // Launch() places + activates
            actionOnRelease: p => p.gameObject.SetActive(false),
            actionOnDestroy: p => { if (p != null) Destroy(p.gameObject); },
            collectionCheck: false,
            defaultCapacity: 32,
            maxSize: 512);
        pools[prefab] = pool;
        PoolUtil.Prewarm(pool, Mathf.Min(projectilePrewarm, 512));
        return pool;
    }
}
