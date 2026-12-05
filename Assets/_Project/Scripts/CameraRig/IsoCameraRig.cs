using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Fixed-angle isometric Cinemachine camera with wheel / d-pad zoom.
/// Zoom is stored as visible half-height in metres, so perspective and
/// orthographic frame the same area and can be swapped at runtime (F2).
/// Default = orthographic (user decision 2026-11-30).
/// </summary>
[RequireComponent(typeof(CinemachineCamera), typeof(CinemachinePositionComposer))]
public class IsoCameraRig : MonoBehaviour
{
    public enum Projection { Perspective, Orthographic }

    [Header("Projection")]
    [SerializeField] private Projection projection = Projection.Orthographic;
    [Range(10f, 90f)] [SerializeField] private float fieldOfView = 40f;
    [Tooltip("Debug key that swaps perspective / orthographic during play.")]
    [SerializeField] private Key toggleProjectionKey = Key.F2;

    [Header("Angle (never changes during play)")]
    [Range(10f, 90f)] [SerializeField] private float pitch = 50f;
    [SerializeField] private float yaw = 45f;

    [Header("Zoom (visible half-height in metres)")]
    [SerializeField] private float zoom = 10f;
    [SerializeField] private float minZoom = 6f;
    [SerializeField] private float maxZoom = 14f;
    [Tooltip("Metres per wheel notch / d-pad press.")]
    [SerializeField] private float zoomStep = 1f;
    [Tooltip("Higher = snappier zoom.")]
    [SerializeField] private float zoomSharpness = 10f;

    private CinemachineCamera cinemachineCamera;
    private CinemachinePositionComposer composer;
    private InputAction zoomAction;
    private float targetZoom;

    public Projection CurrentProjection => projection;

    private void Awake()
    {
        cinemachineCamera = GetComponent<CinemachineCamera>();
        composer = GetComponent<CinemachinePositionComposer>();
        zoomAction = InputSystem.actions.FindAction("Player/Zoom", throwIfNotFound: false);
        targetZoom = zoom;
        Apply();
    }

    private void Update()
    {
        if (zoomAction != null && zoomAction.WasPerformedThisFrame())
        {
            // Sign only: wheel deltas differ per platform/device.
            float delta = zoomAction.ReadValue<float>();
            if (!Mathf.Approximately(delta, 0f))
                targetZoom = Mathf.Clamp(targetZoom - Mathf.Sign(delta) * zoomStep, minZoom, maxZoom);
        }

        if (Keyboard.current != null && Keyboard.current[toggleProjectionKey].wasPressedThisFrame)
        {
            projection = projection == Projection.Perspective ? Projection.Orthographic : Projection.Perspective;
            Debug.Log($"Camera projection: {projection}");
        }

        zoom = Mathf.Lerp(zoom, targetZoom, 1f - Mathf.Exp(-zoomSharpness * Time.deltaTime));
        Apply();
    }

    private void OnValidate()
    {
        maxZoom = Mathf.Max(minZoom, maxZoom);
        zoom = Mathf.Clamp(zoom, minZoom, maxZoom);
        if (cinemachineCamera == null) cinemachineCamera = GetComponent<CinemachineCamera>();
        if (composer == null) composer = GetComponent<CinemachinePositionComposer>();
        if (cinemachineCamera != null && composer != null)
            Apply();
    }

    private void Apply()
    {
        transform.rotation = Quaternion.Euler(pitch, yaw, 0f);

        // Same framing in both modes: distance that shows `zoom` half-height at this FOV.
        composer.CameraDistance = zoom / Mathf.Tan(fieldOfView * 0.5f * Mathf.Deg2Rad);

        LensSettings lens = cinemachineCamera.Lens;
        lens.FieldOfView = fieldOfView;
        lens.OrthographicSize = zoom;
        lens.ModeOverride = projection == Projection.Orthographic
            ? LensSettings.OverrideModes.Orthographic
            : LensSettings.OverrideModes.Perspective;
        cinemachineCamera.Lens = lens;
    }
}
