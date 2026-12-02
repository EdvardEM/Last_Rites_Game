using UnityEngine;

/// <summary>
/// The Archfiend boss (Enemies.md 4.4). Walks at the player and runs one attack at a time:
/// - Hellfire Nova: short wind-up (eyes glow), then a ring of fireballs (2 rings from appearance 3).
/// - Ground Slam (player close): red circle on the player's spot fills over the telegraph, then blasts.
/// - Summon: once, at half HP: Imps (appearance 1), Bloaters (2-3), Hellknights (4+).
/// Cooldowns shrink 10% per appearance down to half. HP / damage scaling comes from the spawner
/// (BossDirector passes the per-appearance multipliers).
/// </summary>
public class ArchfiendEnemy : Enemy
{
    private static readonly int BaseColorProp = Shader.PropertyToID("_BaseColor");

    private enum State { Chase, NovaWindup, SlamTelegraph }

    public override bool IsBoss => true;

    [Header("Nova")]
    [SerializeField] private float novaCooldown = 6f;
    [SerializeField] private float novaWindup = 0.6f;
    [SerializeField] private int novaCount = 12;
    [SerializeField] private float novaSpeed = 6f;
    [Tooltip("x run + boss damage multiplier.")]
    [SerializeField] private float novaDamage = 10f;
    [SerializeField] private float novaRange = 22f;
    [Tooltip("Second ring delay (appearance 3+), rotated half a step.")]
    [SerializeField] private float secondRingDelay = 0.4f;
    [SerializeField] private float novaHeight = 1.4f;

    [Header("Ground Slam")]
    [SerializeField] private float slamCooldown = 5f;
    [Tooltip("Slam is chosen when the player is this close.")]
    [SerializeField] private float slamTriggerRange = 8f;
    [SerializeField] private float slamTelegraph = 1.2f;
    [SerializeField] private float slamRadius = 5f;
    [SerializeField] private float slamDamage = 30f;
    [SerializeField] private Transform slamMarker;
    [SerializeField] private Transform slamFill;

    [Header("Summon")]
    [SerializeField] private EnemyData summonFirst;
    [SerializeField] private EnemyData summonLater;
    [SerializeField] private int summonCount = 6;
    [Tooltip("Appearance 4+: summons this type instead (Hellknight). Empty = keep summonLater.")]
    [SerializeField] private EnemyData summonLate;
    [SerializeField] private int summonLateCount = 3;
    [SerializeField] private int summonLateFromAppearance = 4;
    [SerializeField] private float summonRadius = 3f;

    [Header("Scaling per appearance")]
    [SerializeField] private float cooldownScalePerAppearance = 0.9f;
    [SerializeField] private float minCooldownScale = 0.5f;

    [Header("Visuals")]
    [SerializeField] private Renderer[] eyes;
    [ColorUsage(false, true)] [SerializeField] private Color eyeGlow = new(5f, 0.8f, 0.2f);

    private MaterialPropertyBlock glowBlock;
    private Color eyeBaseColor = Color.red;
    private PlayerHealth playerHealth;
    private State state;
    private float stateTimer;
    private float novaTimer;
    private float slamTimer;
    private float cooldownScale = 1f;
    private bool summoned;
    private bool glowing;
    private Vector3 slamCenter;
    private float pendingSecondRing = -1f;

    public int Appearance { get; private set; } = 1;

    protected override void Awake()
    {
        base.Awake();
        glowBlock = new MaterialPropertyBlock();
        if (eyes != null && eyes.Length > 0 && eyes[0] != null && eyes[0].sharedMaterial != null
            && eyes[0].sharedMaterial.HasProperty(BaseColorProp))
            eyeBaseColor = eyes[0].sharedMaterial.GetColor(BaseColorProp);
    }

    protected override void OnSpawned()
    {
        state = State.Chase;
        summoned = false;
        pendingSecondRing = -1f;
        SetAppearance(1);
        SetGlow(false);
        ShowSlamMarker(false);
        if (playerHealth == null || playerHealth.transform != target)
            playerHealth = target != null ? target.GetComponent<PlayerHealth>() : null;
    }

    /// <summary>Called by BossDirector right after spawning.</summary>
    public void SetAppearance(int appearance)
    {
        Appearance = Mathf.Max(1, appearance);
        cooldownScale = Mathf.Max(minCooldownScale, Mathf.Pow(cooldownScalePerAppearance, Appearance - 1));
        novaTimer = novaCooldown * cooldownScale * 0.5f; // first nova comes a bit sooner
        slamTimer = slamCooldown * cooldownScale * 0.5f;
    }

    protected override void Update()
    {
        if (!IsAlive || target == null)
            return;
        float dt = Time.deltaTime;

        if (pendingSecondRing >= 0f)
        {
            pendingSecondRing -= dt;
            if (pendingSecondRing < 0f)
                FireNova(0.5f);
        }

        if (!summoned && Health <= MaxHealth * 0.5f)
        {
            summoned = true;
            Summon();
        }

        switch (state)
        {
            case State.Chase:
                base.Update(); // walk + re-path + hit flash
                novaTimer -= dt;
                slamTimer -= dt;
                Vector3 to = target.position - transform.position;
                to.y = 0f;
                if (slamTimer <= 0f && to.sqrMagnitude <= slamTriggerRange * slamTriggerRange)
                    StartSlam();
                else if (novaTimer <= 0f)
                    StartNova();
                break;

            case State.NovaWindup:
                TickFlash();
                stateTimer -= dt;
                if (stateTimer <= 0f)
                {
                    FireNova(0f);
                    if (Appearance >= 3)
                        pendingSecondRing = secondRingDelay;
                    EndAttack();
                }
                break;

            case State.SlamTelegraph:
                TickFlash();
                stateTimer -= dt;
                if (slamMarker != null)
                    slamMarker.position = slamCenter; // stays on the floor spot while the boss shifts
                if (slamFill != null)
                {
                    float t = 1f - Mathf.Clamp01(stateTimer / slamTelegraph);
                    slamFill.localScale = new Vector3(t, 1f, t);
                }
                if (stateTimer <= 0f)
                {
                    Slam();
                    EndAttack();
                }
                break;
        }
    }

    private void LateUpdate()
    {
        if (!IsAlive || state != State.NovaWindup)
            return;
        float t = 1f - Mathf.Clamp01(stateTimer / novaWindup);
        glowBlock.SetColor(BaseColorProp, Color.Lerp(eyeBaseColor, eyeGlow, t));
        SetGlow(true);
    }

    private void StopMoving()
    {
        if (agent.isOnNavMesh)
        {
            agent.isStopped = true;
            agent.velocity = Vector3.zero;
        }
    }

    private void EndAttack()
    {
        state = State.Chase;
        SetGlow(false);
        ShowSlamMarker(false);
        if (agent.isOnNavMesh)
            agent.isStopped = false;
    }

    private void StartNova()
    {
        state = State.NovaWindup;
        stateTimer = novaWindup;
        novaTimer = novaCooldown * cooldownScale;
        StopMoving();
    }

    private void FireNova(float angleOffsetSteps)
    {
        if (EnemyProjectilePool.Instance == null || !IsAlive)
            return;
        Vector3 origin = transform.position + Vector3.up * novaHeight;
        float step = 360f / Mathf.Max(1, novaCount);
        float baseAngle = Random.Range(0f, step) + angleOffsetSteps * step;
        for (int i = 0; i < novaCount; i++)
        {
            Vector3 dir = Quaternion.Euler(0f, baseAngle + i * step, 0f) * Vector3.forward;
            if (!EnemyProjectilePool.Instance.Fire(origin + dir * 1.2f, dir, novaSpeed, novaDamage * damageMultiplier, novaRange, playerHealth))
                break; // pool busy
        }
    }

    private void StartSlam()
    {
        state = State.SlamTelegraph;
        stateTimer = slamTelegraph;
        slamTimer = slamCooldown * cooldownScale;
        slamCenter = target.position;
        slamCenter.y = transform.position.y + 0.05f;
        StopMoving();
        ShowSlamMarker(true);
    }

    private void Slam()
    {
        if (ExplosionPool.Instance != null)
            ExplosionPool.Instance.Play(slamCenter, slamRadius);
        if (playerHealth == null)
            return;
        Vector3 d = playerHealth.transform.position - slamCenter;
        d.y = 0f;
        if (d.sqrMagnitude <= slamRadius * slamRadius)
            playerHealth.TakeDamage(slamDamage * damageMultiplier);
    }

    private void Summon()
    {
        EnemyData type = Appearance >= 2 && summonLater != null ? summonLater : summonFirst;
        int count = summonCount;
        if (Appearance >= summonLateFromAppearance && summonLate != null)
        {
            type = summonLate;
            count = summonLateCount;
        }
        if (type == null || owner == null || count <= 0)
            return;
        for (int i = 0; i < count; i++)
        {
            Vector3 dir = Quaternion.Euler(0f, i * 360f / count, 0f) * Vector3.forward;
            owner.SpawnSpecial(type, transform.position + dir * summonRadius);
        }
    }

    protected override void Die()
    {
        state = State.Chase;
        SetGlow(false);
        ShowSlamMarker(false);
        pendingSecondRing = -1f;
        base.Die();
    }

    private void ShowSlamMarker(bool on)
    {
        if (slamMarker == null)
            return;
        slamMarker.gameObject.SetActive(on);
        if (on)
        {
            slamMarker.position = slamCenter;
            slamMarker.rotation = Quaternion.identity;
            slamMarker.localScale = Vector3.one; // marker children are modelled at slamRadius
            if (slamFill != null)
                slamFill.localScale = new Vector3(0f, 1f, 0f);
        }
    }

    private void SetGlow(bool on)
    {
        if ((!on && !glowing) || eyes == null)
            return;
        glowing = on;
        for (int i = 0; i < eyes.Length; i++)
            if (eyes[i] != null)
                eyes[i].SetPropertyBlock(on ? glowBlock : null);
    }
}
