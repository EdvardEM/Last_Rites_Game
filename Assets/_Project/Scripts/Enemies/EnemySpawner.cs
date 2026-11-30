using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.Pool;

/// <summary>
/// Spawns on a ring around the player: steady trickle + periodic waves, both growing with run
/// time (DifficultySettings). Types are picked by EnemyData.SpawnWeightAt. Spawned HP / damage
/// scale with run time. One pool per enemy type, alive cap, far enemies jump back to the ring.
/// </summary>
public class EnemySpawner : MonoBehaviour
{
    [SerializeField] private DifficultySettings settings;
    [SerializeField] private EnemyData[] enemyTypes;
    [SerializeField] private PlayerHealth player;
    [Tooltip("Run clock. Difficulty reads GameManager.ElapsedTime.")]
    [SerializeField] private GameManager game;

    [Header("Debug")]
    [SerializeField] private Key debugBurstKey = Key.F3;
    [SerializeField] private int debugBurstCount = 50;

    private const int SpawnPointAttempts = 8;
    private const float NavMeshSampleDistance = 3f;

    private readonly Dictionary<EnemyData, ObjectPool<Enemy>> pools = new();
    private Transform poolRoot;
    private float spawnAccumulator;
    private float waveTimer;
    private int pendingWaveSpawns;
    private bool spawning = true;

    /// <summary>Raised when an enemy dies (not when it is recycled). Use for XP drops, kill count.</summary>
    public event System.Action<Enemy> EnemyKilled;
    /// <summary>Raised when a wave starts. Arg = wave number (1, 2, ...).</summary>
    public event System.Action<int> WaveStarted;

    public int WaveNumber { get; private set; }
    /// <summary>Run time in minutes (difficulty input).</summary>
    public float Minutes => (game != null ? game.ElapsedTime : Time.timeSinceLevelLoad) / 60f;
    public float SecondsToNextWave => waveTimer;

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

        waveTimer = settings.WaveInterval(0f);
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

        float dt = Time.deltaTime;
        float minutes = Minutes;

        // Trickle. At the alive cap the spawn is skipped, not queued.
        spawnAccumulator += settings.TrickleRate(minutes) * dt;
        while (spawnAccumulator >= 1f)
        {
            spawnAccumulator -= 1f;
            TrySpawn(RandomType(minutes));
        }

        // Waves.
        waveTimer -= dt;
        if (waveTimer <= 0f)
        {
            waveTimer += settings.WaveInterval(minutes);
            WaveNumber++;
            pendingWaveSpawns += settings.WaveSize(minutes);
            WaveStarted?.Invoke(WaveNumber);
        }

        // Spread a wave over several frames.
        if (pendingWaveSpawns > 0)
        {
            int batch = Mathf.Min(pendingWaveSpawns, settings.waveSpawnsPerFrame);
            pendingWaveSpawns -= batch;
            for (int i = 0; i < batch; i++)
                TrySpawn(RandomType(minutes));
        }

        if (Keyboard.current != null && Keyboard.current[debugBurstKey].wasPressedThisFrame)
            SpawnBurst(debugBurstCount);
    }

    /// <summary>Spawn up to <paramref name="count"/> random enemies (respects alive cap).</summary>
    public int SpawnBurst(int count)
    {
        int spawned = 0;
        for (int i = 0; i < count; i++)
            if (TrySpawn(RandomType(Minutes)) != null)
                spawned++;
        return spawned;
    }

    public void StopSpawning() => spawning = false;

    /// <summary>Debug / test: start the next wave now.</summary>
    public void DebugStartWave() => waveTimer = 0f;

    /// <summary>
    /// Called by an enemy that strayed past recycleDistance: move it back onto the spawn ring
    /// (keeps its HP). Survivors-like standard trick so slow walkers never fall out of play.
    /// </summary>
    internal void Recycle(Enemy enemy)
    {
        if (TryGetSpawnPoint(out Vector3 point))
            enemy.Relocate(point);
    }

    internal float RecycleDistanceSqr => settings.recycleDistance * settings.recycleDistance;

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
        float minutes = Minutes;
        enemy.Spawn(type, player.transform, this, pool,
                    settings.HealthMultiplier(minutes), settings.DamageMultiplier(minutes));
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

    /// <summary>Weighted pick by EnemyData.SpawnWeightAt. Falls back to the first type.</summary>
    private EnemyData RandomType(float minutes)
    {
        float total = 0f;
        foreach (var type in enemyTypes)
            if (type != null)
                total += type.SpawnWeightAt(minutes);
        if (total <= 0f)
            return enemyTypes[0];

        float roll = Random.value * total;
        foreach (var type in enemyTypes)
        {
            if (type == null)
                continue;
            float w = type.SpawnWeightAt(minutes);
            if (w <= 0f)
                continue;
            roll -= w;
            if (roll < 0f)
                return type;
        }
        return enemyTypes[0];
    }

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
