using UnityEngine;

/// <summary>
/// Procedural crescent (scythe slash) mesh in the XZ plane, bulging toward +Z.
/// Pointed tips, thick middle. Built once and shared. Double-sided.
/// </summary>
[RequireComponent(typeof(MeshFilter))]
public class CrescentMesh : MonoBehaviour
{
    private const int Segments = 20;
    private const float ArcDegrees = 150f;
    private const float OuterRadius = 0.95f;
    private const float InnerRadius = 0.6f;

    private static Mesh shared;

    private void Awake()
    {
        GetComponent<MeshFilter>().sharedMesh = GetMesh();
    }

    /// <summary>
    /// Local point on the crescent. <paramref name="t"/> 0..1 = tip to tip, <paramref name="across"/>
    /// 0 = inner (trailing) edge, 1 = outer (leading) edge. Matches the mesh UVs.
    /// </summary>
    public static Vector3 SamplePoint(float t, float across)
    {
        float centerShift = (OuterRadius + InnerRadius) * 0.5f;
        float angle = Mathf.Deg2Rad * Mathf.Lerp(-ArcDegrees * 0.5f, ArcDegrees * 0.5f, t);
        float inner = Mathf.Lerp(OuterRadius, InnerRadius, Mathf.Sin(t * Mathf.PI));
        var dir = new Vector3(Mathf.Sin(angle), 0f, Mathf.Cos(angle));
        return dir * Mathf.Lerp(inner, OuterRadius, across) - Vector3.forward * centerShift;
    }

    public static Mesh GetMesh()
    {
        if (shared != null)
            return shared;

        int ringVerts = Segments + 1;
        var vertices = new Vector3[ringVerts * 2];
        var uvs = new Vector2[ringVerts * 2];
        float centerShift = (OuterRadius + InnerRadius) * 0.5f; // arc middle sits near the origin

        for (int i = 0; i <= Segments; i++)
        {
            float t = (float)i / Segments;
            float angle = Mathf.Deg2Rad * Mathf.Lerp(-ArcDegrees * 0.5f, ArcDegrees * 0.5f, t);
            // Inner edge meets outer edge at both ends -> pointed tips.
            float inner = Mathf.Lerp(OuterRadius, InnerRadius, Mathf.Sin(t * Mathf.PI));
            var dir = new Vector3(Mathf.Sin(angle), 0f, Mathf.Cos(angle));
            vertices[i] = dir * OuterRadius - Vector3.forward * centerShift;
            vertices[ringVerts + i] = dir * inner - Vector3.forward * centerShift;
            uvs[i] = new Vector2(t, 1f);
            uvs[ringVerts + i] = new Vector2(t, 0f);
        }

        // Two faces (up + down) so it reads from any camera angle.
        var triangles = new int[Segments * 12];
        int k = 0;
        for (int i = 0; i < Segments; i++)
        {
            int o0 = i, o1 = i + 1, n0 = ringVerts + i, n1 = ringVerts + i + 1;
            triangles[k++] = o0; triangles[k++] = n0; triangles[k++] = o1;
            triangles[k++] = o1; triangles[k++] = n0; triangles[k++] = n1;
            triangles[k++] = o0; triangles[k++] = o1; triangles[k++] = n0;
            triangles[k++] = o1; triangles[k++] = n1; triangles[k++] = n0;
        }

        shared = new Mesh { name = "Crescent" };
        shared.vertices = vertices;
        shared.uv = uvs;
        shared.triangles = triangles;
        shared.RecalculateNormals();
        shared.RecalculateBounds();
        return shared;
    }
}
