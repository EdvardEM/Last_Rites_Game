using UnityEngine;

/// <summary>
/// Hexfire Caster (Enemies.md 4.3). Walks in until within maxRange of the player, then holds
/// its ground (never retreats, even if the player closes in). Always faces the player. With line of sight
/// and the player in fire range: hands glow for the telegraph, then a fireball flies at the
/// player's position at release time (dodge by moving).
/// </summary>
public class CasterEnemy : Enemy
{
    private static readonly int BaseColorProp = Shader.PropertyToID("_BaseColor");
    private static readonly int EmissionColorProp = Shader.PropertyToID("_EmissionColor");
    private static readonly int CastParam = Animator.StringToHash("Cast");
    private static readonly int CastRateParam = Animator.StringToHash("CastRate");

    [Header("Spacing (m)")]
    [Tooltip("Stops walking once this close to the player.")]
    [SerializeField] private float maxRange = 10f;
    [SerializeField] private float turnSpeed = 540f;

    [Header("Attack")]
    [SerializeField] private float fireRange = 13f;
    [SerializeField] private float cooldown = 3f;
    [SerializeField] private float telegraphTime = 0.5f;
    [SerializeField] private float fireballSpeed = 6f;
    [Tooltip("x run damage multiplier.")]
    [SerializeField] private float fireballDamage = 8f;
    [SerializeField] private float fireballRange = 20f;
    [Tooltip("Blocks line of sight (pillars, walls).")]
    [SerializeField] private LayerMask sightMask = 1 << 12;

    [Header("Visuals")]
    [SerializeField] private Transform muzzle;
    [SerializeField] private Renderer[] hands;
    [ColorUsage(false, true)] [SerializeField] private Color handGlow = new(4f, 1.4f, 0.3f);
    [Tooltip("Renderers whose flames flare while charging (emission x flameBoost). Optional.")]
    [SerializeField] private Renderer[] castGlow;
    [Tooltip("Emission colour of the flame material (same as on the material). Black = no flare.")]
    [ColorUsage(false, true)] [SerializeField] private Color flameColor = Color.black;
    [SerializeField] private float flameBoost = 3f;
    [Tooltip("Length (s) of the model's Cast clip: the Animator plays it over telegraphTime.")]
    [SerializeField] private float castClipLength = 0.5f;

    private MaterialPropertyBlock glowBlock;
    private Color handBaseColor = Color.black;
    private PlayerHealth playerHealth;
    private float cooldownTimer;
    private bool telegraphing;
    private float telegraphTimer;
    private bool glowing;
    private MaterialPropertyBlock flameBlock;
    private bool flaring;
    // Per castGlow renderer: material slots that are flames (emissive in the original material). The flare block
    // goes on those slots only: elite material copies switch emission on for every slot, so a renderer-wide
    // _EmissionColor would make the whole body glow white.
    private int[][] flameSlots;
    private Animator animator;

    public bool IsTelegraphing => telegraphing;

    protected override void Awake()
    {
        base.Awake();
        glowBlock = new MaterialPropertyBlock();
        flameBlock = new MaterialPropertyBlock();
        animator = GetComponentInChildren<Animator>();
        CacheFlameSlots();
        if (hands != null && hands.Length > 0 && hands[0] != null && hands[0].sharedMaterial != null
            && hands[0].sharedMaterial.HasProperty(BaseColorProp))
            handBaseColor = hands[0].sharedMaterial.GetColor(BaseColorProp);
    }

    protected override void OnSpawned()
    {
        agent.updateRotation = false;
        telegraphing = false;
        cooldownTimer = Random.Range(1f, cooldown); // desync a wave of casters
        SetGlow(false);
        SetCastAnim(false);
        if (playerHealth == null || playerHealth.transform != target)
            playerHealth = target != null ? target.GetComponent<PlayerHealth>() : null;
    }

    protected override Vector3 GetDestination()
    {
        Vector3 to = target.position - transform.position;
        to.y = 0f;
        return to.sqrMagnitude > maxRange * maxRange ? target.position : transform.position; // hold, never retreat
    }

    protected override void Update()
    {
        base.Update();
        if (!IsAlive || target == null)
            return;

        float dt = Time.deltaTime;
        Vector3 to = target.position - transform.position;
        to.y = 0f;
        if (to.sqrMagnitude > 0.0001f)
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(to, Vector3.up), turnSpeed * dt);

        if (telegraphing)
        {
            telegraphTimer -= dt;
            if (telegraphTimer <= 0f)
            {
                telegraphing = false;
                SetGlow(false);
                SetCastAnim(false);
                cooldownTimer = cooldown;
                Fire();
            }
            return;
        }

        cooldownTimer -= dt;
        if (cooldownTimer > 0f)
            return;

        if (to.sqrMagnitude <= fireRange * fireRange && HasLineOfSight())
        {
            telegraphing = true;
            telegraphTimer = telegraphTime;
            SetCastAnim(true);
        }
        else
        {
            cooldownTimer = 0.25f; // re-check soon, cheap
        }
    }

    private void LateUpdate()
    {
        // After the base hit flash, so the glow wins while charging.
        if (!IsAlive || !telegraphing)
            return;
        float t = 1f - Mathf.Clamp01(telegraphTimer / telegraphTime);
        glowBlock.SetColor(BaseColorProp, Color.Lerp(handBaseColor, handGlow, t));
        flameBlock.SetColor(EmissionColorProp, flameColor * Mathf.Lerp(1f, flameBoost, t));
        SetGlow(true);
    }

    private Vector3 MuzzlePosition => muzzle != null ? muzzle.position : transform.position + Vector3.up * 1.1f;

    private bool HasLineOfSight()
    {
        Vector3 eye = MuzzlePosition;
        Vector3 aim = target.position + Vector3.up * 1f;
        return !Physics.Linecast(eye, aim, sightMask, QueryTriggerInteraction.Ignore);
    }

    private void Fire()
    {
        if (EnemyProjectilePool.Instance == null)
            return;
        Vector3 from = MuzzlePosition;
        Vector3 dir = target.position - from;
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.0001f)
            dir = transform.forward;
        EnemyProjectilePool.Instance.Fire(from, dir, fireballSpeed, fireballDamage * damageMultiplier, fireballRange, playerHealth);
    }

    protected override void Die()
    {
        telegraphing = false;
        SetGlow(false);
        SetCastAnim(false);
        base.Die();
    }

    /// <summary>Model raises its hands and grows the flame while charging (Animator bool "Cast", optional).</summary>
    private void SetCastAnim(bool on)
    {
        if (animator == null || !animator.isActiveAndEnabled || animator.runtimeAnimatorController == null)
            return;
        animator.SetFloat(CastRateParam, castClipLength / Mathf.Max(0.05f, telegraphTime));
        animator.SetBool(CastParam, on);
    }

    /// <summary>Hands tint (_BaseColor) and flames flare (_EmissionColor) through property blocks, only while charging.</summary>
    private void SetGlow(bool on)
    {
        if (!on && !glowing)
            return;
        glowing = on;
        if (hands != null)
            for (int i = 0; i < hands.Length; i++)
                if (hands[i] != null)
                    hands[i].SetPropertyBlock(on ? glowBlock : null);
        bool flare = on && castGlow != null && flameColor.maxColorComponent > 0f;
        if (!flare && !flaring)
            return;
        flaring = flare;
        if (flameSlots == null)
            return;
        for (int i = 0; i < castGlow.Length; i++)
        {
            if (castGlow[i] == null)
                continue;
            foreach (int slot in flameSlots[i])
                castGlow[i].SetPropertyBlock(flare ? flameBlock : null, slot);
        }
    }

    /// <summary>Runs in Awake, before any elite swap: only the flame material has the _EMISSION keyword then.</summary>
    private void CacheFlameSlots()
    {
        if (castGlow == null)
            return;
        flameSlots = new int[castGlow.Length][];
        var slots = new System.Collections.Generic.List<int>();
        for (int i = 0; i < castGlow.Length; i++)
        {
            slots.Clear();
            if (castGlow[i] != null)
            {
                Material[] mats = castGlow[i].sharedMaterials;
                for (int m = 0; m < mats.Length; m++)
                    if (mats[m] != null && mats[m].IsKeywordEnabled("_EMISSION"))
                        slots.Add(m);
            }
            flameSlots[i] = slots.ToArray();
        }
    }
}
