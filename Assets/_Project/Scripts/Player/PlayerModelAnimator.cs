using UnityEngine;

/// <summary>
/// Feeds the player model's Animator: "Speed" = horizontal speed / full move speed (0 = idle,
/// 1 = walk), damped so starts and stops blend smoothly. Freezes the pose on death.
/// </summary>
public class PlayerModelAnimator : MonoBehaviour
{
    private static readonly int SpeedId = Animator.StringToHash("Speed");

    [SerializeField] private Animator animator;
    [SerializeField] private PlayerMovement movement;
    [SerializeField] private PlayerHealth health;
    [Tooltip("Full speed reference (PlayerData.moveSpeed).")]
    [SerializeField] private PlayerData data;
    [Tooltip("Seconds to blend between idle and walk.")]
    [SerializeField] private float speedDamp = 0.08f;

    private void OnEnable()
    {
        if (health != null)
            health.Died += OnDied;
    }

    private void OnDisable()
    {
        if (health != null)
            health.Died -= OnDied;
    }

    private void OnDied()
    {
        if (animator != null)
            animator.speed = 0f;
    }

    private void Update()
    {
        if (animator == null || movement == null)
            return;
        float full = data != null ? Mathf.Max(0.01f, data.moveSpeed) : 6f;
        float speed01 = Mathf.Clamp01(movement.Velocity.magnitude / full);
        animator.SetFloat(SpeedId, speed01, speedDamp, Time.deltaTime);
    }
}
