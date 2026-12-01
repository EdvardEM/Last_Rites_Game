using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Camera-relative movement on the ground plane. W / stick up = screen up.
/// Uses the project-wide "Player/Move" action.
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class PlayerMovement : MonoBehaviour
{
    /// <summary>Relics (Boots of Swiftness): move speed x this.</summary>
    public float SpeedMultiplier { get; set; } = 1f;

    [SerializeField] private PlayerData data;

    [Tooltip("Camera that defines 'screen up'. Falls back to Camera.main.")]
    [SerializeField] private Transform cameraTransform;

    private const float GroundedPush = -2f;

    private CharacterController controller;
    private InputAction moveAction;
    private Vector3 velocity;
    private float verticalSpeed;

    /// <summary>Current horizontal velocity in m/s.</summary>
    public Vector3 Velocity => velocity;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        moveAction = InputSystem.actions.FindAction("Player/Move", throwIfNotFound: true);
    }

    private void Start()
    {
        if (cameraTransform == null && Camera.main != null)
            cameraTransform = Camera.main.transform;
    }

    private void Update()
    {
        Vector2 input = moveAction.ReadValue<Vector2>();
        if (input.sqrMagnitude > 1f)
            input.Normalize();

        Vector3 targetVelocity = ToWorldDirection(input) * data.moveSpeed * SpeedMultiplier;
        velocity = Vector3.MoveTowards(velocity, targetVelocity, data.acceleration * Time.deltaTime);

        if (controller.isGrounded && verticalSpeed < 0f)
            verticalSpeed = GroundedPush;
        verticalSpeed += Physics.gravity.y * Time.deltaTime;

        controller.Move((velocity + Vector3.up * verticalSpeed) * Time.deltaTime);
        // Facing is handled by PlayerAim (body turns to the cursor).
    }

    private Vector3 ToWorldDirection(Vector2 input)
    {
        if (cameraTransform == null)
            return new Vector3(input.x, 0f, input.y);

        Vector3 forward = Vector3.ProjectOnPlane(cameraTransform.forward, Vector3.up).normalized;
        Vector3 right = Vector3.ProjectOnPlane(cameraTransform.right, Vector3.up).normalized;
        return forward * input.y + right * input.x;
    }
}
