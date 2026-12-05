using UnityEngine;
using UnityEngine.Pool;

/// <summary>
/// Rolls the rare drops on every enemy death (PickupSettings) and applies them on pickup:
/// magnet = every XP gem, gold coin and heart on the map flies to the player, heart = heal.
/// Hearts cannot be picked up at full health (they stay on the floor).
/// Magnets + hearts vanish after PickupSettings.magnetLifetime / heartLifetime (blinking first); chests stay.
/// Relic chests are not rolled here: EliteDirector calls DropChest when an elite dies.
/// One pool per kind, prewarmed at load; drops past the pool size are skipped.
/// </summary>
public class PickupDropper : MonoBehaviour
{
    [SerializeField] private EnemySpawner spawner;
    [SerializeField] private PickupSettings settings;
    [SerializeField] private Pickup magnetPrefab;
    [SerializeField] private Pickup heartPrefab;
    [SerializeField] private Pickup chestPrefab;
    [Tooltip("Chests that can lie on the floor at once.")]
    [SerializeField] private int maxChests = 6;
    [Tooltip("Opens the relic reel when a chest is picked up.")]
    [SerializeField] private LevelUpController rewards;
    [SerializeField] private XpGemDropper gems;
    [SerializeField] private CoinDropper coins;
    [SerializeField] private PlayerWallet playerWallet;
    [SerializeField] private PlayerHealth playerHealth;
    [SerializeField] private PlayerExperience playerExperience;
    [SerializeField] private PlayerData playerData;
    [SerializeField] private float dropHeight = 0.5f;

    private ObjectPool<Pickup> magnetPool;
    private ObjectPool<Pickup> heartPool;
    private ObjectPool<Pickup> chestPool;
    private Transform poolRoot;

    /// <summary>Fired when a pickup is collected (HUD / SFX hooks).</summary>
    public event System.Action<PickupKind> Collected;

    /// <summary>Most pickups of one kind made at load. Huge maxPerKind values (e.g. 999999999 for "no limit")
    /// would try to allocate and prewarm that many objects, throw, and leave the later pools unbuilt.</summary>
    public const int MaxPoolSize = 64;

    private void Awake()
    {
        poolRoot = new GameObject("PickupPool").transform;
        poolRoot.SetParent(transform, false);
        // Chests first: relic rewards must never depend on the magnet / heart settings.
        chestPool = CreatePool(chestPrefab, maxChests);
        magnetPool = CreatePool(magnetPrefab);
        heartPool = CreatePool(heartPrefab);
    }

    private ObjectPool<Pickup> CreatePool(Pickup prefab, int poolSize = 0)
    {
        if (prefab == null)
            return null;
        int wanted = poolSize > 0 ? poolSize : (settings != null ? settings.maxPerKind : 3);
        int size = Mathf.Clamp(wanted, 1, MaxPoolSize);
        if (wanted > MaxPoolSize)
            Debug.LogWarning($"PickupDropper: {prefab.name} pool capped at {MaxPoolSize} (asked {wanted}).", this);
        var pool = new ObjectPool<Pickup>(
            createFunc: () =>
            {
                Pickup p = Instantiate(prefab, poolRoot);
                p.gameObject.SetActive(false);
                return p;
            },
            actionOnGet: null, // Drop() places + activates
            actionOnRelease: p => p.gameObject.SetActive(false),
            actionOnDestroy: p => { if (p != null) Destroy(p.gameObject); },
            collectionCheck: false,
            defaultCapacity: size,
            maxSize: size);
        PoolUtil.Prewarm(pool, size);
        return pool;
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
        Vector3 pos = enemy.transform.position + Vector3.up * dropHeight;
        bool magnet = Random.value < settings.magnetChance;
        bool heart = Random.value < settings.heartChance;
        if (magnet)
            TryDrop(magnetPool, pos);
        if (heart)
            TryDrop(heartPool, magnet ? pos + Vector3.right * 0.8f : pos);
    }

    /// <summary>Drop one of a kind at a point (also used by tests).</summary>
    public bool Drop(PickupKind kind, Vector3 position) => kind switch
    {
        PickupKind.Magnet => TryDrop(magnetPool, position),
        PickupKind.Chest => TryDrop(chestPool, position),
        _ => TryDrop(heartPool, position),
    };

    /// <summary>Relic chest where an elite died.</summary>
    public bool DropChest(Vector3 position) => TryDrop(chestPool, position);

    private bool TryDrop(ObjectPool<Pickup> pool, Vector3 position)
    {
        if (pool == null || pool.CountInactive == 0 || playerHealth == null)
            return false; // floor full of this kind: skip rather than Instantiate mid-play
        float radius = playerData != null ? playerData.pickupRadius : 2f;
        float lifetime = Lifetime(pool);
        pool.Get().Drop(position, playerHealth.transform, radius, this, pool, lifetime, settings.despawnBlinkTime);
        return true;
    }

    /// <summary>Seconds a pickup of this pool lies on the floor before it vanishes (0 = never; chests never).</summary>
    private float Lifetime(ObjectPool<Pickup> pool)
    {
        if (pool == magnetPool)
            return settings.magnetLifetime;
        if (pool == heartPool)
            return settings.heartLifetime;
        return 0f;
    }

    /// <summary>False while the player cannot use this kind (heart at full health, or dead).</summary>
    internal bool CanCollect(PickupKind kind)
    {
        if (playerHealth == null || playerHealth.IsDead)
            return false;
        return kind != PickupKind.Heart || playerHealth.Current < playerHealth.Max;
    }

    /// <summary>Pull every heart on the floor to the player (magnet). Full health: they stay put.</summary>
    public void AttractAllHearts()
    {
        if (poolRoot == null)
            return;
        for (int i = 0; i < poolRoot.childCount; i++)
        {
            Transform child = poolRoot.GetChild(i);
            if (child.gameObject.activeSelf && child.TryGetComponent(out Pickup p) && p.Kind == PickupKind.Heart)
                p.Attract();
        }
    }

    internal void Collect(Pickup pickup)
    {
        if (playerHealth != null && playerHealth.IsDead)
            return;
        switch (pickup.Kind)
        {
            case PickupKind.Magnet:
                if (gems != null && playerExperience != null)
                    gems.AttractAll(playerExperience);
                if (coins != null && playerWallet != null)
                    coins.AttractAll(playerWallet);
                AttractAllHearts();
                break;
            case PickupKind.Heart:
                if (playerHealth != null)
                    playerHealth.Heal(settings.heartHeal);
                break;
            case PickupKind.Chest:
                if (rewards != null)
                    rewards.ShowRelicChest();
                break;
        }
        Collected?.Invoke(pickup.Kind);
    }
}
