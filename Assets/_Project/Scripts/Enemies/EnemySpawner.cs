using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.Pool;

/// <summary>
/// M2 spawner: steady trickle on a ring around the player, one pool per enemy type,
/// alive cap. M5 replaces the trickle with waves + difficulty curves.
/// </summary>
public class EnemySpawner : MonoBehaviour
{
    [SerializeField] private DifficultySettings settings;
    [SerializeField] private EnemyData[] enemyTypes;
    [SerializeField] private PlayerHealth player;

    [Header("Debug")]
    [SerializeField] private Key debugBurstKey = Key.F3;
    [SerializeField] private int debugBurstCount = 50;

    private const int SpawnPointAttempts = 8;
    private const float NavMeshSampleDistance = 3f;

    private readonly Dictionary<EnemyData, ObjectPool<Enemy>> pools = new();
    private Transform poolRoot;
    private float spawnAccumulator;
    private bool spawning = true;

    /// <summary>Raised when an enemy dies (not when it is recycled). Use for XP drops, kill count.</summary>
    public event System.Action<Enemy> EnemyKilled;

    internal void NotifyKilled(Enemy enemy) => EnemyKilled?.Invoke(enemy);

    public int AliveCount
    {
        get
        {
            int count = 0;
            foreach (var pool in pools.Values)
                count += pool.CountActive;
            return count;
        }
    }

    private void Awake()
    {
        poolRoot = new GameObject("EnemyPool").transform;
        poolRoot.SetParent(transform, false);

        foreach (var type in enemyTypes)
        {
            if (type == null || type.prefab == null || pools.ContainsKey(type))
                continue;
            pools[type] = CreatePool(type);
        }

        // Prewarm so spawns never Instantiate mid-play. Types are picked at random, so each
        // pool gets an even share of the alive cap plus margin.
        if (pools.Count > 0)
        {
            int perType = Mathf.Min(settings.maxAliveEnemies,
                                    Mathf.CeilToInt(settings.maxAliveEnemies * 1.25f / pools.Count));
            foreach (var pool in pools.Values)
                PoolUtil.Prewarm(pool, perType);
        }
    }

    private void OnEnable()
    {
        if (player != null)
            player.Died += StopSpawning;
    }

    private void OnDisable()
    {
        if (player != null)
            player.Died -= StopSpawning;
    }

    private void Update()
    {
        if (!spawning || player == null || enemyTypes.Length == 0)
            return;

        spawnAccumulator += settings.spawnsPerSecond * Time.deltaTime;
        while (spawnAccumulator >= 1f)
        {
            spawnAccumulator -= 1f;
            TrySpawn(RandomType());
        }

        if (Keyboard.current != null && Keyboard.current[debugBurstKey].wasPressedThisFrame)
            SpawnBurst(debugBurstCount);
    }

    /// <summary>Spawn up to <paramref name="count"/> random enemies (respects alive cap).</summary>
    public int SpawnBurst(int count)
    {
        int spawned = 0;
        for (int i = 0; i < count; i++)
            if (TrySpawn(RandomType()) != null)
                spawned++;
        return spawned;
    }

    public void StopSpawning() => spawning = false;

    private Enemy TrySpawn(EnemyData type)
    {
        if (type == null || !pools.TryGetValue(type, out var pool))
            return null;
        if (AliveCount >= settings.maxAliveEnemies)
            return null;
        if (!TryGetSpawnPoint(out Vector3 point))
            return null;

        Enemy enemy = pool.Get();
        enemy.transform.SetPositionAndRotation(point, Quaternion.identity);
        enemy.gameObject.SetActive(true);
        enemy.Spawn(type, player.transform, this, pool);
        return enemy;
    }

    private bool TryGetSpawnPoint(out Vector3 point)
    {
        Vector3 center = player.transform.position;
        for (int i = 0; i < SpawnPointAttempts; i++)
        {
            Vector2 dir = Random.insideUnitCircle.normalized;
            if (dir == Vector2.zero)
                dir = Vector2.right;
            float radius = Random.Range(settings.spawnRadiusMin, settings.spawnRadiusMax);
            Vector3 candidate = center + new Vector3(dir.x, 0f, dir.y) * radius;

            if (NavMesh.SamplePosition(candidate, out NavMeshHit hit, NavMeshSampleDistance, NavMesh.AllAreas))
            {
                point = hit.position;
                return true;
            }
        }
        point = default;
        return false;
    }

    private EnemyData RandomType() => enemyTypes[Random.Range(0, enemyTypes.Length)];

    private ObjectPool<Enemy> CreatePool(EnemyData type)
    {
        return new ObjectPool<Enemy>(
            createFunc: () =>
            {
                Enemy e = Instantiate(type.prefab, poolRoot);
                e.name = type.displayName;
                e.gameObject.SetActive(false);
                return e;
            },
            actionOnGet: null, // spawner positions, then activates
            actionOnRelease: e => e.gameObject.SetActive(false),
            actionOnDestroy: e => { if (e != null) Destroy(e.gameObject); },
            collectionCheck: false,
            defaultCapacity: 64,
            maxSize: Mathf.Max(64, settings.maxAliveEnemies));
    }
}
