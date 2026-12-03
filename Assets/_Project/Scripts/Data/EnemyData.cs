using UnityEngine;

/// <summary>
/// Base stats for one enemy type at minute 0.
/// Runtime HP / damage = base x difficulty multipliers.
/// </summary>
[CreateAssetMenu(fileName = "EnemyData", menuName = "Survivors/Enemy Data")]
public class EnemyData : ScriptableObject
{
    public string displayName = "Imp";
    public Enemy prefab;

    [Header("Stats")]
    [Min(1f)] public float maxHealth = 10f;

    [Tooltip("NavMeshAgent speed in m/s.")]
    [Min(0f)] public float moveSpeed = 3.5f;

    [Tooltip("Damage per hit on contact with the player.")]
    [Min(0f)] public float contactDamage = 5f;

    [Min(0)] public int xpValue = 1;

    [Tooltip("Gold coins dropped on kill (CoinDropper), on top of the XP.")]
    [Min(0)] public int coinValue = 0;

    [Tooltip("0 = full knockback, 1 = immovable (boss, Hellknight).")]
    [Range(0f, 1f)] public float knockbackResist = 0f;

    [Header("Spawning")]
    [Tooltip("Run minute when this type starts spawning (Bloater 1, Caster 2).")]
    [Min(0f)] public float firstAppearMinute = 0f;
    [Tooltip("Relative spawn share over run minutes (x = minutes, y = weight). Blended against other types.")]
    public AnimationCurve spawnWeight = AnimationCurve.Constant(0f, 1f, 1f);

    [Tooltip("Spawns only after the first boss dies (Hellknight). Then spawnWeight x and firstAppearMinute " +
             "count minutes since that kill, not run minutes.")]
    public bool requiresBossKill = false;

    [Tooltip("Pooled instances created at load. 0 = full alive cap (main swarm type).")]
    [Min(0)] public int prewarmCount = 0;

    /// <summary>Weight at this run time. 0 before firstAppearMinute.</summary>
    public float SpawnWeightAt(float minutes) =>
        minutes < firstAppearMinute || spawnWeight == null ? 0f : Mathf.Max(0f, spawnWeight.Evaluate(minutes));

    /// <summary>
    /// Weight with the boss gate applied. <paramref name="bossKillMinute"/> = run minute of the first
    /// boss kill, negative = no kill yet. Gated types read the curve at minutes since that kill.
    /// </summary>
    public float SpawnWeightAt(float minutes, float bossKillMinute)
    {
        if (!requiresBossKill)
            return SpawnWeightAt(minutes);
        return bossKillMinute < 0f ? 0f : SpawnWeightAt(minutes - bossKillMinute);
    }

    [Header("AI")]
    [Tooltip("Seconds between path updates. Staggered per enemy.")]
    [Min(0.05f)] public float repathInterval = 0.25f;
}
