using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Mouse aim: camera ray through the cursor hits a ground plane at the player's feet.
/// Gamepad: right stick (camera-relative) takes over while held; mouse movement takes it back.
/// The body turns to face the aim direction.
/// </summary>
public class PlayerAim : MonoBehaviour
{
    [SerializeField] private PlayerData data;
    [Tooltip("Falls back to Camera.main.")]
    [SerializeField] private Camera aimCamera;
    [SerializeField] private float stickDeadzone = 0.3f;

    private bool usingStick;

    /// <summary>Flat (y = 0) unit direction from player toward the aim point.</summary>
    public Vector3 AimDirection { get; private set; } = Vector3.forward;
    /// <summary>World point under the cursor on the player's ground plane.</summary>
    public Vector3 AimPoint { get; private set; }

    private void Start()
    {
        if (aimCamera == null)
            aimCamera = Camera.main;
        AimDirection = transform.forward;
    }

    private void Update()
    {
        Vector3 direction = AimDirection;

        Gamepad pad = Gamepad.current;
        Vector2 stick = pad != null ? pad.rightStick.ReadValue() : Vector2.zero;
        Mouse mouse = Mouse.current;

        if (stick.sqrMagnitude > stickDeadzone * stickDeadzone)
            usingStick = true;
        else if (mouse != null && mouse.delta.ReadValue().sqrMagnitude > 0.01f)
            usingStick = false;

        if (usingStick)
        {
            if (stick.sqrMagnitude > stickDeadzone * stickDeadzone && aimCamera != null)
            {
                Vector3 forward = Vector3.ProjectOnPlane(aimCamera.transform.forward, Vector3.up).normalized;
                Vector3 right = Vector3.ProjectOnPlane(aimCamera.transform.right, Vector3.up).normalized;
                direction = (forward * stick.y + right * stick.x).normalized;
            }
            AimPoint = transform.position + direction * 5f;
        }
        else if (mouse != null && aimCamera != null)
        {
            Ray ray = aimCamera.ScreenPointToRay(mouse.position.ReadValue());
            var ground = new Plane(Vector3.up, transform.position);
            if (ground.Raycast(ray, out float distance))
            {
                AimPoint = ray.GetPoint(distance);
                Vector3 flat = AimPoint - transform.position;
                flat.y = 0f;
                if (flat.sqrMagnitude > 0.01f)
                    direction = flat.normalized;
            }
        }

        AimDirection = direction;

        Quaternion target = Quaternion.LookRotation(AimDirection, Vector3.up);
        transform.rotation = Quaternion.RotateTowards(transform.rotation, target, data.turnSpeed * Time.deltaTime);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawLine(transform.position + Vector3.up, AimPoint + Vector3.up);
    }
}
