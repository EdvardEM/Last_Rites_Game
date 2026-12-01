using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.Pool;

/// <summary>
/// Spawns on a ring around the player: steady trickle + periodic waves, both growing with run
/// time (DifficultySettings). Types are picked by EnemyData.SpawnWeightAt (boss-gated types only after
/// UnlockBossGatedTypes). Spawned HP / damage
/// scale with run time. One pool per enemy type, alive cap, far enemies jump back to the ring.
/// </summary>
public class EnemySpawner : MonoBehaviour
{
    [SerializeField] private DifficultySettings settings;
    [SerializeField] private EnemyData[] enemyTypes;
    [Tooltip("Pooled but never picked at random: spawned only by code (boss).")]
    [SerializeField] private EnemyData[] specialTypes;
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
    /// <summary>False once spawning stopped (player died).</summary>
    public bool IsSpawning => spawning;
    /// <summary>Scales trickle rate and wave size (0.5 while a boss is alive).</summary>
    public float SpawnRateScale { get; set; } = 1f;
    /// <summary>Run time in minutes (difficulty input).</summary>
    public float Minutes => (game != null ? game.ElapsedTime : Time.timeSinceLevelLoad) / 60f;
    public float SecondsToNextWave => waveTimer;
    /// <summary>Run minute of the first boss kill. Negative = none yet (boss-gated types stay off).</summary>
    public float BossKillMinute { get; private set; } = -1f;

    /// <summary>Called by BossDirector on the first boss kill: boss-gated types (Hellknight) join the mix.</summary>
    public void UnlockBossGatedTypes()
    {
        if (BossKillMinute < 0f)
            BossKillMinute = Minutes;
    }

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
        if (specialTypes != null)
            foreach (var type in specialTypes)
            {
                if (type == null || type.prefab == null || pools.ContainsKey(type))
                    continue;
                pools[type] = CreatePool(type);
            }

        // Prewarm so spawns never Instantiate mid-play. Per type: EnemyData.prewarmCount
        // (0 = full alive cap, for the main swarm type).
        foreach (var pair in pools)
        {
            int count = pair.Key.prewarmCount > 0 ? pair.Key.prewarmCount : settings.maxAliveEnemies;
            PoolUtil.Prewarm(pair.Value, Mathf.Min(count, settings.maxAliveEnemies));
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
        spawnAccumulator += settings.TrickleRate(minutes) * SpawnRateScale * dt;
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
            pendingWaveSpawns += Mathf.CeilToInt(settings.WaveSize(minutes) * SpawnRateScale);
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

    /// <summary>
    /// Spawn one enemy of a given type by code (boss, summons). HP / damage = run multipliers x
    /// the extra multipliers. <paramref name="at"/> null = random point on the spawn ring.
    /// </summary>
    public Enemy SpawnSpecial(EnemyData type, Vector3? at = null, float extraHealth = 1f, float extraDamage = 1f,
                              bool ignoreCap = false)
    {
        if (type == null || !pools.TryGetValue(type, out var pool))
            return null;
        if (!ignoreCap && AliveCount >= settings.maxAliveEnemies)
            return null;

        Vector3 point;
        if (at.HasValue)
        {
            if (!NavMesh.SamplePosition(at.Value, out NavMeshHit hit, NavMeshSampleDistance, NavMesh.AllAreas))
                return null;
            point = hit.position;
        }
        else if (!TryGetSpawnPoint(out point))
        {
            return null;
        }

        Enemy enemy = pool.Get();
        enemy.transform.SetPositionAndRotation(point, Quaternion.identity);
        enemy.gameObject.SetActive(true);
        float minutes = Minutes;
        enemy.Spawn(type, player.transform, this, pool,
                    settings.HealthMultiplier(minutes) * extraHealth, settings.DamageMultiplier(minutes) * extraDamage);
        return enemy;
    }

    /// <summary>
    /// Spawn one enemy for an elite: type picked from <paramref name="candidates"/> by their current
    /// spawn weight (so gated types stay off), ignores the alive cap. Caller makes it elite.
    /// </summary>
    public Enemy SpawnEliteCandidate(EnemyData[] candidates)
    {
        if (candidates == null || candidates.Length == 0)
            return null;
        float minutes = Minutes;
        float total = 0f;
        foreach (EnemyData type in candidates)
            if (type != null && pools.ContainsKey(type))
                total += type.SpawnWeightAt(minutes, BossKillMinute);
        if (total <= 0f)
            return null;
        float roll = Random.value * total;
        foreach (EnemyData type in candidates)
        {
            if (type == null || !pools.ContainsKey(type))
                continue;
            float w = type.SpawnWeightAt(minutes, BossKillMinute);
            if (w <= 0f)
                continue;
            roll -= w;
            if (roll < 0f)
                return SpawnSpecial(type, null, 1f, 1f, ignoreCap: true);
        }
        return null;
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
                total += type.SpawnWeightAt(minutes, BossKillMinute);
        if (total <= 0f)
            return enemyTypes[0];

        float roll = Random.value * total;
        foreach (var type in enemyTypes)
        {
            if (type == null)
                continue;
            float w = type.SpawnWeightAt(minutes, BossKillMinute);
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
