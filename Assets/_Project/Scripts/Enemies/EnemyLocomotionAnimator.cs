using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Feeds the parent NavMeshAgent's speed to an enemy Animator: "Speed" 0..1 blends idle to run/crawl,
/// "Rate" speeds the cycle up or down with the actual move speed. Pooled: each spawn starts at a random
/// point of the cycle so a crowd does not move in step.
/// </summary>
[RequireComponent(typeof(Animator))]
public class EnemyLocomotionAnimator : MonoBehaviour
{
    private static readonly int SpeedId = Animator.StringToHash("Speed");
    private static readonly int RateId = Animator.StringToHash("Rate");
    private static readonly int LocomotionId = Animator.StringToHash("Locomotion");

    [Tooltip("Agent speed (m/s) that plays the run/crawl clip at normal rate.")]
    [SerializeField] private float fullSpeed = 4f;
    [Tooltip("Slowest / fastest cycle rate while moving.")]
    [SerializeField] private float minRate = 0.6f;
    [SerializeField] private float maxRate = 1.6f;
    [Tooltip("How fast idle <-> move blends (per second).")]
    [SerializeField] private float blendSpeed = 6f;

    private Animator animator;
    private NavMeshAgent agent;
    private float speed01;

    private void Awake()
    {
        animator = GetComponent<Animator>();
        agent = GetComponentInParent<NavMeshAgent>();
    }

    private void OnEnable()
    {
        speed01 = 0f;
        if (animator.runtimeAnimatorController != null)
            animator.Play(LocomotionId, 0, Random.value);
    }

    private void Update()
    {
        float speed = agent != null && agent.enabled ? agent.velocity.magnitude / fullSpeed : 0f;
        speed01 = Mathf.MoveTowards(speed01, Mathf.Clamp01(speed), Time.deltaTime * blendSpeed);
        animator.SetFloat(SpeedId, speed01);
        animator.SetFloat(RateId, Mathf.Lerp(1f, Mathf.Clamp(speed, minRate, maxRate), speed01));
    }
}
