using UnityEngine;

/// <summary>
/// Arcs onto the aim point (clamped to min distance .. range), ignores walls and enemies in
/// flight, then bursts for full damage in a radius and leaves a cloud that ticks damage.
/// Blast radius scales with weapon size. Pierce does nothing here.
/// </summary>
public class LobProjectile : Projectile
{
    private static readonly Collider[] BlastHits = new Collider[128];

    [Header("Flight")]
    [SerializeField] private float minDistance = 2f;
    [SerializeField] private float arcHeight = 2.5f;
    [SerializeField] private float spinSpeed = 540f;

    [Header("Blast")]
    [Tooltip("Blast + cloud radius at size 1 (m). Cloud visual is modelled at this radius.")]
    [SerializeField] private float baseBlastRadius = 2f;
    [SerializeField] private float cloudDuration = 1.5f;
    [SerializeField] private float cloudTickInterval = 0.5f;
    [Tooltip("Cloud damage per tick as a fraction of weapon damage.")]
    [Range(0f, 1f)] [SerializeField] private float cloudTickDamage = 0.25f;

    [Header("Visuals")]
    [SerializeField] private GameObject bombVisual;
    [SerializeField] private GameObject cloudVisual;

    private Vector3 start;
    private Vector3 end;
    private float flightTime;
    private float flightT;
    private bool landed;
    private float cloudLeft;
    private float tickTimer;
    private float blastRadius;

    protected override void OnLaunch(Vector3 position, Vector3 aimPoint, in WeaponStats stats)
    {
        Vector3 flat = aimPoint - position;
        flat.y = 0f;
        float distance = Mathf.Clamp(flat.magnitude, minDistance, Mathf.Max(minDistance, stats.range));

        start = position;
        end = position + direction * distance;
        end.y = aimPoint.y;
        flightTime = Mathf.Max(0.2f, distance / Mathf.Max(0.1f, stats.projectileSpeed));
        flightT = 0f;
        landed = false;
        blastRadius = baseBlastRadius * stats.size;

        if (bombVisual != null)
            bombVisual.SetActive(true);
        if (cloudVisual != null)
            cloudVisual.SetActive(false);
    }

    protected override void Update()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f)
            return;

        if (!landed)
        {
            flightT += dt / flightTime;
            if (flightT < 1f)
            {
                Vector3 pos = Vector3.Lerp(start, end, flightT);
                pos.y += arcHeight * 4f * flightT * (1f - flightT);
                transform.position = pos;
                if (bombVisual != null)
                    bombVisual.transform.Rotate(spinSpeed * dt, 0f, 0f, Space.Self);
                return;
            }
            Land();
            return;
        }

        cloudLeft -= dt;
        tickTimer -= dt;
        if (tickTimer <= 0f)
        {
            tickTimer += cloudTickInterval;
            DamageArea(damage * cloudTickDamage, 0f);
        }
        if (cloudLeft <= 0f)
            Release();
    }

    private void Land()
    {
        landed = true;
        transform.position = end;
        transform.rotation = Quaternion.identity;
        DamageArea(damage, knockback);

        cloudLeft = cloudDuration;
        tickTimer = cloudTickInterval;
        if (bombVisual != null)
            bombVisual.SetActive(false);
        if (cloudVisual != null)
            cloudVisual.SetActive(true);
    }

    private void DamageArea(float amount, float push)
    {
        Vector3 center = transform.position;
        int count = Physics.OverlapSphereNonAlloc(center, blastRadius, BlastHits, enemyMask, QueryTriggerInteraction.Collide);
        for (int i = 0; i < count; i++)
        {
            if (!BlastHits[i].TryGetComponent(out Enemy enemy) || !enemy.IsAlive)
                continue;
            Vector3 away = enemy.transform.position - center;
            away.y = 0f;
            Vector3 kick = away.sqrMagnitude > 0.0001f ? away.normalized * push : Vector3.zero;
            enemy.TakeDamage(DamageFor(enemy, amount), kick);
        }
    }
}
