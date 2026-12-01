using UnityEngine;

/// <summary>
/// Feeds the player model's Animator: "Speed" = horizontal speed / full move speed (0 = idle,
/// 1 = walk), damped so starts and stops blend smoothly. Plays the scythe swing (additive
/// "Attack" layer) each time slot 0 fires, sped up when the cooldown is shorter than the swing.
/// Freezes the pose on death.
/// </summary>
public class PlayerModelAnimator : MonoBehaviour
{
    private static readonly int SpeedId = Animator.StringToHash("Speed");
    private static readonly int SwingSpeedId = Animator.StringToHash("SwingSpeed");
    private static readonly int SwingStateId = Animator.StringToHash("Swing");

    [SerializeField] private Animator animator;
    [SerializeField] private PlayerMovement movement;
    [SerializeField] private PlayerHealth health;
    [SerializeField] private PlayerWeapons weapons;
    [Tooltip("Full speed reference (PlayerData.moveSpeed).")]
    [SerializeField] private PlayerData data;
    [Tooltip("Seconds to blend between idle and walk.")]
    [SerializeField] private float speedDamp = 0.08f;
    [Tooltip("Length of the swing clip at speed 1 (s).")]
    [SerializeField] private float swingLength = 0.4f;
    [Tooltip("Swing never plays slower than this, even with a long cooldown.")]
    [SerializeField] private float minSwingSpeed = 1f;

    private int attackLayer = -1;

    private void Awake()
    {
        if (animator != null)
            attackLayer = animator.GetLayerIndex("Attack");
    }

    private void OnEnable()
    {
        if (health != null)
            health.Died += OnDied;
        if (weapons != null)
            weapons.WeaponFired += OnWeaponFired;
    }

    private void OnDisable()
    {
        if (health != null)
            health.Died -= OnDied;
        if (weapons != null)
            weapons.WeaponFired -= OnWeaponFired;
    }

    private void OnDied()
    {
        if (animator != null)
            animator.speed = 0f;
    }

    private void OnWeaponFired(int slot, WeaponInstance weapon)
    {
        if (slot != 0 || animator == null || attackLayer < 0)
            return;
        float cooldown = Mathf.Max(0.05f, weapon.Stats.cooldown);
        animator.SetFloat(SwingSpeedId, Mathf.Max(minSwingSpeed, swingLength / cooldown));
        animator.Play(SwingStateId, attackLayer, 0f);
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
