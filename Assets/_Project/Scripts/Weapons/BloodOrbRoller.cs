using UnityEngine;

/// <summary>
/// Blood Chalice orb visuals. The pooled <see cref="Projectile"/> flies straight at fire height;
/// this puts the visual ball on the floor and rolls it (core turns by distance / radius), spins the
/// sloshing outer shell around a wobbling tilted axis, squashes + jiggles the ball like liquid,
/// paints a smear on the floor (<see cref="BloodSmearEmitter"/>, fades after a few seconds) and
/// flings droplets off the spinning surface (<see cref="BloodTrailEmitter"/>, land as splats).
/// The ball swells out of the chalice at launch, shrinks near the end of its range and bursts
/// into a splash when the projectile is released. Hit detection stays in <see cref="Projectile"/>.
/// </summary>
[RequireComponent(typeof(Projectile))]
public class BloodOrbRoller : MonoBehaviour
{
    [Header("Parts")]
    [Tooltip("Positioned + squashed on the floor; parent of Core, Shell and Orbiters.")]
    [SerializeField] private Transform visual;
    [Tooltip("Rolls with the distance travelled.")]
    [SerializeField] private Transform core;
    [Tooltip("Sloshing fluid sheet, spins faster than the roll.")]
    [SerializeField] private Transform shell;
    [SerializeField] private BloodTrailEmitter dropletEmitterPrefab;
    [SerializeField] private BloodSmearEmitter smearEmitterPrefab;

    [Header("Shape")]
    [Tooltip("Ball flattens on the floor by this fraction.")]
    [SerializeField] private float squash = 0.07f;
    [SerializeField] private float jiggle = 0.045f;
    [SerializeField] private float jiggleSpeed = 9f;
    [Tooltip("Metres at launch over which the ball swells from half size.")]
    [SerializeField] private float growDistance = 0.8f;
    [Tooltip("Metres before the end of its range over which the ball shrinks.")]
    [SerializeField] private float shrinkDistance = 1.5f;
    [SerializeField] private float endSize = 0.45f;

    [Header("Shell spin")]
    [Tooltip("Shell spin = roll rate x this + base spin.")]
    [SerializeField] private float shellRollFactor = 1.5f;
    [Tooltip("Degrees per second added to the shell spin.")]
    [SerializeField] private float shellBaseSpin = 120f;
    [Tooltip("Max tilt of the shell spin axis away from the roll axis (degrees).")]
    [SerializeField] private float shellTilt = 30f;

    [Header("Floor smear")]
    [SerializeField] private float smearSpacing = 0.12f;
    [Tooltip("Stamp size as a fraction of the ball diameter.")]
    [SerializeField] private Vector2 smearWidth = new(0.6f, 0.9f);
    [SerializeField] private Vector2 smearLifetime = new(3.5f, 5f);
    [SerializeField] private float smearHeight = 0.015f;
    [SerializeField] private Color smearDark = new(0.22f, 0.0f, 0.015f, 0.75f);
    [SerializeField] private Color smearBright = new(0.45f, 0.02f, 0.03f, 0.85f);

    [Header("Droplets")]
    [SerializeField] private float dropsPerMeter = 3.5f;
    [SerializeField] private Vector2 dropSize = new(0.06f, 0.14f);
    [SerializeField] private Vector2 dropLifetime = new(0.5f, 0.9f);
    [Tooltip("Part of the surface speed the droplets keep.")]
    [SerializeField] private float dropFling = 0.45f;
    [SerializeField] private Color dropDark = new(0.35f, 0.0f, 0.02f, 1f);
    [SerializeField] private Color dropBright = new(0.7f, 0.03f, 0.05f, 1f);

    [Header("End splash")]
    [SerializeField] private int splashDrops = 26;
    [SerializeField] private int splashStamps = 7;
    [SerializeField] private Vector2 splashSpeed = new(1.5f, 4f);

    private Projectile projectile;
    private Vector3 visualBaseScale;
    private Quaternion shellAxis = Quaternion.identity;
    private Vector3 lastPosition;
    private float floorY;
    private float travelled;
    private float rollAngle;
    private float shellAngle;
    private float smearAccumulator;
    private float dropAccumulator;
    private float phase;
    private float radius;
    private bool fresh;

    private void Awake()
    {
        projectile = GetComponent<Projectile>();
        if (visual != null)
            visualBaseScale = visual.localScale;
        // Runs during pool prewarm at load: the shared emitters exist before the first shot.
        BloodTrailEmitter.Ensure(dropletEmitterPrefab);
        BloodSmearEmitter.Ensure(smearEmitterPrefab);
    }

    private void OnEnable()
    {
        // Launch() places the projectile before activating it, but initialise on the first frame anyway.
        fresh = true;
    }

    private void OnDisable()
    {
        // Pool release (range end, wall). Prewarm and scene unload never moved the ball.
        if (!fresh && travelled > 0.3f && gameObject.scene.isLoaded)
            Splash();
        fresh = true;
    }

    private void LateUpdate()
    {
        if (visual == null)
            return;
        float dt = Time.deltaTime;
        Vector3 position = transform.position;

        if (fresh)
        {
            fresh = false;
            Transform owner = projectile.Owner;
            floorY = owner != null ? owner.position.y : position.y - 0.8f;
            lastPosition = position;
            travelled = 0f;
            rollAngle = Random.Range(0f, 360f);
            shellAngle = Random.Range(0f, 360f);
            phase = Random.Range(0f, 10f);
            smearAccumulator = smearSpacing; // first stamp right away
            dropAccumulator = 0f;
        }

        Vector3 delta = position - lastPosition;
        delta.y = 0f;
        float moved = delta.magnitude;
        lastPosition = position;
        travelled += moved;

        // Size: swell out of the chalice, shrink at the end of the range.
        float grow = Mathf.Lerp(0.5f, 1f, Smooth01(travelled / Mathf.Max(0.01f, growDistance)));
        float shrink = Mathf.Lerp(endSize, 1f, Smooth01(projectile.DistanceLeft / Mathf.Max(0.01f, shrinkDistance)));
        float k = grow * shrink;

        float t = Time.time;
        float wob = Mathf.Sin(t * jiggleSpeed + phase) * jiggle;
        float flat = squash + wob;
        visual.localScale = new Vector3(visualBaseScale.x * k * (1f + flat), visualBaseScale.y * k * (1f - flat),
                                        visualBaseScale.z * k * (1f + flat * 0.6f));

        radius = 0.5f * visualBaseScale.x * k * transform.lossyScale.x;
        Vector3 center = new(position.x, floorY + radius * (1f - flat), position.z);
        visual.position = center;

        // Roll: distance / radius around the local right axis (front dips toward the floor).
        float rollStep = radius > 0.001f ? moved / radius * Mathf.Rad2Deg : 0f;
        rollAngle = Mathf.Repeat(rollAngle + rollStep, 360f);
        if (core != null)
            core.localRotation = Quaternion.AngleAxis(rollAngle, Vector3.right);

        if (shell != null)
        {
            shellAngle = Mathf.Repeat(shellAngle + rollStep * shellRollFactor + shellBaseSpin * dt, 360f);
            // Spin axis = roll axis (local right), tilted by a slow wobble so the sheets slosh.
            Vector3 axis = Quaternion.Euler(Mathf.Sin(t * 1.3f + phase) * shellTilt, 0f,
                                            Mathf.Cos(t * 0.9f + phase) * shellTilt) * Vector3.right;
            shellAxis = Quaternion.FromToRotation(Vector3.up, axis);
            shell.localRotation = shellAxis * Quaternion.AngleAxis(shellAngle, Vector3.up);
        }

        if (moved <= 0f || dt <= 0f)
            return;

        // Floor smear.
        BloodSmearEmitter smear = BloodSmearEmitter.Instance;
        if (smear != null)
        {
            smearAccumulator += moved;
            Vector3 right = transform.right;
            while (smearAccumulator >= smearSpacing)
            {
                smearAccumulator -= smearSpacing;
                Vector3 back = delta.normalized * smearAccumulator; // place stamps along the step
                Vector3 p = new(position.x, floorY + smearHeight, position.z);
                p -= back;
                p += right * Random.Range(-0.08f, 0.08f) * radius;
                smear.Emit(p, 2f * radius * Random.Range(smearWidth.x, smearWidth.y), Random.Range(0f, 360f),
                           Random.Range(smearLifetime.x, smearLifetime.y), Color.Lerp(smearDark, smearBright, Random.value));
            }
        }

        // Droplets flung off the spinning surface.
        BloodTrailEmitter drops = BloodTrailEmitter.Instance;
        if (drops != null)
        {
            dropAccumulator += moved * dropsPerMeter;
            float surfaceSpeed = moved / dt;
            Vector3 rollAxis = transform.right;
            while (dropAccumulator >= 1f)
            {
                dropAccumulator -= 1f;
                Vector3 dir = Random.onUnitSphere;
                dir.y = Mathf.Abs(dir.y) * 0.8f + 0.2f; // upper half: lower half is on the floor
                dir.Normalize();
                Vector3 tangent = Vector3.Cross(rollAxis, dir); // surface motion of a ball rolling forward
                Vector3 velocity = tangent * surfaceSpeed * dropFling
                                   + new Vector3(Random.Range(-0.6f, 0.6f), Random.Range(0.8f, 2.2f), Random.Range(-0.6f, 0.6f));
                drops.Emit(center + dir * radius, velocity, Random.Range(dropSize.x, dropSize.y),
                           Random.Range(dropLifetime.x, dropLifetime.y), Color.Lerp(dropDark, dropBright, Random.value));
            }
        }
    }

    /// <summary>Ball bursts: droplets spray out and a pool of blood splashes on the floor.</summary>
    private void Splash()
    {
        Vector3 position = transform.position;
        float r = Mathf.Max(radius, 0.2f);
        Vector3 center = new(position.x, floorY + r, position.z);

        BloodTrailEmitter drops = BloodTrailEmitter.Instance;
        if (drops != null)
        {
            for (int i = 0; i < splashDrops; i++)
            {
                Vector3 dir = Random.onUnitSphere;
                dir.y = Mathf.Abs(dir.y);
                Vector3 velocity = dir * Random.Range(splashSpeed.x, splashSpeed.y) + Vector3.up * Random.Range(0.5f, 2f);
                drops.Emit(center + dir * r * 0.6f, velocity, Random.Range(dropSize.x, dropSize.y * 1.3f),
                           Random.Range(dropLifetime.x, dropLifetime.y * 1.2f), Color.Lerp(dropDark, dropBright, Random.value));
            }
        }

        BloodSmearEmitter smear = BloodSmearEmitter.Instance;
        if (smear != null)
        {
            Vector3 floor = new(position.x, floorY + smearHeight, position.z);
            smear.Emit(floor, r * 3.2f, Random.Range(0f, 360f), smearLifetime.y, smearDark);
            for (int i = 0; i < splashStamps; i++)
            {
                Vector2 off = Random.insideUnitCircle * r * 1.8f;
                smear.Emit(floor + new Vector3(off.x, 0f, off.y), r * Random.Range(0.6f, 1.3f), Random.Range(0f, 360f),
                           Random.Range(smearLifetime.x, smearLifetime.y), Color.Lerp(smearDark, smearBright, Random.value));
            }
        }
    }

    private static float Smooth01(float x)
    {
        x = Mathf.Clamp01(x);
        return x * x * (3f - 2f * x);
    }
}
