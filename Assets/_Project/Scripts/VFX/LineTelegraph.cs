using UnityEngine;

/// <summary>
/// Red floor warning for an enemy dash (shader Survivors/LineTelegraph): a lane of radius halfWidth
/// from the dash start to its end, plus an end disc (the stomp). Wind-up progress runs a red fill along
/// the lane; dash progress clears the lane behind the dasher and fills the end disc.
/// Lives under the shared BlastWarnings root, never under the enemy (scale / glow blocks skip it).
/// Made once by its owner at load. Property block only while shown, cleared on Hide.
/// </summary>
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class LineTelegraph : MonoBehaviour
{
    private static readonly int HalfWidthId = Shader.PropertyToID("_HalfWidth");
    private static readonly int LengthId = Shader.PropertyToID("_Length");
    private static readonly int EndRadiusId = Shader.PropertyToID("_EndRadius");
    private static readonly int ProgressId = Shader.PropertyToID("_Progress");
    private static readonly int DashId = Shader.PropertyToID("_Dash");
    private static readonly int AlphaId = Shader.PropertyToID("_Alpha");
    private static Mesh quad;

    [Tooltip("Height above the dash start, keeps the decal just over the floor.")]
    [SerializeField] private float heightOffset = 0.03f;
    [Tooltip("Fade-in time (s) when the warning appears.")]
    [SerializeField] private float fadeIn = 0.06f;

    private MeshRenderer meshRenderer;
    private MaterialPropertyBlock block;
    private float shownTime;
    private float halfWidth, length, endRadius, progress, dash;

    /// <summary>Creates a hidden telegraph object with the given material.</summary>
    public static LineTelegraph Create(string name, Material material)
    {
        var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
        go.transform.SetParent(BlastTelegraph.WarningRoot(), false);
        var telegraph = go.AddComponent<LineTelegraph>();
        telegraph.meshRenderer.sharedMaterial = material;
        go.SetActive(false);
        return telegraph;
    }

    private void Awake()
    {
        GetComponent<MeshFilter>().sharedMesh = Quad();
        meshRenderer = GetComponent<MeshRenderer>();
        meshRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        meshRenderer.receiveShadows = false;
        meshRenderer.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
        meshRenderer.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
        block = new MaterialPropertyBlock();
    }

    public bool IsShown => this != null && gameObject.activeSelf;

    /// <summary>
    /// Places (or moves) the warning: lane from start along dir for laneLength (m), lane radius
    /// halfWidth, end disc radius endRadius. First call shows it and starts the fade-in.
    /// </summary>
    public void Place(Vector3 start, Vector3 dir, float laneLength, float laneHalfWidth, float endDiscRadius)
    {
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.0001f)
            dir = Vector3.forward;
        dir.Normalize();
        halfWidth = Mathf.Max(0.05f, laneHalfWidth);
        length = Mathf.Max(0f, laneLength);
        endRadius = Mathf.Max(0f, endDiscRadius);
        float w = Mathf.Max(halfWidth, endRadius);
        float total = halfWidth + length + endRadius;

        transform.SetPositionAndRotation(start - dir * halfWidth + Vector3.up * heightOffset,
                                         Quaternion.LookRotation(dir, Vector3.up));
        transform.localScale = new Vector3(w * 2f, 1f, total);
        if (!gameObject.activeSelf)
        {
            shownTime = Time.time;
            progress = 0f;
            dash = 0f;
            gameObject.SetActive(true);
        }
        Apply();
    }

    /// <summary>windUp 0 -> 1 over the telegraph, dashDone 0 -> 1 over the dash.</summary>
    public void SetProgress(float windUp, float dashDone)
    {
        progress = Mathf.Clamp01(windUp);
        dash = Mathf.Clamp01(dashDone);
        if (gameObject.activeSelf)
            Apply();
    }

    public void Hide()
    {
        if (this == null || !gameObject.activeSelf)
            return;
        meshRenderer.SetPropertyBlock(null);
        gameObject.SetActive(false);
    }

    private void Apply()
    {
        block.SetFloat(HalfWidthId, halfWidth);
        block.SetFloat(LengthId, length);
        block.SetFloat(EndRadiusId, endRadius);
        block.SetFloat(ProgressId, progress);
        block.SetFloat(DashId, dash);
        block.SetFloat(AlphaId, fadeIn > 0f ? Mathf.Clamp01((Time.time - shownTime) / fadeIn) : 1f);
        meshRenderer.SetPropertyBlock(block);
    }

    /// <summary>Quad on the XZ plane, x -0.5..0.5, z 0..1, facing up, UV 0..1.</summary>
    private static Mesh Quad()
    {
        if (quad != null)
            return quad;
        quad = new Mesh { name = "LineTelegraphQuad" };
        quad.vertices = new[]
        {
            new Vector3(-0.5f, 0f, 0f), new Vector3(-0.5f, 0f, 1f),
            new Vector3(0.5f, 0f, 1f), new Vector3(0.5f, 0f, 0f),
        };
        quad.uv = new[] { new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0f) };
        quad.triangles = new[] { 0, 1, 2, 0, 2, 3 };
        quad.RecalculateNormals();
        quad.RecalculateBounds();
        return quad;
    }
}
