using UnityEngine;
using UnityEngine.Pool;

/// <summary>
/// Scene-wide pool of explosion visuals (prewarmed at load). Pooled prefabs such as enemies
/// cannot reference scene objects, so they reach it through Instance.
/// Never grows mid-play: when every explosion is busy (huge chain reaction), the visual is
/// skipped. Damage is applied by the caller either way.
/// </summary>
public class ExplosionPool : MonoBehaviour
{
    [SerializeField] private ExplosionVfx prefab;
    [Tooltip("Explosions created at load = most that can show at once.")]
    [SerializeField] private int prewarm = 48;

    private ObjectPool<ExplosionVfx> pool;

    /// <summary>Scene instance. Set in Awake, cleared in OnDestroy (domain reload is off).</summary>
    public static ExplosionPool Instance { get; private set; }

    private void Awake()
    {
        Instance = this;
        pool = new ObjectPool<ExplosionVfx>(
            createFunc: () =>
            {
                ExplosionVfx v = Instantiate(prefab, transform);
                v.gameObject.SetActive(false);
                return v;
            },
            actionOnGet: null, // Play() places + activates
            actionOnRelease: v => v.gameObject.SetActive(false),
            actionOnDestroy: v => { if (v != null) Destroy(v.gameObject); },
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

    public void Play(Vector3 position, float radius)
    {
        if (prefab == null || pool.CountInactive == 0)
            return; // all busy: skip the visual rather than Instantiate mid-play
        pool.Get().Play(position, radius, pool);
    }
}
