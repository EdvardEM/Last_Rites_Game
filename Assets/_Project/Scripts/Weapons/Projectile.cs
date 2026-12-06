using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

/// <summary>
/// Pooled player projectile. Moves straight, sweeps a capsule each frame to hit
/// enemy triggers (no tunnelling, catches enemies overlapping at launch), and a thin
/// ray to stop at walls / pillars. No Rigidbody needed.
/// Subclasses change flight: HomingProjectile steers, LobProjectile arcs + explodes.
/// </summary>
public class Projectile : MonoBehaviour
{
    protected static readonly Collider[] Overlaps = new Collider[32];

    [Tooltip("Hit radius at size 1 (m).")]
    [SerializeField] protected float baseHitRadius = 0.6f;

    protected readonly HashSet<Enemy> alreadyHit = new();
    private IObjectPool<Projectile> pool;
    private TrailRenderer[] trails;

    protected Vector3 direction;
    protected float speed;
    protected float damage;
    protected float knockback;
    protected float hitRadius;
    protected float distanceLeft;
    protected int pierceLeft;
    protected LayerMask enemyMask;
    protected LayerMask wallMask;

    /// <summary>Who fired it (set by PlayerWeapons before Launch). Orbit / aura weapons follow it.</summary>
    public Transform Owner { get; set; }
    /// <summary>Weapon + launcher that fired it (set by PlayerWeapons). Aura ticks report hits back (sound hook).</summary>
    public WeaponData Source { get; set; }
    public PlayerWeapons Launcher { get; set; }
    /// <summary>Metres the projectile still flies before it ends (visuals shrink / fade near the end).</summary>
    public float DistanceLeft => distanceLeft;

    /// <summary>Damage for a hit on <paramref name="enemy"/>: launcher bonus vs bosses / elites (Slaying).</summary>
    protected float DamageFor(Enemy enemy, float amount) => Launcher != null ? amount * Launcher.DamageAgainst(enemy) : amount;

    /// <summary>Hurts <paramref name="enemy"/> (Slaying bonus applied) and books the HP removed on the firing weapon (pause menu stats).</summary>
    protected void Hit(Enemy enemy, float amount, Vector3 kick)
    {
        float dealt = enemy.TakeDamage(DamageFor(enemy, amount), kick);
        if (dealt > 0f && Launcher != null)
        {
            Launcher.ReportDamage(Source, dealt);
            Launcher.ReportHit(enemy, Source); // Mark of the Abyss chance
        }
    }

    protected virtual void Awake()
    {
        trails = GetComponentsInChildren<TrailRenderer>(true);
    }

    /// <param name="aimPoint">World point under the cursor (ground height). Used by lobbed shots.</param>
    public void Launch(Vector3 position, Vector3 dir, Vector3 aimPoint, in WeaponStats stats,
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
        OnLaunch(position, aimPoint, stats);
        gameObject.SetActive(true);

        // Pooled trails keep old points from the last flight unless cleared after the move.
        for (int i = 0; i < trails.Length; i++)
            trails[i].Clear();
    }

    /// <summary>Per-type setup. Runs after position/scale are set, before activation.</summary>
    protected virtual void OnLaunch(Vector3 position, Vector3 aimPoint, in WeaponStats stats) { }

    /// <summary>Per-type direction change before the straight move. Update rotation if direction changes.</summary>
    protected virtual void Steer(float dt) { }

    protected virtual void Update()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f)
            return;
        Steer(dt);
        MoveAndHit(dt);
    }

    private void MoveAndHit(float dt)
    {
        float step = Mathf.Min(speed * dt, distanceLeft);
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

            Hit(enemy, damage, direction * knockback);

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

    protected void Release()
    {
        if (pool != null)
            pool.Release(this);
        else
            gameObject.SetActive(false);
    }
}
