using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

/// <summary>
/// Pooled player projectile. Moves straight, sweeps a capsule each frame to hit
/// enemy triggers (no tunnelling, catches enemies overlapping at launch), and a thin
/// ray to stop at walls / pillars. No Rigidbody needed.
/// </summary>
public class Projectile : MonoBehaviour
{
    private static readonly Collider[] Overlaps = new Collider[32];

    [Tooltip("Hit radius at size 1 (m).")]
    [SerializeField] private float baseHitRadius = 0.6f;

    private readonly HashSet<Enemy> alreadyHit = new();
    private IObjectPool<Projectile> pool;
    private Vector3 direction;
    private float speed;
    private float damage;
    private float knockback;
    private float hitRadius;
    private float distanceLeft;
    private int pierceLeft;
    private LayerMask enemyMask;
    private LayerMask wallMask;

    public void Launch(Vector3 position, Vector3 dir, in WeaponStats stats,
                       LayerMask enemies, LayerMask walls, IObjectPool<Projectile> ownerPool)
    {
        pool = ownerPool;
        direction = dir.normalized;
        speed = stats.projectileSpeed;
        damage = stats.damage;
        knockback = stats.knockback;
        hitRadius = baseHitRadius * stats.size;
        distanceLeft = stats.range;
        pierceLeft = stats.pierce;
        enemyMask = enemies;
        wallMask = walls;
        alreadyHit.Clear();

        transform.SetPositionAndRotation(position, Quaternion.LookRotation(direction, Vector3.up));
        transform.localScale = Vector3.one * stats.size;
        gameObject.SetActive(true);
    }

    private void Update()
    {
        float step = Mathf.Min(speed * Time.deltaTime, distanceLeft);
        Vector3 start = transform.position;
        Vector3 end = start + direction * step;

        // Walls: thin ray at projectile height (floor is never touched).
        bool hitWall = Physics.Raycast(start, direction, out RaycastHit wallHit, step, wallMask, QueryTriggerInteraction.Ignore);
        if (hitWall)
            end = wallHit.point;

        // Enemies: swept capsule from start to end.
        int count = Physics.OverlapCapsuleNonAlloc(start, end, hitRadius, Overlaps, enemyMask, QueryTriggerInteraction.Collide);
        if (count > 1)
            SortByDistance(start, count);

        for (int i = 0; i < count; i++)
        {
            if (!Overlaps[i].TryGetComponent(out Enemy enemy) || !enemy.IsAlive || !alreadyHit.Add(enemy))
                continue;

            enemy.TakeDamage(damage, direction * knockback);

            if (pierceLeft <= 0)
            {
                Release();
                return;
            }
            pierceLeft--;
        }

        if (hitWall)
        {
            Release();
            return;
        }

        transform.position = end;
        distanceLeft -= step;
        if (distanceLeft <= 0f)
            Release();
    }

    private static void SortByDistance(Vector3 from, int count)
    {
        // Insertion sort: tiny arrays, no allocation.
        for (int i = 1; i < count; i++)
        {
            Collider key = Overlaps[i];
            float keyDist = (key.transform.position - from).sqrMagnitude;
            int j = i - 1;
            while (j >= 0 && (Overlaps[j].transform.position - from).sqrMagnitude > keyDist)
            {
                Overlaps[j + 1] = Overlaps[j];
                j--;
            }
            Overlaps[j + 1] = key;
        }
    }

    private void Release()
    {
        if (pool != null)
            pool.Release(this);
        else
            gameObject.SetActive(false);
    }
}
