using UnityEngine;

/// <summary>
/// Sheds blood droplets from a flying scythe slash: a burst on launch, then a number per metre
/// travelled, from random points on the crescent (biased to the trailing edge). Droplets get part
/// of the slash velocity plus a random spray and fly through <see cref="BloodTrailEmitter"/>.
/// </summary>
public class BloodSlashTrail : MonoBehaviour
{
    [SerializeField] private BloodTrailEmitter emitterPrefab;
    [SerializeField] private float dropsPerMeter = 7f;
    [SerializeField] private int launchBurst = 10;
    [SerializeField] private Vector2 sizeRange = new(0.03f, 0.075f);
    [SerializeField] private Vector2 lifetimeRange = new(0.55f, 0.95f);
    [Tooltip("Part of the slash velocity the droplets keep.")]
    [SerializeField] private float inheritVelocity = 0.18f;
    [Tooltip("Random sideways speed (m/s).")]
    [SerializeField] private float spray = 1.3f;
    [Tooltip("Random upward speed (m/s), min..max.")]
    [SerializeField] private Vector2 upSpeed = new(0.3f, 2.2f);
    [SerializeField] private Color darkBlood = new(0.3f, 0.0f, 0.02f, 1f);
    [SerializeField] private Color brightBlood = new(0.6f, 0.02f, 0.04f, 1f);

    private Vector3 lastPosition;
    private float accumulator;
    private bool justLaunched;

    private void Awake()
    {
        // Runs during pool prewarm at load: the shared emitter exists before the first shot.
        BloodTrailEmitter.Ensure(emitterPrefab);
    }

    private void OnEnable()
    {
        lastPosition = transform.position;
        accumulator = 0f;
        justLaunched = true;
    }

    private void LateUpdate()
    {
        BloodTrailEmitter emitter = BloodTrailEmitter.Instance;
        float dt = Time.deltaTime;
        if (emitter == null || dt <= 0f)
            return;

        Vector3 position = transform.position;
        Vector3 delta = position - lastPosition;
        lastPosition = position;
        Vector3 velocity = delta / dt;

        if (justLaunched)
        {
            justLaunched = false;
            for (int i = 0; i < launchBurst; i++)
                EmitOne(emitter, velocity);
        }

        accumulator += delta.magnitude * dropsPerMeter;
        while (accumulator >= 1f)
        {
            accumulator -= 1f;
            EmitOne(emitter, velocity);
        }
    }

    private void EmitOne(BloodTrailEmitter emitter, Vector3 slashVelocity)
    {
        float t = Random.Range(0.08f, 0.92f);
        float across = Random.value * Random.value; // mostly from the trailing edge
        Vector3 point = transform.TransformPoint(CrescentMesh.SamplePoint(t, across));
        Vector3 velocity = slashVelocity * inheritVelocity
                           + new Vector3(Random.Range(-spray, spray), Random.Range(upSpeed.x, upSpeed.y), Random.Range(-spray, spray));
        float scale = transform.lossyScale.x;
        emitter.Emit(point, velocity, Random.Range(sizeRange.x, sizeRange.y) * scale,
                     Random.Range(lifetimeRange.x, lifetimeRange.y), Color.Lerp(darkBlood, brightBlood, Random.value));
    }
}
