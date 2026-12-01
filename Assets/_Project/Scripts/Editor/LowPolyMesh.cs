using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Small editor-time mesh builder for faceted low-poly props and characters: lathes (surfaces of
/// revolution), boxes, strips and fans, multiple submeshes (one per material). Winding is fixed
/// automatically from an outward hint, so callers never think about triangle order.
/// Every face gets its own vertices: flat (faceted) shading after RecalculateNormals.
/// </summary>
public sealed class LowPolyMesh
{
    private readonly List<Vector3> verts = new();
    private readonly List<Vector2> uvs = new();
    private readonly List<int>[] tris;

    /// <summary>Metres per texture repeat for generated UVs.</summary>
    public float UvTile = 0.64f;

    public LowPolyMesh(int submeshes = 1)
    {
        tris = new List<int>[submeshes];
        for (int i = 0; i < submeshes; i++)
            tris[i] = new List<int>();
    }

    public int Add(Vector3 p, Vector2 uv)
    {
        verts.Add(p);
        uvs.Add(uv);
        return verts.Count - 1;
    }

    public void Tri(int sub, int a, int b, int c, Vector3 outward)
    {
        Vector3 n = Vector3.Cross(verts[b] - verts[a], verts[c] - verts[a]);
        if (n.sqrMagnitude < 1e-12f)
            return;
        if (Vector3.Dot(n, outward) < 0f)
            (b, c) = (c, b);
        tris[sub].Add(a);
        tris[sub].Add(b);
        tris[sub].Add(c);
    }

    /// <summary>Flat triangle with its own vertices.</summary>
    public void Triangle(int sub, Vector3 a, Vector3 b, Vector3 c, Vector3 outward)
    {
        float s = 1f / UvTile;
        int ia = Add(a, new Vector2(0f, 0f));
        int ib = Add(b, new Vector2((b - a).magnitude * s, 0f));
        int ic = Add(c, new Vector2(0f, (c - a).magnitude * s));
        Tri(sub, ia, ib, ic, outward);
    }

    /// <summary>Flat quad (bl, br, tr, tl) with its own vertices and metre UVs.</summary>
    public void Quad(int sub, Vector3 bl, Vector3 br, Vector3 tr, Vector3 tl, Vector3 outward, float u0 = 0f, float v0 = 0f)
    {
        float s = 1f / UvTile;
        float w = (br - bl).magnitude * s, h = (tl - bl).magnitude * s;
        int a = Add(bl, new Vector2(u0, v0));
        int b = Add(br, new Vector2(u0 + w, v0));
        int c = Add(tr, new Vector2(u0 + w, v0 + h));
        int d = Add(tl, new Vector2(u0, v0 + h));
        Tri(sub, a, d, c, outward);
        Tri(sub, a, c, b, outward);
    }

    /// <summary>
    /// Faceted surface of revolution. Profile x = radius, y = height along the local axis.
    /// <paramref name="frame"/> places and orients the lathe (its local +y = lathe axis).
    /// </summary>
    public void Lathe(int sub, Vector2[] profile, int sides, Matrix4x4 frame, float angleOffsetDeg = 0f)
    {
        float off = angleOffsetDeg * Mathf.Deg2Rad;
        float vStart = 0f;
        Vector3 center = frame.MultiplyPoint3x4(Vector3.zero);
        for (int s = 0; s < profile.Length - 1; s++)
        {
            Vector2 p0 = profile[s], p1 = profile[s + 1];
            float segLen = Vector2.Distance(p0, p1);
            if (segLen < 1e-5f)
                continue;
            Vector2 t = (p1 - p0) / segLen;
            Vector2 n2 = new(t.y, -t.x);
            float chord = 2f * Mathf.Sin(Mathf.PI / sides);
            for (int j = 0; j < sides; j++)
            {
                float a0 = off + j * Mathf.PI * 2f / sides, a1 = off + (j + 1) * Mathf.PI * 2f / sides;
                var d0 = new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0));
                var d1 = new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1));
                var dm = (d0 + d1).normalized;
                Vector3 outward = frame.MultiplyVector(dm * n2.x + Vector3.up * n2.y);
                Vector3 bl = frame.MultiplyPoint3x4(d0 * p0.x + Vector3.up * p0.y);
                Vector3 br = frame.MultiplyPoint3x4(d1 * p0.x + Vector3.up * p0.y);
                Vector3 tr = frame.MultiplyPoint3x4(d1 * p1.x + Vector3.up * p1.y);
                Vector3 tl = frame.MultiplyPoint3x4(d0 * p1.x + Vector3.up * p1.y);
                float u = j * chord * Mathf.Max(p0.x, p1.x) / UvTile;
                Quad(sub, bl, br, tr, tl, outward, u, vStart / UvTile);
            }
            vStart += segLen;
        }
    }

    /// <summary>Oriented box. Faces get outward normals from the box centre.</summary>
    public void Box(int sub, Vector3 center, Vector3 size, Quaternion rotation)
    {
        Vector3 h = size * 0.5f;
        Vector3 C(float x, float y, float z) => center + rotation * new Vector3(x * h.x, y * h.y, z * h.z);
        Vector3 c000 = C(-1, -1, -1), c100 = C(1, -1, -1), c110 = C(1, 1, -1), c010 = C(-1, 1, -1);
        Vector3 c001 = C(-1, -1, 1), c101 = C(1, -1, 1), c111 = C(1, 1, 1), c011 = C(-1, 1, 1);
        void F(Vector3 a, Vector3 b, Vector3 c, Vector3 d) => Quad(sub, a, b, c, d, (a + b + c + d) * 0.25f - center);
        F(c000, c100, c110, c010); // back (-z)
        F(c101, c001, c011, c111); // front
        F(c001, c000, c010, c011); // left
        F(c100, c101, c111, c110); // right
        F(c010, c110, c111, c011); // top
        F(c001, c101, c100, c000); // bottom
    }

    /// <summary>Quad with caller-given UVs (bl, br, tr, tl).</summary>
    public void QuadUv(int sub, Vector3 bl, Vector3 br, Vector3 tr, Vector3 tl, Vector2 uvBl, Vector2 uvBr, Vector2 uvTr, Vector2 uvTl, Vector3 outward)
    {
        int a = Add(bl, uvBl), b = Add(br, uvBr), c = Add(tr, uvTr), d = Add(tl, uvTl);
        Tri(sub, a, d, c, outward);
        Tri(sub, a, c, b, outward);
    }

    public int VertexCount => verts.Count;

    /// <summary>Moves every vertex from index <paramref name="from"/> on (e.g. droop a hood tip).</summary>
    public void Deform(int from, System.Func<Vector3, Vector3> f)
    {
        for (int i = from; i < verts.Count; i++)
            verts[i] = f(verts[i]);
    }

    /// <summary>Flat polygon fan (convex, ordered around its centre).</summary>
    public void Fan(int sub, Vector3 center, Vector3[] ring, Vector3 outward)
    {
        for (int i = 0; i < ring.Length; i++)
            Triangle(sub, center, ring[i], ring[(i + 1) % ring.Length], outward);
    }

    public void ToMesh(Mesh mesh)
    {
        mesh.Clear();
        mesh.SetVertices(verts);
        mesh.SetUVs(0, uvs);
        mesh.subMeshCount = tris.Length;
        for (int i = 0; i < tris.Length; i++)
            mesh.SetTriangles(tris[i], i);
        mesh.RecalculateNormals();
        mesh.RecalculateTangents();
        mesh.RecalculateBounds();
    }
}
