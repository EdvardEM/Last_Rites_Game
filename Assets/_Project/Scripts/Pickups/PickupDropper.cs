using UnityEngine;
using UnityEngine.Pool;

/// <summary>
/// Rolls the rare drops on every enemy death (PickupSettings) and applies them on pickup:
/// magnet = every XP gem and every heart on the map flies to the player, heart = heal.
/// Hearts cannot be picked up at full health (they stay on the floor).
/// One pool per kind, prewarmed at load; drops past the pool size are skipped.
/// </summary>
public class PickupDropper : MonoBehaviour
{
    [SerializeField] private EnemySpawner spawner;
    [SerializeField] private PickupSettings settings;
    [SerializeField] private Pickup magnetPrefab;
    [SerializeField] private Pickup heartPrefab;
    [SerializeField] private XpGemDropper gems;
    [SerializeField] private PlayerHealth playerHealth;
    [SerializeField] private PlayerExperience playerExperience;
    [SerializeField] private PlayerData playerData;
    [SerializeField] private float dropHeight = 0.5f;

    private ObjectPool<Pickup> magnetPool;
    private ObjectPool<Pickup> heartPool;
    private Transform poolRoot;

    /// <summary>Fired when a pickup is collected (HUD / SFX hooks).</summary>
    public event System.Action<PickupKind> Collected;

    private void Awake()
    {
        poolRoot = new GameObject("PickupPool").transform;
        poolRoot.SetParent(transform, false);
        magnetPool = CreatePool(magnetPrefab);
        heartPool = CreatePool(heartPrefab);
    }

    private ObjectPool<Pickup> CreatePool(Pickup prefab)
    {
        if (prefab == null)
            return null;
        int size = Mathf.Max(1, settings.maxPerKind);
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
    public bool Drop(PickupKind kind, Vector3 position) =>
        TryDrop(kind == PickupKind.Magnet ? magnetPool : heartPool, position);

    private bool TryDrop(ObjectPool<Pickup> pool, Vector3 position)
    {
        if (pool == null || pool.CountInactive == 0 || playerHealth == null)
            return false; // floor full of this kind: skip rather than Instantiate mid-play
        float radius = playerData != null ? playerData.pickupRadius : 2f;
        pool.Get().Drop(position, playerHealth.transform, radius, this, pool);
        return true;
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
                AttractAllHearts();
                break;
            case PickupKind.Heart:
                if (playerHealth != null)
                    playerHealth.Heal(settings.heartHeal);
                break;
        }
        Collected?.Invoke(pickup.Kind);
    }
}
