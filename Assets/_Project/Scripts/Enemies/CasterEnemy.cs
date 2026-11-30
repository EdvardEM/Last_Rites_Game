using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Hexfire Caster (Enemies.md 4.3). Keeps minRange..maxRange from the player: walks in when
/// far, backs off when close, holds in between. Always faces the player. With line of sight
/// and the player in fire range: hands glow for the telegraph, then a fireball flies at the
/// player's position at release time (dodge by moving).
/// </summary>
public class CasterEnemy : Enemy
{
    private static readonly int BaseColorProp = Shader.PropertyToID("_BaseColor");

    [Header("Spacing (m)")]
    [SerializeField] private float minRange = 8f;
    [SerializeField] private float maxRange = 10f;
    [Tooltip("How far one back-off step walks.")]
    [SerializeField] private float backOffStep = 4f;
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

    private MaterialPropertyBlock glowBlock;
    private Color handBaseColor = Color.black;
    private PlayerHealth playerHealth;
    private float cooldownTimer;
    private bool telegraphing;
    private float telegraphTimer;
    private bool glowing;

    public bool IsTelegraphing => telegraphing;

    protected override void Awake()
    {
        base.Awake();
        glowBlock = new MaterialPropertyBlock();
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
        if (playerHealth == null || playerHealth.transform != target)
            playerHealth = target != null ? target.GetComponent<PlayerHealth>() : null;
    }

    protected override Vector3 GetDestination()
    {
        Vector3 to = target.position - transform.position;
        to.y = 0f;
        float dist = to.magnitude;

        if (dist > maxRange)
            return target.position;

        if (dist < minRange && dist > 0.01f)
        {
            Vector3 away = transform.position - to / dist * backOffStep;
            if (NavMesh.SamplePosition(away, out NavMeshHit hit, 2f, NavMesh.AllAreas))
                return hit.position;
        }
        return transform.position; // hold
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
        base.Die();
    }

    private void SetGlow(bool on)
    {
        if ((!on && !glowing) || hands == null)
            return;
        glowing = on;
        for (int i = 0; i < hands.Length; i++)
            if (hands[i] != null)
                hands[i].SetPropertyBlock(on ? glowBlock : null);
    }
}
