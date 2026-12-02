using UnityEngine;

/// <summary>
/// Brimstone Bloater (Enemies.md 4.2). Rushes the player; within fuse range it stops, swells and
/// glows, then explodes and hurts only the player (no kill credit, no XP).
/// Killed first (by the player or another blast): explodes at once and hurts enemies AND the
/// player if in range. Enemy damage = 60% of Imp HP, so an Imp needs two blasts.
/// Every blast sets off nearby Bloaters after a short delay (chain reaction).
/// </summary>
public class BloaterEnemy : Enemy
{
    private static readonly Collider[] BlastHits = new Collider[128];
    private static readonly int BaseColorProp = Shader.PropertyToID("_BaseColor");

    /// <summary>Every Bloater blast (killed, chained or fuse ran out), at the blast centre. GameAudio plays the boom.</summary>
    public static event System.Action<Vector3> Exploded;

    [Header("Fuse")]
    [SerializeField] private float fuseRange = 2f;
    [SerializeField] private float fuseTime = 0.8f;
    [Tooltip("Scale multiplier reached at the end of the fuse.")]
    [SerializeField] private float swellScale = 1.45f;
    [SerializeField] private Color glowColor = new(1f, 0.2f, 0.05f);
    [Tooltip("Glow pulses per second, rising during the fuse.")]
    [SerializeField] private float pulseRate = 10f;

    [Header("Blast")]
    [SerializeField] private float blastRadius = 3f;
    [Tooltip("Damage to the player from any blast in range (x run damage multiplier).")]
    [SerializeField] private float playerDamage = 20f;
    [Tooltip("Damage to enemies when killed first (x run HP multiplier, so it keeps up with enemy HP). 12 = 60% of Imp HP: two blasts kill an Imp.")]
    [SerializeField] private float enemyDamage = 12f;
    [SerializeField] private float enemyKnockback = 6f;
    [Tooltip("Delay before a Bloater caught in a blast goes off.")]
    [SerializeField] private float chainDelay = 0.12f;
    [SerializeField] private LayerMask enemyMask = 1 << 9;

    private MaterialPropertyBlock glowBlock;
    private Color bodyColor = Color.white;
    private Vector3 baseScale;
    private PlayerHealth playerHealth;
    private bool fusing;
    private float fuseTimer;
    private bool chained;
    private float chainTimer;
    private bool glowing;

    public bool IsFusing => fusing;

    protected override void Awake()
    {
        base.Awake();
        baseScale = transform.localScale;
        glowBlock = new MaterialPropertyBlock();
        if (renderers.Length > 0 && renderers[0].sharedMaterial != null && renderers[0].sharedMaterial.HasProperty(BaseColorProp))
            bodyColor = renderers[0].sharedMaterial.GetColor(BaseColorProp);
    }

    protected override void OnSpawned()
    {
        fusing = false;
        chained = false;
        transform.localScale = baseScale;
        SetGlow(false);
        if (playerHealth == null || playerHealth.transform != target)
            playerHealth = target != null ? target.GetComponent<PlayerHealth>() : null;
    }

    protected override void Update()
    {
        if (!IsAlive)
            return;

        float dt = Time.deltaTime;
        if (chained)
        {
            chainTimer -= dt;
            if (chainTimer <= 0f)
                Die(); // counts as a kill: enemy-only blast + XP
            return;
        }

        if (fusing)
        {
            fuseTimer += dt;
            float t = Mathf.Clamp01(fuseTimer / fuseTime);
            transform.localScale = baseScale * Mathf.Lerp(1f, swellScale, t * t);
            if (fuseTimer >= fuseTime)
                DetonateOnPlayer();
            return;
        }

        base.Update();

        if (target != null && (target.position - transform.position).sqrMagnitude < fuseRange * fuseRange)
            StartFuse();
    }

    private void LateUpdate()
    {
        // Runs after the base hit flash, so the glow wins while the fuse burns.
        if (!IsAlive || !(fusing || chained))
            return;
        float t = chained ? 1f : Mathf.Clamp01(fuseTimer / fuseTime);
        float pulse = 0.5f + 0.5f * Mathf.Sin(fuseTimer * pulseRate * (1f + 2f * t) * Mathf.PI * 2f);
        glowBlock.SetColor(BaseColorProp, Color.Lerp(bodyColor, glowColor, Mathf.Lerp(0.3f, 1f, Mathf.Max(t, pulse))));
        SetGlow(true);
    }

    private void StartFuse()
    {
        fusing = true;
        fuseTimer = 0f;
        if (agent.isOnNavMesh)
        {
            agent.isStopped = true;
            agent.velocity = Vector3.zero;
        }
    }

    /// <summary>Another blast caught this Bloater: go off after chainDelay (enemy-only).</summary>
    public void TriggerChain()
    {
        if (!IsAlive || chained)
            return;
        chained = true;
        chainTimer = chainDelay;
        if (agent.isOnNavMesh)
            agent.isStopped = true;
    }

    /// <summary>Fuse ran out: hurt the player, no kill credit.</summary>
    private void DetonateOnPlayer()
    {
        Vector3 center = transform.position;
        Despawn();
        SetGlow(false);
        Blast(center, hurtEnemies: false);
    }

    /// <summary>Killed by the player or a blast: hurts enemies and the player in range.</summary>
    protected override void Die()
    {
        Vector3 center = transform.position;
        base.Die();
        SetGlow(false);
        Blast(center, hurtEnemies: true);
    }

    /// <summary>Player in range always takes damage (i-frames still apply). Enemies only when killed first.</summary>
    private void Blast(Vector3 center, bool hurtEnemies)
    {
        if (ExplosionPool.Instance != null)
            ExplosionPool.Instance.Play(center + Vector3.up * 0.6f, blastRadius);
        Exploded?.Invoke(center);

        if (playerHealth != null)
        {
            Vector3 toPlayer = playerHealth.transform.position - center;
            toPlayer.y = 0f;
            if (toPlayer.sqrMagnitude <= blastRadius * blastRadius)
                playerHealth.TakeDamage(playerDamage * damageMultiplier);
        }

        int count = Physics.OverlapSphereNonAlloc(center, blastRadius, BlastHits, enemyMask, QueryTriggerInteraction.Collide);
        for (int i = 0; i < count; i++)
        {
            if (!BlastHits[i].TryGetComponent(out Enemy enemy) || enemy == this || !enemy.IsAlive)
                continue;

            if (enemy is BloaterEnemy bloater)
            {
                bloater.TriggerChain();
                continue;
            }
            if (!hurtEnemies)
                continue; // a fused blast only hurts the player

            Vector3 away = enemy.transform.position - center;
            away.y = 0f;
            Vector3 kick = away.sqrMagnitude > 0.0001f ? away.normalized * enemyKnockback : Vector3.zero;
            enemy.TakeDamage(enemyDamage * healthMultiplier, kick);
        }
    }

    private void SetGlow(bool on)
    {
        if (!on && !glowing)
            return;
        glowing = on;
        for (int i = 0; i < renderers.Length; i++)
            renderers[i].SetPropertyBlock(on ? glowBlock : null);
    }
}
