using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Normals for the toon character shader (Survivors/ToonCharacter) on faceted LowPolyMesh output,
/// where every face owns its vertices:
/// - Shading normals: auto-smooth. Faces that meet at a position within <c>smoothAngle</c> share an
///   averaged normal, so cel terminators curve over lathes instead of following facets; sharper
///   edges (box corners, blade sides) stay hard.
/// - Outline normals (UV3): every face at a position averaged, so the inverted-hull outline stays
///   closed over hard edges. Falls back to the shading normal where faces cancel out (blade edge).
/// </summary>
public static class ToonNormals
{
    public const int OutlineUvChannel = 3;

    public static void Apply(Mesh mesh, float smoothAngle)
    {
        var verts = mesh.vertices;
        var faceNormals = mesh.normals; // flat: one face per vertex after RecalculateNormals
        int n = verts.Length;
        var groups = new Dictionary<Vector3Int, List<int>>();
        for (int i = 0; i < n; i++)
        {
            var key = Vector3Int.RoundToInt(verts[i] * 10000f); // 0.1 mm weld
            if (!groups.TryGetValue(key, out var list))
                groups[key] = list = new List<int>(6);
            list.Add(i);
        }

        float cosLimit = Mathf.Cos(smoothAngle * Mathf.Deg2Rad);
        var shading = new Vector3[n];
        var outline = new List<Vector3>(new Vector3[n]);
        foreach (var list in groups.Values)
        {
            Vector3 all = Vector3.zero;
            foreach (int j in list)
                all += faceNormals[j];
            foreach (int i in list)
            {
                Vector3 s = Vector3.zero;
                foreach (int j in list)
                    if (Vector3.Dot(faceNormals[i], faceNormals[j]) >= cosLimit)
                        s += faceNormals[j];
                shading[i] = s.sqrMagnitude > 1e-8f ? s.normalized : faceNormals[i];
                outline[i] = all.sqrMagnitude > 0.04f ? all.normalized : shading[i];
            }
        }
        mesh.normals = shading;
        mesh.SetUVs(OutlineUvChannel, outline);
        mesh.RecalculateTangents();
    }
}
