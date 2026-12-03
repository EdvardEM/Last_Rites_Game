using UnityEngine;

/// <summary>
/// The eye on a Cursed Grimoire book: darts to a new random glance every so often (quick saccade,
/// then holds), with a tiny tremble. Turns this transform; the eye shader looks along local +Y.
/// GC-free, no physics.
/// </summary>
public class GrimoireEye : MonoBehaviour
{
    [Tooltip("Max glance angle away from straight up (degrees).")]
    [SerializeField] private float maxAngle = 38f;
    [Tooltip("Seconds between glances, min..max.")]
    [SerializeField] private Vector2 holdTime = new(0.35f, 1.4f);
    [Tooltip("How fast the eye snaps to a new glance.")]
    [SerializeField] private float snap = 22f;
    [SerializeField] private float trembleDegrees = 1.5f;

    private Quaternion rest;
    private Quaternion target;
    private Quaternion current;
    private float timer;

    private void Awake()
    {
        rest = transform.localRotation;
    }

    private void OnEnable()
    {
        target = rest;
        current = rest;
        timer = Random.Range(holdTime.x, holdTime.y);
        transform.localRotation = rest;
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f)
            return;

        timer -= dt;
        if (timer <= 0f)
        {
            timer = Random.Range(holdTime.x, holdTime.y);
            Vector2 g = Random.insideUnitCircle * maxAngle;
            target = rest * Quaternion.Euler(g.x, 0f, g.y);
        }

        float t = Time.time * 37f;
        Quaternion tremble = Quaternion.Euler(Mathf.Sin(t) * trembleDegrees, 0f, Mathf.Cos(t * 1.3f) * trembleDegrees);
        current = Quaternion.Slerp(current, target, 1f - Mathf.Exp(-snap * dt));
        transform.localRotation = current * tremble; // tremble never feeds back into the glance
    }
}
