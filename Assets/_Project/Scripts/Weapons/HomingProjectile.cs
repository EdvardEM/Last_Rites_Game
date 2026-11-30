using UnityEngine;

/// <summary>
/// Flies toward the aim for a moment, then turns toward the nearest enemy it has not hit yet.
/// Re-picks the target on a timer (cheap overlap query), not every frame.
/// </summary>
public class HomingProjectile : Projectile
{
    [Tooltip("Seconds of straight flight before homing starts.")]
    [SerializeField] private float homingDelay = 0.2f;
    [Tooltip("Search radius for targets (m).")]
    [SerializeField] private float seekRadius = 9f;
    [Tooltip("Max turn speed (degrees per second).")]
    [SerializeField] private float turnRate = 300f;
    [SerializeField] private float retargetInterval = 0.15f;

    private Enemy target;
    private float delayLeft;
    private float retargetTimer;

    protected override void OnLaunch(Vector3 position, Vector3 aimPoint, in WeaponStats stats)
    {
        target = null;
        delayLeft = homingDelay;
        // Stagger searches so a volley does not query on the same frame.
        retargetTimer = Random.Range(0f, retargetInterval);
    }

    protected override void Steer(float dt)
    {
        if (delayLeft > 0f)
        {
            delayLeft -= dt;
            return;
        }

        retargetTimer -= dt;
        if (retargetTimer <= 0f || target == null || !target.IsAlive || alreadyHit.Contains(target))
        {
            retargetTimer = retargetInterval;
            target = FindNearest();
        }
        if (target == null)
            return;

        Vector3 to = target.transform.position - transform.position;
        to.y = 0f;
        if (to.sqrMagnitude < 0.0001f)
            return;

        direction = Vector3.RotateTowards(direction, to.normalized, turnRate * Mathf.Deg2Rad * dt, 0f);
        direction.y = 0f;
        direction.Normalize();
        transform.rotation = Quaternion.LookRotation(direction, Vector3.up);
    }

    private Enemy FindNearest()
    {
        Vector3 from = transform.position;
        int count = Physics.OverlapSphereNonAlloc(from, seekRadius, Overlaps, enemyMask, QueryTriggerInteraction.Collide);
        Enemy best = null;
        float bestDist = float.MaxValue;
        for (int i = 0; i < count; i++)
        {
            if (!Overlaps[i].TryGetComponent(out Enemy enemy) || !enemy.IsAlive || alreadyHit.Contains(enemy))
                continue;
            float d = (enemy.transform.position - from).sqrMagnitude;
            if (d < bestDist)
            {
                bestDist = d;
                best = enemy;
            }
        }
        return best;
    }
}
