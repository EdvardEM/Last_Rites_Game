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

    [Header("AI")]
    [Tooltip("Seconds between path updates. Staggered per enemy.")]
    [Min(0.05f)] public float repathInterval = 0.25f;
}
