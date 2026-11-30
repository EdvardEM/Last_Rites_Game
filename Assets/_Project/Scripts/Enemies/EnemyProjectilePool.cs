using UnityEngine;
using UnityEngine.Pool;

/// <summary>
/// Scene-wide pool of enemy fireballs (prewarmed at load). Pooled enemies reach it through
/// Instance. Never grows mid-play: Fire returns false when all are busy and the caster skips.
/// </summary>
public class EnemyProjectilePool : MonoBehaviour
{
    [SerializeField] private EnemyProjectile prefab;
    [Tooltip("Fireballs created at load = most that can fly at once.")]
    [SerializeField] private int prewarm = 64;

    private ObjectPool<EnemyProjectile> pool;

    /// <summary>Scene instance. Set in Awake, cleared in OnDestroy (domain reload is off).</summary>
    public static EnemyProjectilePool Instance { get; private set; }

    private void Awake()
    {
        Instance = this;
        pool = new ObjectPool<EnemyProjectile>(
            createFunc: () =>
            {
                EnemyProjectile p = Instantiate(prefab, transform);
                p.gameObject.SetActive(false);
                return p;
            },
            actionOnGet: null, // Launch() places + activates
            actionOnRelease: p => p.gameObject.SetActive(false),
            actionOnDestroy: p => { if (p != null) Destroy(p.gameObject); },
            collectionCheck: false,
            defaultCapacity: prewarm,
            maxSize: prewarm);
        PoolUtil.Prewarm(pool, prewarm);
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    public bool Fire(Vector3 position, Vector3 direction, float speed, float damage, float range, PlayerHealth target)
    {
        if (prefab == null || pool.CountInactive == 0)
            return false;
        pool.Get().Launch(position, direction, speed, damage, range, target, pool);
        return true;
    }
}
