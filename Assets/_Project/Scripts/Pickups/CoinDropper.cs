using UnityEngine;
using UnityEngine.Pool;

/// <summary>
/// Drops pooled gold coins where each enemy dies, on top of its XP. Coins per kill =
/// EnemyData.coinValue (Imp 1, Bloater 2, Caster 2, Hellknight 5, Archfiend 300). A drop spawns
/// at most maxObjectsPerDrop coin objects and splits the value over them (the boss's 300 = 30
/// coins of 10). Floor cap: past maxCoins, new coins merge into one big coin (nothing is lost).
/// All coin objects are created at load.
/// </summary>
public class CoinDropper : MonoBehaviour
{
    [SerializeField] private EnemySpawner spawner;
    [SerializeField] private Coin coinPrefab;
    [Tooltip("Height of the coin above the floor once it lands.")]
    [SerializeField] private float floorHeight = 0.4f;
    [Tooltip("Height the hop starts from (the enemy's body).")]
    [SerializeField] private float startHeight = 0.9f;
    [Tooltip("Scatter radius for one coin; grows with the number of coins in the drop.")]
    [SerializeField] private float baseScatter = 0.45f;
    [SerializeField] private float scatterPerCoin = 0.12f;
    [SerializeField] private float maxScatter = 3f;
    [Tooltip("Most coin objects one kill spawns. Bigger drops give each object a higher value.")]
    [SerializeField] private int maxObjectsPerDrop = 30;
    [Tooltip("Max coins on the floor. Past this, new coins merge into one big coin.")]
    [SerializeField] private int maxCoins = 150;

    private ObjectPool<Coin> pool;
    private Transform poolRoot;
    private Coin overflowCoin;

    private void Awake()
    {
        poolRoot = new GameObject("CoinPool").transform;
        poolRoot.SetParent(transform, false);
        pool = new ObjectPool<Coin>(
            createFunc: () =>
            {
                Coin c = Instantiate(coinPrefab, poolRoot);
                c.gameObject.SetActive(false);
                return c;
            },
            actionOnGet: null, // Drop() places + activates
            actionOnRelease: c => c.gameObject.SetActive(false),
            actionOnDestroy: c => { if (c != null) Destroy(c.gameObject); },
            collectionCheck: false,
            defaultCapacity: maxCoins + 1,
            maxSize: maxCoins + 1); // +1 = the big overflow coin
        PoolUtil.Prewarm(pool, maxCoins + 1);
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
        int total = enemy.Data != null ? enemy.Data.coinValue : 0;
        if (total <= 0)
            return;

        int objects = Mathf.Min(total, Mathf.Max(1, maxObjectsPerDrop));
        int each = total / objects, extra = total % objects; // first `extra` coins carry one more
        Vector3 center = enemy.transform.position;
        float scatter = Mathf.Min(maxScatter, baseScatter + scatterPerCoin * objects);

        for (int i = 0; i < objects; i++)
        {
            int value = each + (i < extra ? 1 : 0);
            Vector2 offset = objects == 1 ? Random.insideUnitCircle * 0.3f : Random.insideUnitCircle * scatter;
            Vector3 from = new(center.x, center.y + startHeight, center.z);
            Vector3 to = new(center.x + offset.x, center.y + floorHeight, center.z + offset.y);

            if (pool.CountActive < maxCoins)
            {
                pool.Get().Drop(from, to, value, pool);
                continue;
            }

            // Floor full: add to the big coin. Start a new one if the old one was picked up.
            if (!IsOverflowTarget(overflowCoin))
            {
                overflowCoin = pool.Get();
                overflowCoin.Drop(from, to, 0, pool);
            }
            overflowCoin.Merge(value);
        }
    }

    /// <summary>Magnet pickup: every coin on the floor flies to the player.</summary>
    public int AttractAll(PlayerWallet target)
    {
        int count = 0;
        for (int i = 0; i < poolRoot.childCount; i++)
        {
            Transform child = poolRoot.GetChild(i);
            if (!child.gameObject.activeSelf || !child.TryGetComponent(out Coin coin) || coin.IsAttracted)
                continue;
            coin.Attract(target);
            count++;
        }
        return count;
    }

    private static bool IsOverflowTarget(Coin coin) =>
        coin != null && coin.gameObject.activeSelf && coin.IsMerged && !coin.IsAttracted;
}
