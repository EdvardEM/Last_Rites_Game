using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using static ProceduralNoise;

/// <summary>
/// Builds gothic compound-pier meshes (Assets/_Project/Art/Meshes/GothicPillar_A..C): stepped octagonal
/// plinth, moulded base, octagonal core with 4 big + 4 small engaged colonnettes, shaft ring, bell
/// capital, octagonal abacus, broken vaulting shaft and broken arch-rib springers on top.
/// Rugged look: faceted (lo-fi) shading + 3D noise displacement + gouges + jagged broken tops.
/// UVs are in metres / UvTile, so the stone texture reads as ~0.5 m masonry courses.
/// Origin = floor centre. Menu: Tools/Survivors/Build Gothic Pillars.
/// </summary>
public static class GothicPillarGenerator
{
    public const int Variants = 3;
    private const string Folder = "Assets/_Project/Art/Meshes";
    private const float UvTile = 2f;
    private const float MaxSegment = 0.3f; // vertical subdivision so displacement shows

    public static string MeshPath(int variant) => $"{Folder}/GothicPillar_{(char)('A' + variant)}.asset";

    [MenuItem("Tools/Survivors/Build Gothic Pillars")]
    public static void BuildAll()
    {
        for (int v = 0; v < Variants; v++)
            Build(v);
        AssetDatabase.SaveAssets();
        Debug.Log("Gothic pillars built: " + Folder);
    }

    private sealed class Builder
    {
        public readonly List<Vector3> Verts = new();
        public readonly List<Vector2> Uvs = new();
        public readonly List<int> Tris = new();
        /// <summary>Per vertex: 1 = part of a broken top / end (gets extra jagged noise).</summary>
        public readonly List<float> Broken = new();

        public int Add(Vector3 p, Vector2 uv, float broken = 0f)
        {
            Verts.Add(p);
            Uvs.Add(uv);
            Broken.Add(broken);
            return Verts.Count - 1;
        }

        /// <summary>Triangle facing <paramref name="outward"/> (winding fixed automatically). Skips slivers.</summary>
        public void Tri(int a, int b, int c, Vector3 outward)
        {
            Vector3 n = Vector3.Cross(Verts[b] - Verts[a], Verts[c] - Verts[a]);
            if (n.sqrMagnitude < 1e-10f)
                return;
            if (Vector3.Dot(n, outward) < 0f)
                (b, c) = (c, b);
            Tris.Add(a);
            Tris.Add(b);
            Tris.Add(c);
        }

        public void Quad(int bl, int br, int tr, int tl, Vector3 outward)
        {
            Tri(bl, tl, tr, outward);
            Tri(bl, tr, br, outward);
        }
    }

    private static void Build(int variant)
    {
        var rng = new System.Random(100 + variant * 17);
        float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
        var b = new Builder();

        // Plinth: stepped, chamfered octagon.
        Lathe(b, new[] { V(0.95f, 0f), V(0.95f, 0.3f), V(0.84f, 0.35f), V(0.84f, 0.66f), V(0.72f, 0.72f) },
              8, Vector3.zero, 22.5f, false);
        // Base moulding: roll + hollow.
        Lathe(b, new[] { V(0.72f, 0.72f), V(0.77f, 0.8f), V(0.75f, 0.88f), V(0.66f, 0.92f), V(0.62f, 0.98f),
                         V(0.67f, 1.04f), V(0.6f, 1.1f), V(0.5f, 1.12f) }, 16, Vector3.zero, 0f, true);
        // Core shaft.
        Lathe(b, Subdivide(V(0.5f, 1.1f), V(0.5f, 4.65f)), 8, Vector3.zero, 22.5f, false);

        // Engaged colonnettes: 4 big on the diagonals, 4 small on the axes.
        for (int k = 0; k < 4; k++)
        {
            float a = (45f + k * 90f) * Mathf.Deg2Rad;
            var c = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 0.5f;
            var prof = new List<Vector2> { V(0.23f, 1.1f), V(0.23f, 1.2f), V(0.17f, 1.27f) };
            prof.AddRange(Subdivide(V(0.17f, 1.27f), V(0.17f, 4.52f)));
            prof.Add(V(0.23f, 4.6f));
            prof.Add(V(0.23f, 4.66f));
            Lathe(b, prof.ToArray(), 10, c, 0f, true);

            float a2 = (k * 90f) * Mathf.Deg2Rad;
            var c2 = new Vector3(Mathf.Cos(a2), 0f, Mathf.Sin(a2)) * 0.53f;
            var prof2 = new List<Vector2> { V(0.14f, 1.1f), V(0.14f, 1.18f), V(0.1f, 1.23f) };
            prof2.AddRange(Subdivide(V(0.1f, 1.23f), V(0.1f, 4.56f)));
            prof2.Add(V(0.14f, 4.62f));
            Lathe(b, prof2.ToArray(), 8, c2, 0f, true);
        }

        // Shaft ring (annulet) binding the colonnettes.
        float ringY = R(2.6f, 3.0f);
        Lathe(b, new[] { V(0.5f, ringY), V(0.72f, ringY), V(0.76f, ringY + 0.06f), V(0.76f, ringY + 0.16f),
                         V(0.72f, ringY + 0.22f), V(0.5f, ringY + 0.22f) }, 16, Vector3.zero, 0f, true);

        // Bell capital.
        Lathe(b, new[] { V(0.5f, 4.6f), V(0.74f, 4.62f), V(0.78f, 4.7f), V(0.71f, 4.77f), V(0.69f, 4.82f),
                         V(0.8f, 5.04f), V(0.95f, 5.2f), V(1.02f, 5.26f) }, 16, Vector3.zero, 0f, true);
        // Abacus.
        Lathe(b, new[] { V(1.02f, 5.26f), V(1.1f, 5.3f), V(1.1f, 5.5f), V(1.02f, 5.56f), V(0.44f, 5.56f) },
              8, Vector3.zero, 22.5f, false);

        // Broken vaulting shaft: continues the core, snapped off at a random height.
        float stubTop = 5.56f + R(0.35f, 1.1f);
        var stub = new List<Vector2>();
        stub.AddRange(Subdivide(V(0.44f, 5.56f), V(0.44f, stubTop)));
        stub.Add(V(0.22f, stubTop + R(-0.1f, 0.15f)));
        stub.Add(V(0f, stubTop + R(-0.15f, 0.25f)));
        Lathe(b, stub.ToArray(), 8, Vector3.zero, 22.5f, false, brokenFromY: stubTop - 0.05f);

        // Arch-rib springers on the four axes, each snapped at its own length.
        for (int k = 0; k < 4; k++)
        {
            float yaw = k * 90f + R(-4f, 4f);
            float length = R(0.35f, 1.5f);
            Rib(b, yaw, length, rng);
        }

        Displace(b, 300 + variant * 31);

        var path = MeshPath(variant);
        var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (mesh == null)
        {
            mesh = new Mesh();
            AssetDatabase.CreateAsset(mesh, path);
        }
        mesh.Clear();
        mesh.name = System.IO.Path.GetFileNameWithoutExtension(path);
        mesh.SetVertices(b.Verts);
        mesh.SetUVs(0, b.Uvs);
        mesh.SetTriangles(b.Tris, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateTangents();
        mesh.RecalculateBounds();
        EditorUtility.SetDirty(mesh);
    }

    private static Vector2 V(float r, float y) => new(r, y);

    private static Vector2[] Subdivide(Vector2 a, Vector2 b)
    {
        int n = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(a, b) / MaxSegment));
        var pts = new Vector2[n + 1];
        for (int i = 0; i <= n; i++)
            pts[i] = Vector2.Lerp(a, b, i / (float)n);
        return pts;
    }

    /// <summary>
    /// Surface of revolution around <paramref name="center"/>. Profile x = radius, y = height.
    /// smooth = shared vertices around the ring (round), else one quad per side (faceted).
    /// Every profile segment gets its own vertex rows, so mouldings keep crisp creases.
    /// </summary>
    private static void Lathe(Builder b, Vector2[] profile, int sides, Vector3 center, float angleOffset, bool smooth,
                              float brokenFromY = float.MaxValue)
    {
        float vStart = 0f;
        float off = angleOffset * Mathf.Deg2Rad;
        for (int s = 0; s < profile.Length - 1; s++)
        {
            Vector2 p0 = profile[s], p1 = profile[s + 1];
            float segLen = Vector2.Distance(p0, p1);
            if (segLen < 1e-5f)
                continue;
            // Outward normal of the profile segment in (radial, up).
            Vector2 t = (p1 - p0) / segLen;
            Vector2 n2 = new(t.y, -t.x);
            float v0 = vStart / UvTile, v1 = (vStart + segLen) / UvTile;
            float br0 = p0.y >= brokenFromY ? 1f : 0f, br1 = p1.y >= brokenFromY ? 1f : 0f;

            if (smooth)
            {
                float circ = 2f * Mathf.PI * Mathf.Max(0.05f, (p0.x + p1.x) * 0.5f);
                int first = b.Verts.Count;
                for (int j = 0; j <= sides; j++)
                {
                    float a = off + j * Mathf.PI * 2f / sides;
                    var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                    float u = j / (float)sides * circ / UvTile;
                    b.Add(center + dir * p0.x + Vector3.up * p0.y, new Vector2(u, v0), br0);
                    b.Add(center + dir * p1.x + Vector3.up * p1.y, new Vector2(u, v1), br1);
                }
                for (int j = 0; j < sides; j++)
                {
                    float a = off + (j + 0.5f) * Mathf.PI * 2f / sides;
                    var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                    Vector3 outward = dir * n2.x + Vector3.up * n2.y;
                    int bl = first + j * 2, tl = bl + 1, br = bl + 2, tr = bl + 3;
                    b.Quad(bl, br, tr, tl, outward);
                }
            }
            else
            {
                float chord0 = 2f * p0.x * Mathf.Sin(Mathf.PI / sides);
                float chord1 = 2f * p1.x * Mathf.Sin(Mathf.PI / sides);
                for (int j = 0; j < sides; j++)
                {
                    float a0 = off + j * Mathf.PI * 2f / sides, a1 = off + (j + 1) * Mathf.PI * 2f / sides;
                    var d0 = new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0));
                    var d1 = new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1));
                    var dm = (d0 + d1).normalized;
                    Vector3 outward = dm * n2.x + Vector3.up * n2.y;
                    float uc = (chord0 + chord1) * 0.5f / UvTile;
                    int bl = b.Add(center + d0 * p0.x + Vector3.up * p0.y, new Vector2(j * uc, v0), br0);
                    int br = b.Add(center + d1 * p0.x + Vector3.up * p0.y, new Vector2((j + 1) * uc, v0), br0);
                    int tr = b.Add(center + d1 * p1.x + Vector3.up * p1.y, new Vector2((j + 1) * uc, v1), br1);
                    int tl = b.Add(center + d0 * p1.x + Vector3.up * p1.y, new Vector2(j * uc, v1), br1);
                    b.Quad(bl, br, tr, tl, outward);
                }
            }
            vStart += segLen;
        }
    }

    /// <summary>Arch-rib springer: a box leaning out from the abacus, snapped off with a jagged end.</summary>
    private static void Rib(Builder b, float yawDeg, float length, System.Random rng)
    {
        float R(float a, float c) => a + (float)rng.NextDouble() * (c - a);
        float yaw = yawDeg * Mathf.Deg2Rad;
        var outDir = new Vector3(Mathf.Cos(yaw), 0f, Mathf.Sin(yaw));
        var side = Vector3.Cross(Vector3.up, outDir).normalized;
        float pitch = 48f * Mathf.Deg2Rad;
        Vector3 axis = (outDir * Mathf.Cos(pitch) + Vector3.up * Mathf.Sin(pitch)).normalized;
        Vector3 up = Vector3.Cross(axis, side).normalized; // rib "top" direction
        if (Vector3.Dot(up, Vector3.up) < 0f)
            up = -up;

        Vector3 start = outDir * 0.3f + Vector3.up * 5.45f;
        const float halfW = 0.17f, halfH = 0.22f;
        Vector3[] c = new Vector3[8];
        Vector3[] corners = { -side * halfW - up * halfH, side * halfW - up * halfH, side * halfW + up * halfH, -side * halfW + up * halfH };
        for (int i = 0; i < 4; i++)
        {
            c[i] = start + corners[i];
            c[i + 4] = start + corners[i] + axis * (length + R(-0.25f, 0.2f)); // jagged break
        }
        Vector3 mid = start + axis * (length * 0.5f);

        // Corners 4..7 = broken end: flagged on every face so shared positions displace the same.
        float Br(int i) => i >= 4 ? 1f : 0f;
        void Face(int i0, int i1, int i2, int i3)
        {
            Vector3 fc = (c[i0] + c[i1] + c[i2] + c[i3]) * 0.25f;
            Vector3 e1 = c[i1] - c[i0], e2 = c[i3] - c[i0];
            float w = e1.magnitude / UvTile, h = e2.magnitude / UvTile;
            int a = b.Add(c[i0], new Vector2(0f, 0f), Br(i0));
            int bb = b.Add(c[i1], new Vector2(w, 0f), Br(i1));
            int cc = b.Add(c[i2], new Vector2(w, h), Br(i2));
            int d = b.Add(c[i3], new Vector2(0f, h), Br(i3));
            b.Quad(a, bb, cc, d, fc - mid);
        }
        // Four sides along the axis, plus the broken end. Start end is buried in the abacus.
        Face(0, 1, 5, 4);
        Face(1, 2, 6, 5);
        Face(2, 3, 7, 6);
        Face(3, 0, 4, 7);
        Face(4, 5, 6, 7);
    }

    /// <summary>
    /// Rugged stone: weathering noise everywhere above the floor, inward gouges where a low-frequency
    /// noise peaks, extra jag on broken ends. Pure function of position: split vertices stay welded.
    /// </summary>
    private static void Displace(Builder b, int seed)
    {
        for (int i = 0; i < b.Verts.Count; i++)
        {
            Vector3 p = b.Verts[i];
            if (p.y < 0.02f)
                continue; // keep the foot flat on the floor
            Vector3 d = new(
                Fbm3(p * 2.3f, 3, seed) - 0.5f,
                (Fbm3(p * 2.3f, 3, seed + 7) - 0.5f) * 0.5f,
                Fbm3(p * 2.3f, 3, seed + 13) - 0.5f);
            Vector3 fine = new(Noise3(p * 9f, seed + 19) - 0.5f, 0f, Noise3(p * 9f, seed + 23) - 0.5f);
            p += d * 0.07f + fine * 0.025f;

            // Gouges: push toward the pillar axis.
            float gouge = Fbm3(p * 1.4f, 2, seed + 29);
            if (gouge > 0.6f)
            {
                var toAxis = new Vector3(-p.x, 0f, -p.z);
                if (toAxis.sqrMagnitude > 0.0001f)
                    p += toAxis.normalized * (gouge - 0.6f) * 0.45f;
            }

            if (b.Broken[i] > 0f)
                p += new Vector3(Noise3(p * 5f, seed + 37) - 0.5f, Noise3(p * 4f, seed + 41) - 0.5f,
                                 Noise3(p * 5f, seed + 43) - 0.5f) * 0.3f;
            b.Verts[i] = p;
        }
    }
}
