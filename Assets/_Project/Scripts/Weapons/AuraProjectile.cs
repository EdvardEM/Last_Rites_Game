using UnityEngine;

/// <summary>
/// Unholy Pentagram (Garlic-style aura). One per volley: on launch it hurts every enemy inside the
/// circle once (a "tick"), then stays glued to the owner until the next volley replaces it, so the
/// pentagram looks permanent while the weapon cooldown is the tick interval (FireRate upgrades
/// tick faster). Radius = baseRadius x size. Visual = flat quad with Survivors/Pentagram (purple
/// fog), own material copy per pooled instance (_Pulse gently swells the fog on each tick, _Alpha
/// fades in / out). Each tick a FogBurst child (play-on-awake particles, local space) shoots fog from
/// the centre to the rim: activation by Launch = one burst. Spin comes from the clock, so the new and
/// the old instance line up while they cross-fade. Ignores walls, pierce and projectile count.
/// </summary>
public class AuraProjectile : Projectile
{
    private static readonly Collider[] Hits = new Collider[128];
    private static readonly int PulseId = Shader.PropertyToID("_Pulse");
    private static readonly int AlphaId = Shader.PropertyToID("_Alpha");

    [Tooltip("Damage radius at size 1 (m). The visual quad is modelled at this radius.")]
    [SerializeField] private float baseRadius = 2.4f;
    [Tooltip("Extra life past the next tick, so the old and new pentagram overlap (no gap).")]
    [SerializeField] private float overlap = 0.12f;
    [SerializeField] private float heightAboveFloor = 0.04f;
    [SerializeField] private float spinSpeed = 12f;
    [SerializeField] private float pulseTime = 0.35f;
    [SerializeField] private Renderer visual;
    [SerializeField] private Light glow;
    [SerializeField] private float glowIntensity = 0.6f;

    private Material material;
    private float radius;
    private float life;
    private float age;

    protected override void Awake()
    {
        base.Awake();
        if (visual != null && visual.sharedMaterial != null)
        {
            material = new Material(visual.sharedMaterial);
            visual.sharedMaterial = material;
        }
    }

    private void OnDestroy()
    {
        if (material != null)
            Destroy(material);
    }

    protected override void OnLaunch(Vector3 position, Vector3 aimPoint, in WeaponStats stats)
    {
        radius = baseRadius * stats.size;
        life = Mathf.Max(0.1f, stats.cooldown) + overlap;
        age = 0f;
        Follow();
        transform.rotation = Quaternion.Euler(0f, Time.time * spinSpeed, 0f);
        DamageTick();
        Apply();
    }

    protected override void Update()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f)
            return;
        age += dt;
        Follow();
        transform.rotation = Quaternion.Euler(0f, Time.time * spinSpeed, 0f);
        Apply();
        if (age >= life)
            Release();
    }

    private void Follow()
    {
        if (Owner == null)
            return;
        Vector3 p = Owner.position;
        p.y += heightAboveFloor;
        transform.position = p;
    }

    private void DamageTick()
    {
        Vector3 center = Owner != null ? Owner.position : transform.position;
        int count = Physics.OverlapSphereNonAlloc(center, radius, Hits, enemyMask, QueryTriggerInteraction.Collide);
        int hit = 0;
        for (int i = 0; i < count; i++)
        {
            if (!Hits[i].TryGetComponent(out Enemy enemy) || !enemy.IsAlive)
                continue;
            Vector3 away = enemy.transform.position - center;
            away.y = 0f;
            Vector3 kick = away.sqrMagnitude > 0.0001f ? away.normalized * knockback : Vector3.zero;
            enemy.TakeDamage(DamageFor(enemy, damage), kick);
            hit++;
        }
        if (hit > 0 && Launcher != null)
            Launcher.ReportDamageTick(Source, hit);
    }

    private void Apply()
    {
        float pulse = Mathf.Clamp01(1f - age / Mathf.Max(0.01f, pulseTime));
        float fadeIn = Mathf.Clamp01(age / 0.1f);
        float fadeOut = Mathf.Clamp01((life - age) / Mathf.Max(0.01f, overlap));
        float alpha = fadeIn * fadeOut;
        if (material != null)
        {
            material.SetFloat(PulseId, pulse * pulse);
            material.SetFloat(AlphaId, alpha);
        }
        if (glow != null)
            glow.intensity = glowIntensity * alpha; // steady: no flash on ticks
    }
}
