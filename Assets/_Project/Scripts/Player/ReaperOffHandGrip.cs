using UnityEngine;

/// <summary>
/// Two-handed scythe grip: the scythe hangs off the right fist (animated), and this keeps the left
/// (off) hand on the shaft every frame after the Animator ran. One-bone aim IK: the straight arm
/// swings so its fist lands where the arm's reach meets the shaft line (nearest to the rest grip),
/// then rolls so the fist's grip axis runs along the shaft. No allocations.
/// Set up by ReaperModelGenerator (menu Tools/Survivors/Build Reaper).
/// </summary>
public class ReaperOffHandGrip : MonoBehaviour
{
    [SerializeField] private Transform arm;
    [SerializeField] private Transform shaft;
    [Tooltip("Fist centre in arm space (shoulder = origin).")]
    [SerializeField] private Vector3 gripInArm = new(0f, -0.73f, 0.06f);
    [Tooltip("Arm-space axis that runs along the shaft inside the fist.")]
    [SerializeField] private Vector3 handAxis = Vector3.right;
    [Tooltip("Shaft-space y where the off hand rests, and the range it may slide on.")]
    [SerializeField] private float restY = -0.48f;
    [SerializeField] private float minY = -0.85f;
    [SerializeField] private float maxY = -0.15f;

    public void Setup(Transform arm, Transform shaft, Vector3 gripInArm, Vector3 handAxis, float restY, float minY, float maxY)
    {
        this.arm = arm;
        this.shaft = shaft;
        this.gripInArm = gripInArm;
        this.handAxis = handAxis;
        this.restY = restY;
        this.minY = minY;
        this.maxY = maxY;
    }

    private void LateUpdate()
    {
        if (arm == null || shaft == null)
            return;

        Vector3 s = arm.position;
        float reach = arm.TransformVector(gripInArm).magnitude;
        float unit = shaft.lossyScale.y;
        Vector3 a = shaft.position;
        Vector3 d = shaft.up;

        // Points on the shaft line at exactly arm reach from the shoulder: |a + t d - s| = reach.
        Vector3 w = a - s;
        float b = Vector3.Dot(d, w);
        float disc = b * b - (w.sqrMagnitude - reach * reach);
        float rest = restY * unit;
        float t;
        if (disc >= 0f)
        {
            float r = Mathf.Sqrt(disc);
            float t1 = -b - r, t2 = -b + r;
            t = Mathf.Abs(t1 - rest) < Mathf.Abs(t2 - rest) ? t1 : t2;
        }
        else
        {
            t = -b; // out of reach: point the arm at the closest spot on the shaft
        }
        t = Mathf.Clamp(t, minY * unit, maxY * unit);

        arm.rotation = AimArm(gripInArm, handAxis, a + d * t - s, d);
    }

    /// <summary>
    /// Rotation that puts an arm's fist (<paramref name="gripInArm"/>, arm space) on the direction
    /// <paramref name="toGrip"/> and turns <paramref name="handAxis"/> along <paramref name="shaftDir"/>.
    /// Same math for the generator's rest pose (hips space) and the runtime grip (world space).
    /// </summary>
    public static Quaternion AimArm(Vector3 gripInArm, Vector3 handAxis, Vector3 toGrip, Vector3 shaftDir)
    {
        Vector3 u1 = gripInArm.normalized;
        Vector3 u2 = Vector3.ProjectOnPlane(handAxis, u1).normalized;
        Vector3 v1 = toGrip.normalized;
        Vector3 v2 = Vector3.ProjectOnPlane(shaftDir, v1).normalized;
        return Quaternion.LookRotation(v1, v2) * Quaternion.Inverse(Quaternion.LookRotation(u1, u2));
    }
}
