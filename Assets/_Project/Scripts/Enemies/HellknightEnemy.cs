using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Hellknight (Enemies.md 4.5): armoured post-boss elite. Chases like an Imp. Player within
/// chargeTriggerRange -> stops and glows red (telegraph, aim follows the player, then locks) ->
/// dashes in a straight line -> fire stomp where the dash ends. The dash hits the player once.
/// The dash stops dashOvershoot past the locked aim point (or after dashTime), so the stomp lands
/// where the player stood: side-step out of the line to dodge both.
/// Floor warning (LineTelegraph): lane = where the dash hits, end disc = the stomp. Red fill runs
/// along the lane over the telegraph; dash length is locked at aim lock, so the lane is exact.
/// Spawns only after the first boss kill (EnemyData.requiresBossKill).
/// </summary>
public class HellknightEnemy : Enemy
{
    private static readonly int BaseColorProp = Shader.PropertyToID("_BaseColor");
    private static readonly int EmissionColorProp = Shader.PropertyToID("_EmissionColor");
    private static readonly int ChargeParam = Animator.StringToHash("Charge");
    private static readonly int ChargeRateParam = Animator.StringToHash("ChargeRate");

    private enum State { Chase, Telegraph, Dash, Recover }

    /// <summary>Telegraph started (stops, glows, charges up). GameAudio plays the charge-up sound.</summary>
    public static event System.Action<HellknightEnemy> ChargeStarted;
    /// <summary>Died while still charging up: GameAudio cuts its charge-up sound.</summary>
    public static event System.Action<HellknightEnemy> ChargeCancelled;

    [Header("Charge")]
    [SerializeField] private float chargeTriggerRange = 7f;
    [SerializeField] private float chargeCooldown = 3f;
    [SerializeField] private float telegraphTime = 0.6f;
    [Tooltip("Part of the telegraph where the aim still follows the player. After that the line is locked (dodge window).")]
    [Range(0f, 1f)] [SerializeField] private float aimTrackFraction = 0.7f;
    [SerializeField] private float dashSpeed = 12f;
    [Tooltip("Max dash time. Max dash length = dashSpeed x dashTime.")]
    [SerializeField] private float dashTime = 1f;
    [Tooltip("Dash runs this far past the player's spot at aim lock, then stomps.")]
    [SerializeField] private float dashOvershoot = 1f;
    [Tooltip("Flat distance from the knight centre that counts as a dash hit.")]
    [SerializeField] private float dashHitRadius = 1.1f;
    [Tooltip("x run damage multiplier. Once per charge.")]
    [SerializeField] private float dashDamage = 25f;
    [Tooltip("Dash ends early when a frame moves less than this part of the planned step (wall, pillar).")]
    [Range(0f, 1f)] [SerializeField] private float blockedFraction = 0.3f;

    [Header("Fire Stomp")]
    [SerializeField] private float stompRadius = 2f;
    [Tooltip("x run damage multiplier.")]
    [SerializeField] private float stompDamage = 15f;
    [Tooltip("Stand still after the stomp before chasing again.")]
    [SerializeField] private float recoverTime = 0.5f;

    [Header("Visuals")]
    [ColorUsage(false, true)] [SerializeField] private Color telegraphGlow = new(2.5f, 0.25f, 0.08f);
    [SerializeField] private float pulseRate = 8f;

    [Header("Warning")]
    [Tooltip("Floor warning while charging (Survivors/LineTelegraph). Lane half-width = max(dashHitRadius, player hurtbox + knight body radius); end disc = stompRadius. Empty = no warning.")]
    [SerializeField] private Material telegraphMaterial;

    [Header("Model (HellknightModelGenerator)")]
    [Tooltip("The red eye behind the visor slit. Flashes brighter when the charge starts. Optional.")]
    [SerializeField] private Renderer eye;
    [Tooltip("Rising sparks from the eye. Bursts when the charge starts. Optional.")]
    [SerializeField] private ParticleSystem eyeTrail;
    [Tooltip("Emission colour of the eye material (same as on the material). Black = no flash.")]
    [ColorUsage(false, true)] [SerializeField] private Color eyeColor = Color.black;
    [SerializeField] private float eyeFlashBoost = 5f;
    [SerializeField] private float eyeFlashTime = 0.15f;
    [SerializeField] private int eyeFlashBurst = 8;
    [Tooltip("Length (s) of the model's Charge clip: the Animator plays it over telegraphTime.")]
    [SerializeField] private float chargeClipLength = 0.6f;

    private MaterialPropertyBlock glowBlock;
    private Color bodyColor = Color.white;
    private PlayerHealth playerHealth;
    private State state;
    private float stateTimer;
    private float chargeTimer;
    private Vector3 dashDir;
    private float dashRemaining;
    private bool dashHit;
    private bool glowing;
    private Animator animator;
    private MaterialPropertyBlock eyeBlock;
    private float eyeFlashTimer;
    private LineTelegraph telegraph;
    private CapsuleCollider body;
    private PlayerContactSensor playerHurtbox;
    private float plannedLength;
    private float laneHalfWidth;
    private Vector3 dashStart;

    public bool IsCharging => state == State.Telegraph || state == State.Dash;

    /// <summary>Contact during the dash counts as the dash hit, so i-frames never swallow it.</summary>
    public override float ContactDamage =>
        state == State.Dash && !dashHit ? dashDamage * damageMultiplier : base.ContactDamage;

    protected override void Awake()
    {
        base.Awake();
        glowBlock = new MaterialPropertyBlock();
        eyeBlock = new MaterialPropertyBlock();
        animator = GetComponentInChildren<Animator>();
        if (renderers.Length > 0 && renderers[0].sharedMaterial != null && renderers[0].sharedMaterial.HasProperty(BaseColorProp))
            bodyColor = renderers[0].sharedMaterial.GetColor(BaseColorProp);
        body = GetComponent<CapsuleCollider>();
        // Own scene object, made after base.Awake so the glow / hit flash never tint it.
        if (telegraphMaterial != null)
            telegraph = LineTelegraph.Create(name + "_DashWarning", telegraphMaterial);
    }

    private void OnDisable()
    {
        if (telegraph != null)
            telegraph.Hide();
    }

    private void OnDestroy()
    {
        if (telegraph != null)
            Destroy(telegraph.gameObject);
    }

    protected override void OnSpawned()
    {
        state = State.Chase;
        chargeTimer = 1f; // short grace after spawn
        SetGlow(false);
        SetChargeAnim(false);
        StopEyeFlash();
        if (playerHealth == null || playerHealth.transform != target)
            playerHealth = target != null ? target.GetComponent<PlayerHealth>() : null;
        if (playerHurtbox == null || playerHurtbox.transform != target)
            playerHurtbox = target != null ? target.GetComponent<PlayerContactSensor>() : null;
        if (telegraph != null)
            telegraph.Hide();
    }

    protected override void Update()
    {
        if (!IsAlive || target == null)
            return;
        float dt = Time.deltaTime;

        switch (state)
        {
            case State.Chase:
                base.Update(); // walk + re-path + hit flash + far recycle
                if (!IsAlive)
                    return;
                chargeTimer -= dt;
                if (chargeTimer <= 0f && FlatToTarget().sqrMagnitude <= chargeTriggerRange * chargeTriggerRange)
                    StartTelegraph();
                break;

            case State.Telegraph:
                TickFlash();
                stateTimer -= dt;
                if (stateTimer > telegraphTime * (1f - aimTrackFraction))
                {
                    AimAtTarget();
                    PlanDash(); // lane follows the aim until it locks
                }
                if (telegraph != null)
                    telegraph.SetProgress(1f - Mathf.Clamp01(stateTimer / telegraphTime), 0f);
                if (stateTimer <= 0f)
                    StartDash();
                break;

            case State.Dash:
                TickFlash();
                TickDash(dt);
                break;

            case State.Recover:
                TickFlash();
                stateTimer -= dt;
                if (stateTimer <= 0f)
                    EndCharge();
                break;
        }
    }

    private void LateUpdate()
    {
        TickEyeFlash();
        // After the base hit flash, so the red glow wins while telegraphing / dashing.
        if (!IsAlive || !IsCharging)
            return;
        float pulse = state == State.Dash ? 1f : 0.5f + 0.5f * Mathf.Sin(stateTimer * pulseRate * Mathf.PI * 2f);
        float t = state == State.Dash ? 1f : 1f - Mathf.Clamp01(stateTimer / telegraphTime);
        glowBlock.SetColor(BaseColorProp, Color.Lerp(bodyColor, telegraphGlow, Mathf.Lerp(0.35f, 1f, Mathf.Max(t, pulse))));
        SetGlow(true);
    }

    private Vector3 FlatToTarget()
    {
        Vector3 to = target.position - transform.position;
        to.y = 0f;
        return to;
    }

    private void AimAtTarget()
    {
        Vector3 to = FlatToTarget();
        if (to.sqrMagnitude < 0.0001f)
            return;
        dashDir = to.normalized;
        transform.rotation = Quaternion.LookRotation(dashDir, Vector3.up);
    }

    private void StartTelegraph()
    {
        state = State.Telegraph;
        stateTimer = telegraphTime;
        ChargeStarted?.Invoke(this);
        SetChargeAnim(true);
        StartEyeFlash();
        dashDir = transform.forward;
        AimAtTarget();
        if (agent.isOnNavMesh)
        {
            agent.isStopped = true;
            agent.velocity = Vector3.zero;
        }
        laneHalfWidth = LaneHalfWidth();
        PlanDash();
    }

    /// <summary>
    /// Dash length from the current aim: player's spot along the line + overshoot, capped at
    /// dashSpeed x dashTime, cut short where the NavMesh ends (wall, pillar), like agent.Move does.
    /// Moves the floor warning to match.
    /// </summary>
    private void PlanDash()
    {
        Vector3 start = transform.position;
        float toTarget = Vector3.Dot(FlatToTarget(), dashDir);
        plannedLength = Mathf.Min(dashSpeed * dashTime, Mathf.Max(0f, toTarget) + dashOvershoot);
        if (NavMesh.Raycast(start, start + dashDir * plannedLength, out NavMeshHit hit, NavMesh.AllAreas))
            plannedLength = hit.distance;
        if (telegraph != null)
            telegraph.Place(start, dashDir, plannedLength, laneHalfWidth, stompRadius);
    }

    /// <summary>
    /// Flat distance from the dash line that gets hit: the dash check (dashHitRadius) or body contact
    /// (player hurtbox + knight capsule; contact counts as the dash hit), whichever reaches further.
    /// </summary>
    private float LaneHalfWidth()
    {
        float knightRadius = 0.5f;
        if (body != null)
        {
            Vector3 s = body.transform.lossyScale;
            knightRadius = body.radius * Mathf.Max(Mathf.Abs(s.x), Mathf.Abs(s.z));
        }
        float contact = playerHurtbox != null ? playerHurtbox.Radius + knightRadius : 0f;
        return Mathf.Max(dashHitRadius, contact);
    }

    private void StartDash()
    {
        state = State.Dash;
        stateTimer = dashTime;
        dashHit = false;
        // Length was locked with the aim (PlanDash), so the dash matches the floor warning.
        dashRemaining = plannedLength;
        dashStart = transform.position;
        if (telegraph != null)
            telegraph.SetProgress(1f, 0f);
    }

    private void TickDash(float dt)
    {
        stateTimer -= dt;
        if (agent.isOnNavMesh)
        {
            // agent.Move keeps the knight on the NavMesh: walls and pillars stop it.
            Vector3 before = transform.position;
            Vector3 step = dashDir * Mathf.Min(dashSpeed * dt, dashRemaining);
            agent.Move(step);
            Vector3 moved = transform.position - before;
            moved.y = 0f;
            dashRemaining -= moved.magnitude;
            if (step.sqrMagnitude > 0.0001f && moved.sqrMagnitude < step.sqrMagnitude * blockedFraction * blockedFraction)
                stateTimer = 0f; // blocked: stomp now
        }
        if (dashRemaining <= 0.01f)
            stateTimer = 0f;
        if (telegraph != null)
        {
            Vector3 travelled = transform.position - dashStart;
            travelled.y = 0f;
            telegraph.SetProgress(1f, travelled.magnitude / Mathf.Max(0.01f, plannedLength));
        }

        if (!dashHit && playerHealth != null && FlatToTarget().sqrMagnitude <= dashHitRadius * dashHitRadius)
        {
            dashHit = true;
            playerHealth.TakeDamage(dashDamage * damageMultiplier);
        }

        if (stateTimer <= 0f)
            Stomp();
    }

    private void Stomp()
    {
        if (telegraph != null)
            telegraph.Hide();
        Vector3 center = transform.position;
        if (ExplosionPool.Instance != null)
            ExplosionPool.Instance.Play(center + Vector3.up * 0.3f, stompRadius);
        if (playerHealth != null)
        {
            Vector3 d = playerHealth.transform.position - center;
            d.y = 0f;
            if (d.sqrMagnitude <= stompRadius * stompRadius)
                playerHealth.TakeDamage(stompDamage * damageMultiplier);
        }
        state = State.Recover;
        stateTimer = recoverTime;
        SetGlow(false);
        SetChargeAnim(false);
    }

    private void EndCharge()
    {
        state = State.Chase;
        chargeTimer = chargeCooldown;
        SetGlow(false);
        if (agent.isOnNavMesh)
        {
            agent.isStopped = false;
            agent.SetDestination(target.position);
        }
    }

    protected override void Die()
    {
        if (state == State.Telegraph)
            ChargeCancelled?.Invoke(this);
        state = State.Chase;
        SetGlow(false);
        SetChargeAnim(false);
        StopEyeFlash();
        if (telegraph != null)
            telegraph.Hide();
        base.Die();
    }

    /// <summary>Model grips the lance with both hands and hunches (Animator bool "Charge", held through the dash).</summary>
    private void SetChargeAnim(bool on)
    {
        if (animator == null || !animator.isActiveAndEnabled || animator.runtimeAnimatorController == null)
            return;
        animator.SetFloat(ChargeRateParam, chargeClipLength / Mathf.Max(0.05f, telegraphTime));
        animator.SetBool(ChargeParam, on);
    }

    private void StartEyeFlash()
    {
        if (eyeTrail != null && eyeFlashBurst > 0)
            eyeTrail.Emit(eyeFlashBurst);
        if (eye != null && eyeColor.maxColorComponent > 0f && eyeFlashTime > 0f)
            eyeFlashTimer = eyeFlashTime;
    }

    /// <summary>Eye emission jumps to x eyeFlashBoost and fades back over eyeFlashTime (per-material block, only while flashing).</summary>
    private void TickEyeFlash()
    {
        if (eyeFlashTimer <= 0f)
            return;
        eyeFlashTimer -= Time.deltaTime;
        if (eyeFlashTimer <= 0f || !IsAlive)
        {
            StopEyeFlash();
            return;
        }
        float k = eyeFlashTimer / eyeFlashTime;
        eyeBlock.SetColor(EmissionColorProp, eyeColor * Mathf.Lerp(1f, eyeFlashBoost, k * k));
        eye.SetPropertyBlock(eyeBlock, 0);
    }

    private void StopEyeFlash()
    {
        eyeFlashTimer = 0f;
        if (eye != null)
            eye.SetPropertyBlock(null, 0);
    }

    private void SetGlow(bool on)
    {
        if (!on && !glowing)
            return;
        glowing = on;
        for (int i = 0; i < renderers.Length; i++)
            if (renderers[i] != eye)
                renderers[i].SetPropertyBlock(on ? glowBlock : null);
    }
}
