using UnityEngine;

/// <summary>
/// Ground ring under the player with an arrow that points at the aim direction.
/// The ring's outer edge = the player's hurtbox (PlayerContactSensor radius): an enemy
/// body that crosses the rim deals contact damage. All enemy capsules reach the
/// hurtbox centre height, so the sphere's widest slice is the true footprint.
/// Procedural mesh with vertex alpha (faint disc, clear rim, brighter arrow).
/// Snaps to PlayerAim.AimDirection every frame, independent of the body's turn speed.
/// </summary>
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class AimIndicator : MonoBehaviour
{
    private const int Segments = 64;

    [SerializeField] private PlayerAim aim;
    [Tooltip("Ring radius follows this hurtbox. Empty = found in parents; none = fallback radius below.")]
    [SerializeField] private PlayerContactSensor hurtbox;

    [Header("Shape (m)")]
    [Tooltip("Fallback ring radius, used only without a hurtbox.")]
    [SerializeField] private float radius = 1.1f;
    [SerializeField] private float rimWidth = 0.08f;
    [SerializeField] private float arrowGap = 0.12f;
    [SerializeField] private float arrowLength = 0.45f;
    [SerializeField] private float arrowWidth = 0.5f;
    [Tooltip("Height above the player's feet, keeps the decal just over the floor.")]
    [SerializeField] private float heightOffset = -0.05f;

    [Header("Opacity")]
    [Range(0f, 1f)] [SerializeField] private float discAlpha = 0.05f;
    [Range(0f, 1f)] [SerializeField] private float rimAlpha = 0.22f;
    [Range(0f, 1f)] [SerializeField] private float arrowAlpha = 0.45f;

    private Mesh mesh;

    private void Awake()
    {
        if (hurtbox == null)
            hurtbox = GetComponentInParent<PlayerContactSensor>();
        mesh = BuildMesh();
        GetComponent<MeshFilter>().sharedMesh = mesh;
    }

    private void OnDestroy()
    {
        if (mesh != null)
            Destroy(mesh);
    }

    private void LateUpdate()
    {
        transform.localPosition = new Vector3(0f, heightOffset, 0f);
        Vector3 dir = aim != null ? aim.AimDirection : transform.parent.forward;
        if (dir.sqrMagnitude > 0.0001f)
            transform.rotation = Quaternion.LookRotation(dir, Vector3.up);
    }

    private Mesh BuildMesh()
    {
        float radius = hurtbox != null ? hurtbox.Radius : this.radius;
        float rimInner = radius - rimWidth;
        var disc = new Color(1f, 1f, 1f, discAlpha);
        var rim = new Color(1f, 1f, 1f, rimAlpha);
        var arrow = new Color(1f, 1f, 1f, arrowAlpha);

        // Layout: centre (1) + disc edge ring (S) + rim inner (S) + rim outer (S) + arrow (3).
        int discStart = 1;
        int rimInStart = discStart + Segments;
        int rimOutStart = rimInStart + Segments;
        int arrowStart = rimOutStart + Segments;
        var vertices = new Vector3[arrowStart + 3];
        var colors = new Color[vertices.Length];

        vertices[0] = Vector3.zero;
        colors[0] = disc;
        for (int i = 0; i < Segments; i++)
        {
            float a = i * Mathf.PI * 2f / Segments;
            var d = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
            vertices[discStart + i] = d * rimInner;
            colors[discStart + i] = disc;
            vertices[rimInStart + i] = d * rimInner;
            colors[rimInStart + i] = rim;
            vertices[rimOutStart + i] = d * radius;
            colors[rimOutStart + i] = rim;
        }

        // Arrow: triangle just outside the rim, pointing +Z.
        float baseZ = radius + arrowGap;
        vertices[arrowStart] = new Vector3(-arrowWidth * 0.5f, 0f, baseZ);
        vertices[arrowStart + 1] = new Vector3(0f, 0f, baseZ + arrowLength);
        vertices[arrowStart + 2] = new Vector3(arrowWidth * 0.5f, 0f, baseZ);
        colors[arrowStart] = colors[arrowStart + 1] = colors[arrowStart + 2] = arrow;

        var triangles = new int[Segments * 3 + Segments * 6 + 3];
        int t = 0;
        for (int i = 0; i < Segments; i++)
        {
            int next = (i + 1) % Segments;
            // Disc fan (clockwise seen from above = faces up).
            triangles[t++] = 0;
            triangles[t++] = discStart + i;
            triangles[t++] = discStart + next;
            // Rim quad.
            triangles[t++] = rimInStart + i;
            triangles[t++] = rimOutStart + i;
            triangles[t++] = rimOutStart + next;
            triangles[t++] = rimInStart + i;
            triangles[t++] = rimOutStart + next;
            triangles[t++] = rimInStart + next;
        }
        triangles[t++] = arrowStart;
        triangles[t++] = arrowStart + 1;
        triangles[t++] = arrowStart + 2;

        var m = new Mesh { name = "AimIndicator" };
        m.vertices = vertices;
        m.colors = colors;
        m.triangles = triangles;
        m.RecalculateNormals();
        m.RecalculateBounds();
        return m;
    }
}
