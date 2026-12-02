using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Cursed Grimoire book (King Bible-style orbiter). Circles the owner for stats.duration seconds,
/// starting at the launch direction (PlayerWeapons spaces the books evenly), then shrinks away.
/// Hits every enemy it touches, each enemy at most once per rehitInterval. Orbit radius and book
/// size scale with size, orbit speed = projectileSpeed (m/s along the circle). Ignores walls + pierce.
/// </summary>
public class OrbitProjectile : Projectile
{
    [Tooltip("Orbit radius at size 1 (m).")]
    [SerializeField] private float baseOrbitRadius = 2.2f;
    [SerializeField] private float orbitHeight = 1f;
    [Tooltip("Seconds before the same enemy can be hit again by this book.")]
    [SerializeField] private float rehitInterval = 0.5f;
    [Tooltip("Book flutter: tilt wobble while orbiting.")]
    [SerializeField] private float wobble = 12f;
    [SerializeField] private float growTime = 0.15f;
    [SerializeField] private Transform visual;

    private readonly Dictionary<Enemy, float> nextHit = new();
    private float angle;      // radians around the owner
    private float angularSpeed;
    private float radius;
    private float life;
    private float age;
    private Vector3 visualScale = Vector3.one;

    protected override void Awake()
    {
        base.Awake();
        if (visual != null)
            visualScale = visual.localScale;
    }

    protected override void OnLaunch(Vector3 position, Vector3 aimPoint, in WeaponStats stats)
    {
        angle = Mathf.Atan2(direction.z, direction.x);
        radius = baseOrbitRadius * stats.size;
        angularSpeed = Mathf.Max(0.1f, stats.projectileSpeed) / Mathf.Max(0.1f, radius);
        life = stats.duration > 0f ? stats.duration : 3f;
        age = 0f;
        nextHit.Clear();
        Place();
        if (visual != null)
            visual.localScale = Vector3.zero;
    }

    protected override void Update()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f)
            return;
        age += dt;
        angle += angularSpeed * dt;
        Place();

        if (visual != null)
        {
            float grow = Mathf.Clamp01(age / growTime) * Mathf.Clamp01((life - age) / growTime);
            visual.localScale = visualScale * grow;
        }

        HitTouching();
        if (age >= life)
            Release();
    }

    private void Place()
    {
        Vector3 center = Owner != null ? Owner.position : transform.position;
        Vector3 offset = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * radius;
        transform.position = center + Vector3.up * orbitHeight + offset;
        // Face along the orbit (tangent), with a little flutter.
        Vector3 tangent = new Vector3(-Mathf.Sin(angle), 0f, Mathf.Cos(angle));
        transform.rotation = Quaternion.LookRotation(tangent, Vector3.up)
                             * Quaternion.Euler(Mathf.Sin(age * 9f) * wobble, 0f, Mathf.Sin(age * 6f) * wobble);
        direction = offset.sqrMagnitude > 0.0001f ? offset.normalized : direction; // knockback = outward
    }

    private void HitTouching()
    {
        float now = Time.time;
        int count = Physics.OverlapSphereNonAlloc(transform.position, hitRadius, Overlaps, enemyMask, QueryTriggerInteraction.Collide);
        int hit = 0;
        for (int i = 0; i < count; i++)
        {
            if (!Overlaps[i].TryGetComponent(out Enemy enemy) || !enemy.IsAlive)
                continue;
            if (nextHit.TryGetValue(enemy, out float t) && now < t)
                continue;
            nextHit[enemy] = now + rehitInterval;
            enemy.TakeDamage(DamageFor(enemy, damage), direction * knockback);
            hit++;
        }
        // One report per frame per book (sound hook; GameSounds minInterval keeps crowds from spamming).
        if (hit > 0 && Launcher != null)
            Launcher.ReportDamageTick(Source, hit);
    }
}
