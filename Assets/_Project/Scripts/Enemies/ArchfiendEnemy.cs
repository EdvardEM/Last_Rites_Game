using Unity.Cinemachine;
using UnityEngine;

/// <summary>
/// The Archfiend boss (Enemies.md 4.4). Walks at the player and runs one attack at a time:
/// - Heavy walk: each step lunges forward, then nearly stops as the foot slams down (agent speed follows the
///   step phase of the Walk clip, same average speed). Every footfall kicks up dust and shakes the camera.
/// - Hellfire Nova: arches his back, stares up and screams with arms spread, jittering (Animator "Scream");
///   at the peak a ring of fireballs (2 rings from appearance 3). Holds the scream a moment after.
/// - Ground Slam (player close): raises one leg and stomps (Animator "Stomp"). On the stomp a red circle
///   appears on the player's spot and fills over the telegraph, then lava erupts in it.
/// - Summon: once, at half HP: Imps (appearance 1), Bloaters (2-3), Hellknights (4+).
/// Cooldowns shrink 10% per appearance down to half. HP / damage scaling comes from the spawner
/// (BossDirector passes the per-appearance multipliers). Model, clips and the clip timing fields come from
/// ArchfiendModelGenerator (menu Tools/Survivors/Build Archfiend).
/// </summary>
public class ArchfiendEnemy : Enemy
{
    private static readonly int EmissionColorProp = Shader.PropertyToID("_EmissionColor");
    private static readonly int StompParam = Animator.StringToHash("Stomp");
    private static readonly int StompRateParam = Animator.StringToHash("StompRate");
    private static readonly int ScreamParam = Animator.StringToHash("Scream");
    private static readonly int ScreamRateParam = Animator.StringToHash("ScreamRate");
    private static readonly int LocomotionState = Animator.StringToHash("Locomotion");
    private static readonly int StompState = Animator.StringToHash("Stomp");

    private enum State { Chase, NovaWindup, NovaRecover, StompWindup, SlamTelegraph }

    public override bool IsBoss => true;

    /// <summary>Raised when the Hellfire Nova scream starts (GameAudio plays the scream).</summary>
    public static event System.Action<ArchfiendEnemy> ScreamStarted;

    /// <summary>Raised the moment the Ground Slam stomp hits the floor (GameAudio plays the stomp).</summary>
    public static event System.Action<ArchfiendEnemy> StompLanded;

    /// <summary>Raised the moment the Ground Slam lava erupts in the circle (GameAudio plays the lava sound).</summary>
    public static event System.Action<ArchfiendEnemy> LavaErupted;

    [Header("Nova")]
    [SerializeField] private float novaCooldown = 6f;
    [Tooltip("Scream build-up before the ring fires. The scream pose holds about as long again after.")]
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
    [Tooltip("Leg raise before the stomp lands (s). The circle appears on the stomp.")]
    [SerializeField] private float stompWindup = 0.6f;
    [Tooltip("Circle fill time after the stomp, then lava erupts (the dodge window).")]
    [SerializeField] private float slamTelegraph = 1.2f;
    [SerializeField] private float slamRadius = 5f;
    [SerializeField] private float slamDamage = 30f;
    [SerializeField] private Transform slamMarker;
    [SerializeField] private Transform slamFill;
    [SerializeField] private LavaEruptionVfx lava;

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

    [Header("Eyes")]
    [SerializeField] private Renderer[] eyes;
    [Tooltip("Emission colour of the eye material (same as on the material).")]
    [ColorUsage(false, true)] [SerializeField] private Color eyeColor = new(8f, 0.5f, 0.2f);
    [Tooltip("Eye emission multiplier at the scream peak.")]
    [SerializeField] private float eyeGlowBoost = 4f;
    [SerializeField] private ParticleSystem[] eyeFire;
    [SerializeField] private int screamEyeBurst = 18;

    [Header("Heavy steps")]
    [Tooltip("Speed swing within each step: speed = move speed x (1 - lurch x cos(step phase)). Must match the Walk clip.")]
    [Range(0f, 0.95f)] [SerializeField] private float walkLurch = 0.8f;
    [SerializeField] private Transform footL;
    [SerializeField] private Transform footR;
    [SerializeField] private ParticleSystem stepDust;
    [SerializeField] private int stepDustCount = 10;
    [SerializeField] private int stompDustCount = 40;
    [SerializeField] private CinemachineImpulseSource impulse;
    [SerializeField] private float stepShake = 0.12f;
    [SerializeField] private float stompShake = 0.7f;
    [SerializeField] private float lavaShake = 0.45f;

    [Header("Clip timing (set by the generator)")]
    [SerializeField] private float stompClipLength = 1.6f;
    [Tooltip("Normalised time of the stomp impact in the Stomp clip.")]
    [SerializeField] private float stompImpactFraction = 0.55f;
    [SerializeField] private float screamClipLength = 1.2f;
    [Tooltip("Normalised time of the scream peak (fireballs) in the Scream clip.")]
    [SerializeField] private float screamPeakFraction = 0.5f;

    private Animator animator;
    private EnemyLocomotionAnimator locomotion;
    private MaterialPropertyBlock eyeBlock;
    private PlayerHealth playerHealth;
    private State state;
    private float stateTimer;
    private float novaTimer;
    private float slamTimer;
    private float cooldownScale = 1f;
    private bool summoned;
    private bool eyesGlowing;
    private float eyeGlow;          // 0..1 eye boost level
    private float lastStepPhase = -1f;
    private Vector3 slamCenter;
    private float pendingSecondRing = -1f;

    public int Appearance { get; private set; } = 1;

    private float NovaRecoverTime => novaWindup * (1f - screamPeakFraction) / Mathf.Max(0.05f, screamPeakFraction);

    protected override void Awake()
    {
        // The eruption stays where it burst while the boss walks on: own root object.
        if (lava != null && lava.transform.parent != null)
        {
            lava.transform.SetParent(null, true);
            lava.transform.localScale = Vector3.one; // sized by Play(radius), not by the boss scale
        }
        base.Awake();
        eyeBlock = new MaterialPropertyBlock();
        animator = GetComponentInChildren<Animator>();
        locomotion = GetComponentInChildren<EnemyLocomotionAnimator>();
    }

    protected override void OnSpawned()
    {
        state = State.Chase;
        summoned = false;
        pendingSecondRing = -1f;
        lastStepPhase = -1f;
        SetAppearance(1);
        SetEyeGlow(0f);
        ShowSlamMarker(false);
        SetAnim(StompParam, false);
        SetAnim(ScreamParam, false);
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
                HeavySteps();
                novaTimer -= dt;
                slamTimer -= dt;
                Vector3 to = target.position - transform.position;
                to.y = 0f;
                if (slamTimer <= 0f && to.sqrMagnitude <= slamTriggerRange * slamTriggerRange)
                    StartStomp();
                else if (novaTimer <= 0f)
                    StartNova();
                break;

            case State.NovaWindup:
                TickFlash();
                stateTimer -= dt;
                SetEyeGlow(1f - Mathf.Clamp01(stateTimer / novaWindup));
                if (stateTimer <= 0f)
                {
                    FireNova(0f);
                    if (Appearance >= 3)
                        pendingSecondRing = secondRingDelay;
                    state = State.NovaRecover;
                    stateTimer = NovaRecoverTime;
                }
                break;

            case State.NovaRecover:
                TickFlash();
                stateTimer -= dt;
                SetEyeGlow(Mathf.Clamp01(stateTimer / Mathf.Max(0.05f, NovaRecoverTime)));
                if (stateTimer <= 0f)
                    EndAttack();
                break;

            case State.StompWindup:
                TickFlash();
                stateTimer -= dt;
                if (StompPoseLanded() || stateTimer <= -0.25f) // timer = fallback if the Animator lags or is missing
                    StompLands();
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

    /// <summary>
    /// Lurching gait: the agent speed swings with the Walk clip's step phase (slow as a foot lands, surging
    /// mid-step), the cycle itself runs at the plain move speed. Footfalls = step phase wrapping to 0.
    /// </summary>
    private void HeavySteps()
    {
        bool moving = agent.isOnNavMesh && !agent.isStopped && agent.desiredVelocity.sqrMagnitude > 0.04f;
        if (locomotion != null)
            locomotion.SpeedOverride = moving ? data.moveSpeed : 0f;
        if (animator == null)
            return;
        AnimatorStateInfo info = animator.GetCurrentAnimatorStateInfo(0);
        if (info.shortNameHash != LocomotionState || animator.IsInTransition(0))
        {
            agent.speed = data.moveSpeed;
            lastStepPhase = -1f;
            return;
        }
        float u = Mathf.Repeat(info.normalizedTime, 1f);
        float step = Mathf.Repeat(u * 2f, 1f);
        agent.speed = data.moveSpeed * (1f - walkLurch * Mathf.Cos(step * Mathf.PI * 2f));
        if (moving && lastStepPhase >= 0f && step < lastStepPhase - 0.5f)
            Footfall(u < 0.25f || u > 0.75f ? footL : footR, stepDustCount, stepShake);
        lastStepPhase = step;
    }

    private void Footfall(Transform foot, int dust, float shake)
    {
        Vector3 at = foot != null ? foot.position : transform.position;
        at.y = transform.position.y + 0.05f;
        if (stepDust != null && dust > 0)
        {
            stepDust.transform.position = at;
            stepDust.Emit(dust);
        }
        Shake(at, shake);
    }

    private void Shake(Vector3 at, float force)
    {
        if (impulse != null && force > 0f)
            impulse.GenerateImpulseAtPositionWithVelocity(at, Vector3.down * force);
    }

    private void StopMoving()
    {
        if (locomotion != null)
            locomotion.SpeedOverride = 0f;
        if (agent.isOnNavMesh)
        {
            agent.isStopped = true;
            agent.velocity = Vector3.zero;
        }
    }

    private void EndAttack()
    {
        state = State.Chase;
        SetEyeGlow(0f);
        ShowSlamMarker(false);
        SetAnim(StompParam, false);
        SetAnim(ScreamParam, false);
        lastStepPhase = -1f;
        if (agent.isOnNavMesh)
            agent.isStopped = false;
    }

    private void StartNova()
    {
        state = State.NovaWindup;
        stateTimer = novaWindup;
        novaTimer = novaCooldown * cooldownScale;
        StopMoving();
        SetAnimRate(ScreamRateParam, screamClipLength * screamPeakFraction / Mathf.Max(0.05f, novaWindup));
        SetAnim(ScreamParam, true);
        ScreamStarted?.Invoke(this);
        if (eyeFire != null)
            foreach (var ps in eyeFire)
                if (ps != null && screamEyeBurst > 0)
                    ps.Emit(screamEyeBurst);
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

    private void StartStomp()
    {
        state = State.StompWindup;
        stateTimer = stompWindup;
        slamTimer = slamCooldown * cooldownScale;
        StopMoving();
        SetAnimRate(StompRateParam, stompClipLength * stompImpactFraction / Mathf.Max(0.05f, stompWindup));
        SetAnim(StompParam, true);
    }

    /// <summary>
    /// True once the Stomp clip has reached its impact frame (the pose last rendered has the foot on the floor), so
    /// sound, dust, shake and circle land with the foot, not with a separate timer. No Animator = timer only.
    /// </summary>
    private bool StompPoseLanded()
    {
        if (animator == null || !animator.isActiveAndEnabled || animator.runtimeAnimatorController == null)
            return stateTimer <= 0f;
        AnimatorStateInfo info = animator.IsInTransition(0) ? animator.GetNextAnimatorStateInfo(0) : animator.GetCurrentAnimatorStateInfo(0);
        return info.shortNameHash == StompState && info.normalizedTime >= stompImpactFraction;
    }

    /// <summary>Foot hits the floor: dust ring + big shake + stomp sound, the circle appears on the player's spot.</summary>
    private void StompLands()
    {
        Footfall(footR, stompDustCount, stompShake);
        StompLanded?.Invoke(this);
        state = State.SlamTelegraph;
        stateTimer = slamTelegraph;
        slamCenter = target.position;
        slamCenter.y = transform.position.y + 0.05f;
        ShowSlamMarker(true);
    }

    private void Slam()
    {
        if (lava != null)
            lava.Play(slamCenter, slamRadius);
        else if (ExplosionPool.Instance != null)
            ExplosionPool.Instance.Play(slamCenter, slamRadius);
        LavaErupted?.Invoke(this);
        Shake(slamCenter, lavaShake);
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
        SetEyeGlow(0f);
        ShowSlamMarker(false);
        SetAnim(StompParam, false);
        SetAnim(ScreamParam, false);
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
            // Marker children are modelled at slamRadius: cancel the boss scale so world size = slamRadius.
            Vector3 s = transform.lossyScale;
            slamMarker.localScale = new Vector3(1f / s.x, 1f / s.y, 1f / s.z);
            if (slamFill != null)
                slamFill.localScale = new Vector3(0f, 1f, 0f);
        }
    }

    private void SetAnim(int param, bool on)
    {
        if (animator != null && animator.isActiveAndEnabled && animator.runtimeAnimatorController != null)
            animator.SetBool(param, on);
    }

    private void SetAnimRate(int param, float rate)
    {
        if (animator != null && animator.isActiveAndEnabled && animator.runtimeAnimatorController != null)
            animator.SetFloat(param, rate);
    }

    /// <summary>Eye emission x lerp(1, eyeGlowBoost, k). Per-material block only while k > 0 (SRP Batcher).</summary>
    private void SetEyeGlow(float k)
    {
        if (eyes == null)
            return;
        if (k <= 0f)
        {
            if (!eyesGlowing)
                return;
            eyesGlowing = false;
            eyeGlow = 0f;
            foreach (var e in eyes)
                if (e != null)
                    e.SetPropertyBlock(null, 0);
            return;
        }
        eyesGlowing = true;
        eyeGlow = k;
        eyeBlock.SetColor(EmissionColorProp, eyeColor * Mathf.Lerp(1f, eyeGlowBoost, eyeGlow));
        foreach (var e in eyes)
            if (e != null)
                e.SetPropertyBlock(eyeBlock, 0);
    }
}
