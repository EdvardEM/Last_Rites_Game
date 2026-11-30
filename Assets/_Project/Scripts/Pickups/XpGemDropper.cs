using UnityEngine;
using UnityEngine.Pool;

/// <summary>
/// Drops a pooled XP gem where each enemy dies. Gem value = EnemyData.xpValue.
/// Floor cap: once maxGems lie on the floor, new XP merges into one big gem
/// instead of spawning more (no XP lost, gem count + Update cost stay bounded).
/// </summary>
public class XpGemDropper : MonoBehaviour
{
    [SerializeField] private EnemySpawner spawner;
    [SerializeField] private XpGem gemPrefab;
    [SerializeField] private float dropHeight = 0.35f;
    [Tooltip("Max gems on the floor. Past this, new XP merges into one big gem. All are created at load.")]
    [SerializeField] private int maxGems = 200;

    private ObjectPool<XpGem> pool;
    private Transform poolRoot;
    private XpGem overflowGem;

    private void Awake()
    {
        poolRoot = new GameObject("XpGemPool").transform;
        poolRoot.SetParent(transform, false);
        pool = new ObjectPool<XpGem>(
            createFunc: () =>
            {
                XpGem g = Instantiate(gemPrefab, poolRoot);
                g.gameObject.SetActive(false);
                return g;
            },
            actionOnGet: null, // Drop() places + activates
            actionOnRelease: g => g.gameObject.SetActive(false),
            actionOnDestroy: g => { if (g != null) Destroy(g.gameObject); },
            collectionCheck: false,
            defaultCapacity: maxGems + 1,
            maxSize: maxGems + 1); // +1 = the big overflow gem
        PoolUtil.Prewarm(pool, maxGems + 1);
    }

    private void OnEnable()
    {
        if (spawner != null)
            spawner.EnemyKilled += OnEnemyKilled;
    }

    private void OnDisable()
    {
        if (spawner != null)
            spawner.EnemyKilled -= OnEnemyKilled;
    }

    private void OnEnemyKilled(Enemy enemy)
    {
        int value = enemy.Data != null ? enemy.Data.xpValue : 1;
        if (value <= 0)
            return;

        Vector3 pos = enemy.transform.position;
        pos.y += dropHeight;

        if (pool.CountActive < maxGems)
        {
            pool.Get().Drop(pos, value, pool);
            return;
        }

        // Floor full: add to the big gem. Start a new one if the old one was picked up
        // (or is flying to the player).
        if (!IsOverflowTarget(overflowGem))
        {
            overflowGem = pool.Get();
            overflowGem.Drop(pos, 0, pool);
        }
        overflowGem.Merge(value);
    }

    /// <summary>Magnet pickup: every gem on the floor flies to the player.</summary>
    public int AttractAll(PlayerExperience target)
    {
        int count = 0;
        // Pool items all live under poolRoot (201 max): a plain walk, no allocation.
        for (int i = 0; i < poolRoot.childCount; i++)
        {
            Transform child = poolRoot.GetChild(i);
            if (!child.gameObject.activeSelf || !child.TryGetComponent(out XpGem gem) || gem.IsAttracted)
                continue;
            gem.Attract(target);
            count++;
        }
        return count;
    }

    private static bool IsOverflowTarget(XpGem gem) =>
        gem != null && gem.gameObject.activeSelf && gem.IsMerged && !gem.IsAttracted;
}
