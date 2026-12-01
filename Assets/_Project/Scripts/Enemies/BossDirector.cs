using UnityEngine;

/// <summary>
/// Schedules The Archfiend (Enemies.md 4.4): one every bossInterval seconds of run time,
/// warning warningLead seconds before. Never two at once: if a boss is still alive at the next
/// mark, the next one comes requeueDelay seconds after it dies. Appearance n gets
/// HP x healthGrowth^(n-1) and damage x damageGrowth^(n-1) on top of the run multipliers.
/// Regular spawns run at spawnRateWhileBoss while a boss lives. A kill opens the boss reward.
/// </summary>
public class BossDirector : MonoBehaviour
{
    [SerializeField] private GameManager game;
    [SerializeField] private EnemySpawner spawner;
    [SerializeField] private EnemyData bossData;
    [SerializeField] private LevelUpController rewards;

    [Header("Schedule (s)")]
    [SerializeField] private float bossInterval = 300f;
    [SerializeField] private float warningLead = 10f;
    [SerializeField] private float requeueDelay = 30f;

    [Header("Scaling per appearance")]
    [SerializeField] private float healthGrowth = 1.5f;
    [SerializeField] private float damageGrowth = 1.25f;
    [Range(0f, 1f)] [SerializeField] private float spawnRateWhileBoss = 0.5f;

    private float nextBossTime;
    private bool warned;

    /// <summary>Arg = appearance number of the coming boss.</summary>
    public event System.Action<int> BossWarning;
    public event System.Action<ArchfiendEnemy> BossSpawned;
    /// <summary>Arg = appearance number of the boss that died.</summary>
    public event System.Action<int> BossDefeated;

    public ArchfiendEnemy CurrentBoss { get; private set; }
    /// <summary>Bosses spawned so far.</summary>
    public int Appearances { get; private set; }
    public int Defeated { get; private set; }
    /// <summary>Hellknights unlock after this.</summary>
    public bool FirstBossKilled => Defeated > 0;
    public float NextBossTime => nextBossTime;

    private void Awake()
    {
        nextBossTime = bossInterval;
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

    private void Update()
    {
        if (game == null || game.IsGameOver || spawner == null || bossData == null)
            return;

        if (CurrentBoss != null)
        {
            // Safety: boss left play without a kill (should not happen).
            if (!CurrentBoss.IsAlive)
                ClearBoss();
            return;
        }

        float t = game.ElapsedTime;
        if (!warned && t >= nextBossTime - warningLead)
        {
            warned = true;
            BossWarning?.Invoke(Appearances + 1);
        }
        if (t >= nextBossTime)
            SpawnBoss();
    }

    private void SpawnBoss()
    {
        int n = Appearances + 1;
        var boss = spawner.SpawnSpecial(bossData, null,
                                        Mathf.Pow(healthGrowth, n - 1), Mathf.Pow(damageGrowth, n - 1),
                                        ignoreCap: true) as ArchfiendEnemy;
        if (boss == null)
            return; // no spawn point this frame, try again next frame

        Appearances = n;
        boss.SetAppearance(n);
        CurrentBoss = boss;
        warned = false;
        spawner.SpawnRateScale = spawnRateWhileBoss;
        // Next regular mark after now.
        nextBossTime = (Mathf.Floor(game.ElapsedTime / bossInterval) + 1f) * bossInterval;
        BossSpawned?.Invoke(boss);
    }

    private void OnEnemyKilled(Enemy enemy)
    {
        if (CurrentBoss == null || enemy != CurrentBoss)
            return;

        int n = CurrentBoss.Appearance;
        Defeated++;
        ClearBoss();
        if (Defeated == 1)
            spawner.UnlockBossGatedTypes(); // Hellknights join the waves

        // Queue rule: the mark passed while this boss lived -> next one 30 s after the kill.
        float t = game.ElapsedTime;
        if (t >= nextBossTime - warningLead)
        {
            nextBossTime = t + requeueDelay;
            warned = false;
        }

        BossDefeated?.Invoke(n);
        if (rewards != null)
            rewards.ShowBossReward(n);
    }

    private void ClearBoss()
    {
        CurrentBoss = null;
        spawner.SpawnRateScale = 1f;
    }

    /// <summary>Debug / test: bring the next boss now.</summary>
    public void DebugSpawnNow()
    {
        if (CurrentBoss != null || game == null)
            return;
        nextBossTime = game.ElapsedTime;
        warned = true;
    }
}
