using UnityEngine;

/// <summary>
/// Red floor warning for an enemy blast (shader Survivors/BlastTelegraph). The disc radius is the
/// exact damage radius; the inner fill grows from the centre to the border as progress goes 0 -> 1.
/// Lives as its own scene object (not under the enemy), so enemy swell / elite scale never touch it
/// and the enemy's hit-flash renderers never include it. Made once by its owner at load (pooled with
/// the enemy), shown with Show / SetProgress, hidden with Hide.
/// Property block only while shown, cleared on Hide (keeps the SRP Batcher path).
/// </summary>
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class BlastTelegraph : MonoBehaviour
{
    private static readonly int ProgressId = Shader.PropertyToID("_Progress");
    private static readonly int AlphaId = Shader.PropertyToID("_Alpha");
    private static Mesh quad;
    private static Transform container; // Unity-null after a scene reload -> made again

    [Tooltip("Height above the blast centre, keeps the decal just over the floor.")]
    [SerializeField] private float heightOffset = 0.03f;
    [Tooltip("Fade-in time (s) when the warning appears.")]
    [SerializeField] private float fadeIn = 0.06f;

    private MeshRenderer meshRenderer;
    private MaterialPropertyBlock block;
    private float shownTime;

    /// <summary>Creates a hidden telegraph object with the given material.</summary>
    public static BlastTelegraph Create(string name, Material material)
    {
        var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
        go.transform.SetParent(WarningRoot(), false);
        var telegraph = go.AddComponent<BlastTelegraph>();
        telegraph.meshRenderer.sharedMaterial = material;
        go.SetActive(false);
        return telegraph;
    }

    /// <summary>Shared scene root for all enemy floor warnings (keeps the hierarchy tidy).</summary>
    public static Transform WarningRoot()
    {
        if (container == null)
            container = new GameObject("BlastWarnings").transform;
        return container;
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

    /// <summary>Shows the warning on the floor at center with the given damage radius (m).</summary>
    public void Show(Vector3 center, float radius)
    {
        transform.SetPositionAndRotation(center + Vector3.up * heightOffset, Quaternion.identity);
        transform.localScale = new Vector3(radius * 2f, 1f, radius * 2f);
        shownTime = Time.time;
        gameObject.SetActive(true);
        SetProgress(0f);
    }

    /// <summary>0 = fuse just lit, 1 = blast now.</summary>
    public void SetProgress(float progress)
    {
        if (!gameObject.activeSelf)
            return;
        block.SetFloat(ProgressId, Mathf.Clamp01(progress));
        block.SetFloat(AlphaId, fadeIn > 0f ? Mathf.Clamp01((Time.time - shownTime) / fadeIn) : 1f);
        meshRenderer.SetPropertyBlock(block);
    }

    public void Hide()
    {
        if (this == null || !gameObject.activeSelf)
            return;
        meshRenderer.SetPropertyBlock(null);
        gameObject.SetActive(false);
    }

    /// <summary>Unit quad on the XZ plane (-0.5..0.5), facing up, UV 0..1.</summary>
    private static Mesh Quad()
    {
        if (quad != null)
            return quad;
        quad = new Mesh { name = "BlastTelegraphQuad" };
        quad.vertices = new[]
        {
            new Vector3(-0.5f, 0f, -0.5f), new Vector3(-0.5f, 0f, 0.5f),
            new Vector3(0.5f, 0f, 0.5f), new Vector3(0.5f, 0f, -0.5f),
        };
        quad.uv = new[] { new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0f) };
        quad.triangles = new[] { 0, 1, 2, 0, 2, 3 };
        quad.RecalculateNormals();
        quad.RecalculateBounds();
        return quad;
    }
}
