using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

/// <summary>
/// Holds up to 3 weapons (slot 0 = Scythe, never replaced) and auto-fires each
/// toward the aim direction. Projectiles are pooled per prefab.
/// </summary>
public class PlayerWeapons : MonoBehaviour
{
    public const int MaxSlots = 3;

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

    public bool AddWeapon(WeaponData data)
    {
        if (weapons.Count >= MaxSlots || data == null)
            return false;
        weapons.Add(new WeaponInstance(data));
        // Build + prewarm the pool now (load, or the level-up pause) instead of on first shot.
        if (data.projectilePrefab != null)
            GetPool(data.projectilePrefab);
        return true;
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f)
            return;

        foreach (WeaponInstance weapon in weapons)
        {
            weapon.CooldownTimer -= dt;
            if (weapon.CooldownTimer > 0f)
                continue;
            weapon.CooldownTimer += weapon.Stats.cooldown;
            Fire(weapon);
        }
    }

    private void Fire(WeaponInstance weapon)
    {
        Projectile prefab = weapon.Data.projectilePrefab;
        if (prefab == null)
            return;

        ObjectPool<Projectile> pool = GetPool(prefab);
        Vector3 origin = transform.position + Vector3.up * fireHeight;
        Vector3 forward = aim != null ? aim.AimDirection : transform.forward;

        int count = Mathf.Max(1, weapon.Stats.projectileCount);
        float spread = weapon.Stats.spreadAngle;
        for (int i = 0; i < count; i++)
        {
            float angle = (i - (count - 1) * 0.5f) * spread;
            Vector3 dir = Quaternion.AngleAxis(angle, Vector3.up) * forward;
            pool.Get().Launch(origin, dir, weapon.Stats, enemyMask, wallMask, pool);
        }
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
