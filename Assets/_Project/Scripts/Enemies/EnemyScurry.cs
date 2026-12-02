using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Cheap run motion for a static (baked) enemy model: hops, leans forward and sways while the parent
/// NavMeshAgent moves, settles when it stops. Sits on the model child, so the root, collider and
/// agent never move. One transform write per frame, no Animator.
/// </summary>
public class EnemyScurry : MonoBehaviour
{
    [Tooltip("Hops per second at full speed.")]
    [SerializeField] private float hopRate = 4.5f;
    [Tooltip("Hop height (m) at full speed.")]
    [SerializeField] private float hopHeight = 0.12f;
    [Tooltip("Forward lean (deg) at full speed.")]
    [SerializeField] private float leanAngle = 12f;
    [Tooltip("Body rock per hop (deg): nose dips on landing.")]
    [SerializeField] private float rockAngle = 6f;
    [Tooltip("Side sway (deg) per stride.")]
    [SerializeField] private float swayAngle = 5f;
    [Tooltip("Speed (m/s) that counts as full speed.")]
    [SerializeField] private float fullSpeed = 4f;

    private NavMeshAgent agent;
    private Vector3 basePosition;
    private Quaternion baseRotation;
    private float phase;
    private float speed01;

    private void Awake()
    {
        agent = GetComponentInParent<NavMeshAgent>();
        basePosition = transform.localPosition;
        baseRotation = transform.localRotation;
    }

    private void OnEnable()
    {
        // Pooled: random phase so a crowd does not hop in step.
        phase = Random.value * Mathf.PI * 2f;
        speed01 = 0f;
    }

    private void Update()
    {
        float target = agent != null && agent.enabled ? Mathf.Clamp01(agent.velocity.magnitude / fullSpeed) : 0f;
        float dt = Time.deltaTime;
        speed01 = Mathf.MoveTowards(speed01, target, dt * 4f);
        phase += dt * hopRate * Mathf.PI * Mathf.Lerp(0.4f, 1f, speed01);

        float hop = Mathf.Abs(Mathf.Sin(phase));
        float pitch = speed01 * (leanAngle + rockAngle * (0.5f - hop));
        float roll = speed01 * swayAngle * Mathf.Sin(phase * 0.5f);
        transform.localPosition = basePosition + Vector3.up * (hop * hopHeight * speed01);
        transform.localRotation = baseRotation * Quaternion.Euler(pitch, 0f, roll);
    }
}
