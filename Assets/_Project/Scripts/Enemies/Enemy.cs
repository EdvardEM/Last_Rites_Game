using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Pool;

/// <summary>
/// Pooled enemy. Chases the target with a NavMeshAgent, re-pathing on a
/// staggered timer instead of every frame. Contact damage is read by the
/// player's PlayerContactSensor. Flashes white when hit.
/// Subclasses (BloaterEnemy, ...) hook OnSpawned / Update / Die.
/// Elites (EliteDirector): more HP + damage, bigger, glowing material variants; reset on next Spawn.
/// Knockback: a hit's push (m/s) slides the enemy back along the NavMesh (agent.Move) over knockbackTime,
/// slowing linearly to 0 (distance = push x knockbackTime / 2), and it stops walking meanwhile (stagger).
/// x (1 - EnemyData.knockbackResist). Runs in Update, so states that skip base.Update (fuse, dash) ignore it.
/// </summary>
[RequireComponent(typeof(NavMeshAgent))]
public class Enemy : MonoBehaviour
{
    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

    [SerializeField] private Color hitFlashColor = Color.white;
    [SerializeField] private float hitFlashDuration = 0.08f;
    [Tooltip("Seconds a knockback push lasts (slows to 0). Push distance = knockback (m/s) x this / 2.")]
    [SerializeField] private float knockbackTime = 0.2f;
    [Tooltip("Cap on stacked push speed (m/s), so many hits in one frame never fling an enemy.")]
    [SerializeField] private float maxKnockbackSpeed = 14f;

    protected NavMeshAgent agent;
    protected Renderer[] renderers;
    private MaterialPropertyBlock flashBlock;
    private bool flashing;
    private float flashTimer;

    protected EnemyData data;
    protected Transform target;
    protected EnemySpawner owner;
    private IObjectPool<Enemy> pool;
    private float repathTimer;
    private float health;
    protected float damageMultiplier = 1f;
    protected float healthMultiplier = 1f;
    private Vector3 spawnScale = Vector3.one;
    private Material[][] originalMaterials;
    private Material[][] eliteMaterials;
    private Vector3 knockVelocity; // push speed at the start of the current push
    private float knockTimer;

    /// <summary>Elite: drops a relic chest on death (EliteDirector).</summary>
    public bool IsElite { get; private set; }
    /// <summary>Boss enemy (Archfiend). Artifact of Slaying hits it harder.</summary>
    public virtual bool IsBoss => false;

    public EnemyData Data => data;
    public bool IsAlive { get; private set; }
    public float Health => health;
    /// <summary>HP at spawn (base x multipliers). HP bars use Health / MaxHealth.</summary>
    public float MaxHealth { get; private set; } = 1f;
    /// <summary>Read by PlayerContactSensor each overlap. Subclasses may raise it during an attack (Hellknight dash).</summary>
    public virtual float ContactDamage => data != null ? data.contactDamage * damageMultiplier : 0f;

    protected virtual void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        renderers = GetComponentsInChildren<Renderer>();
        spawnScale = transform.localScale;
        flashBlock = new MaterialPropertyBlock();
        flashBlock.SetColor(BaseColorId, hitFlashColor);
    }

    /// <summary>Called by the spawner after the object is placed and activated.</summary>
    public void Spawn(EnemyData enemyData, Transform chaseTarget, EnemySpawner spawner, IObjectPool<Enemy> ownerPool,
                      float healthMultiplier = 1f, float damageMult = 1f)
    {
        data = enemyData;
        target = chaseTarget;
        owner = spawner;
        pool = ownerPool;
        health = data.maxHealth * healthMultiplier;
        MaxHealth = health;
        this.healthMultiplier = healthMultiplier;
        damageMultiplier = damageMult;
        IsAlive = true;

        agent.Warp(transform.position);
        agent.speed = data.moveSpeed;
        agent.isStopped = false;

        // Random offset spreads SetDestination calls across frames.
        repathTimer = Random.Range(0f, data.repathInterval);
        // Random priority helps crowds flow instead of locking up.
        agent.avoidancePriority = Random.Range(30, 70);

        flashTimer = 0f;
        SetFlash(false);
        knockTimer = 0f;
        knockVelocity = Vector3.zero;
        ClearElite();
        OnSpawned();
    }

    /// <summary>
    /// Turn this freshly spawned enemy into an elite: HP / contact damage x the multipliers, scaled up,
    /// renderers swapped to glowing variants (shared per base material, so the SRP Batcher still batches).
    /// </summary>
    public void MakeElite(float healthMult, float damageMult, float scale, EliteDirector look)
    {
        if (!IsAlive || IsElite)
            return;
        IsElite = true;
        health *= healthMult;
        MaxHealth = health;
        healthMultiplier *= healthMult;
        damageMultiplier *= damageMult;
        transform.localScale = spawnScale * scale;

        if (look == null)
            return;
        if (originalMaterials == null)
        {
            originalMaterials = new Material[renderers.Length][];
            eliteMaterials = new Material[renderers.Length][];
            for (int i = 0; i < renderers.Length; i++)
            {
                originalMaterials[i] = renderers[i].sharedMaterials;
                eliteMaterials[i] = new Material[originalMaterials[i].Length];
                for (int m = 0; m < originalMaterials[i].Length; m++)
                    eliteMaterials[i][m] = look.EliteMaterial(originalMaterials[i][m]);
            }
        }
        for (int i = 0; i < renderers.Length; i++)
            renderers[i].sharedMaterials = eliteMaterials[i];
    }

    private void ClearElite()
    {
        if (!IsElite)
            return;
        IsElite = false;
        transform.localScale = spawnScale;
        if (originalMaterials != null)
            for (int i = 0; i < renderers.Length; i++)
                renderers[i].sharedMaterials = originalMaterials[i];
    }

    /// <summary>Where to walk on each re-path. Default: straight at the target.</summary>
    protected virtual Vector3 GetDestination() => target.position;

    /// <summary>Per-type reset after Spawn() set the shared state.</summary>
    protected virtual void OnSpawned() { }

    /// <summary>Fades the white hit flash. Subclasses that skip base.Update() call this.</summary>
    protected void TickFlash()
    {
        if (flashTimer > 0f)
        {
            flashTimer -= Time.deltaTime;
            if (flashTimer <= 0f)
                SetFlash(false);
        }
    }

    protected virtual void Update()
    {
        TickFlash();

        if (!IsAlive || target == null)
            return;

        TickKnockback();

        repathTimer -= Time.deltaTime;
        if (repathTimer <= 0f)
        {
            repathTimer += data.repathInterval;
            // Far-recycle check rides on the staggered re-path timer: no extra per-frame cost.
            if (owner != null && (transform.position - target.position).sqrMagnitude > owner.RecycleDistanceSqr)
                owner.Recycle(this);
            agent.SetDestination(GetDestination());
        }
    }

    /// <param name="knockback">World-space push (m/s at the start of the push, see knockbackTime).</param>
    /// <returns>HP actually removed (overkill not counted). Weapon damage stats use it.</returns>
    public float TakeDamage(float amount, Vector3 knockback = default)
    {
        if (!IsAlive || amount <= 0f)
            return 0f;

        float dealt = Mathf.Min(amount, health);
        health -= amount;
        if (health <= 0f)
        {
            Die();
            return dealt;
        }

        float push = 1f - data.knockbackResist;
        if (push > 0f && knockback.sqrMagnitude > 0f)
        {
            // Stack onto what is left of the current push, then restart the slow-down.
            Vector3 left = knockTimer > 0f ? knockVelocity * (knockTimer / knockbackTime) : Vector3.zero;
            knockVelocity = Vector3.ClampMagnitude(left + new Vector3(knockback.x, 0f, knockback.z) * push, maxKnockbackSpeed);
            knockTimer = knockbackTime;
        }

        flashTimer = hitFlashDuration;
        SetFlash(true);
        return dealt;
    }

    /// <summary>Slides the enemy back while a push lasts; walking stops meanwhile. Called from Update.</summary>
    protected void TickKnockback()
    {
        if (knockTimer <= 0f)
            return;
        float dt = Time.deltaTime;
        float k = knockTimer / knockbackTime; // 1 -> 0
        knockTimer -= dt;
        if (!agent.isOnNavMesh)
            return;
        agent.velocity = Vector3.zero;
        agent.Move(knockVelocity * (k * dt)); // NavMesh bound: walls and pillars stop it
    }

    protected virtual void Die()
    {
        IsAlive = false;
        if (owner != null)
            owner.NotifyKilled(this);
        // M6/M7: death VFX.
        Despawn();
    }

    /// <summary>Teleport to a new point (far-enemy recycle). Keeps HP.</summary>
    public void Relocate(Vector3 point)
    {
        agent.Warp(point);
    }

    /// <summary>Return to pool without dying (e.g. far-enemy recycle).</summary>
    public void Despawn()
    {
        IsAlive = false;
        if (pool != null)
            pool.Release(this);
        else
            gameObject.SetActive(false);
    }

    /// <summary>
    /// Sets the property block only while flashing and clears it after. Renderers that keep
    /// a property block drop out of the SRP Batcher and draw on the slow path.
    /// </summary>
    private void SetFlash(bool on)
    {
        if (flashing == on)
            return;
        flashing = on;
        for (int i = 0; i < renderers.Length; i++)
            renderers[i].SetPropertyBlock(on ? flashBlock : null);
    }
}
