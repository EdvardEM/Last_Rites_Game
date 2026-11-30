using UnityEngine;
using UnityEngine.Pool;

/// <summary>
/// Pooled enemy fireball. Flies straight, hurts the player on touch (distance check on the
/// flat plane, no collider), dies on walls / pillars (ray on wallMask) or after its range.
/// Visuals are particles: an animated flipbook core plus a world-space flame trail, and a
/// flickering point light. On impact the core vanishes, the trail stops emitting and fades,
/// then the object returns to the pool.
/// </summary>
public class EnemyProjectile : MonoBehaviour
{
    [Header("Hit")]
    [SerializeField] private float hitRadius = 0.35f;
    [Tooltip("Player body radius added to hitRadius (flat distance).")]
    [SerializeField] private float playerRadius = 0.45f;
    [SerializeField] private LayerMask wallMask = 1 << 12;
    [SerializeField] private float impactBlastRadius = 0.6f;

    [Header("Visuals")]
    [SerializeField] private ParticleSystem core;
    [SerializeField] private ParticleSystem trail;
    [SerializeField] private Light glow;
    [SerializeField] private float lightIntensity = 3f;
    [Tooltip("Perlin flicker: speed and depth (0-1).")]
    [SerializeField] private float flickerSpeed = 14f;
    [Range(0f, 1f)] [SerializeField] private float flickerAmount = 0.4f;
    [Tooltip("Seconds the trail keeps fading after impact before the object is pooled.")]
    [SerializeField] private float fadeTime = 0.5f;

    private IObjectPool<EnemyProjectile> pool;
    private PlayerHealth player;
    private Vector3 direction;
    private float speed;
    private float damage;
    private float distanceLeft;
    private bool fading;
    private float fadeTimer;
    private float flickerSeed;

    public void Launch(Vector3 position, Vector3 dir, float projectileSpeed, float hitDamage, float range,
                       PlayerHealth target, IObjectPool<EnemyProjectile> ownerPool)
    {
        pool = ownerPool;
        player = target;
        direction = dir.normalized;
        speed = projectileSpeed;
        damage = hitDamage;
        distanceLeft = range;
        fading = false;
        flickerSeed = Random.value * 100f;

        transform.SetPositionAndRotation(position, Quaternion.LookRotation(direction, Vector3.up));
        gameObject.SetActive(true);

        if (core != null)
        {
            core.Clear();
            core.Play();
        }
        if (trail != null)
        {
            trail.Clear();
            trail.Play();
        }
        if (glow != null)
        {
            glow.enabled = true;
            glow.intensity = lightIntensity;
        }
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f)
            return;

        if (fading)
        {
            fadeTimer += dt;
            if (glow != null)
                glow.intensity = lightIntensity * Mathf.Clamp01(1f - fadeTimer / (fadeTime * 0.5f));
            if (fadeTimer >= fadeTime)
                Release();
            return;
        }

        if (glow != null)
            glow.intensity = lightIntensity * (1f - flickerAmount + flickerAmount * Mathf.PerlinNoise(flickerSeed, Time.time * flickerSpeed));

        float step = Mathf.Min(speed * dt, distanceLeft);
        Vector3 start = transform.position;
        Vector3 end = start + direction * step;

        bool hitWall = Physics.Raycast(start, direction, out RaycastHit wallHit, step, wallMask, QueryTriggerInteraction.Ignore);
        if (hitWall)
            end = wallHit.point;

        if (player != null && !player.IsDead && SegmentHitsPlayer(start, end))
        {
            player.TakeDamage(damage);
            Impact(ClosestOnSegment(start, end, player.transform.position));
            return;
        }

        if (hitWall)
        {
            Impact(end);
            return;
        }

        transform.position = end;
        distanceLeft -= step;
        if (distanceLeft <= 0f)
            StartFade(); // fizzle out, no blast
    }

    private bool SegmentHitsPlayer(Vector3 a, Vector3 b)
    {
        Vector3 p = ClosestOnSegment(a, b, player.transform.position);
        Vector3 d = player.transform.position - p;
        d.y = 0f;
        float r = hitRadius + playerRadius;
        return d.sqrMagnitude <= r * r;
    }

    private static Vector3 ClosestOnSegment(Vector3 a, Vector3 b, Vector3 point)
    {
        Vector3 ab = b - a;
        ab.y = 0f;
        float len2 = ab.sqrMagnitude;
        if (len2 < 1e-6f)
            return a;
        Vector3 ap = point - a;
        ap.y = 0f;
        float t = Mathf.Clamp01(Vector3.Dot(ap, ab) / len2);
        return a + (b - a) * t;
    }

    private void Impact(Vector3 at)
    {
        transform.position = at;
        if (ExplosionPool.Instance != null)
            ExplosionPool.Instance.Play(at, impactBlastRadius);
        StartFade();
    }

    private void StartFade()
    {
        fading = true;
        fadeTimer = 0f;
        if (core != null)
            core.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        if (trail != null)
            trail.Stop(true, ParticleSystemStopBehavior.StopEmitting);
    }

    private void Release()
    {
        if (glow != null)
            glow.enabled = false;
        if (pool != null)
            pool.Release(this);
        else
            gameObject.SetActive(false);
    }
}
