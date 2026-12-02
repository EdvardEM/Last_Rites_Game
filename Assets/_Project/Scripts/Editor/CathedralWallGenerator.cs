using System.Collections.Generic;
using System.IO;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using static ProceduralNoise;

/// <summary>
/// Builds the cathedral walls around the 147 x 147 m floor (6x the old 60 x 60 m area):
/// - One wall mesh (Art/Meshes/CathedralWall.asset), used 4 times in a pinwheel so the corners close.
///   15 bays of 9.8 m: rose window in the middle bay, pairs of lancets + oculus, and portrait bays with a
///   short lancet above the painting. Pilasters, plinth, string course and stepped cornice inside,
///   buttresses outside. Window openings are real recesses with a glass pane (two-sided: also seen from
///   outside on the near walls).
/// - Stained glass atlas (Art/Textures/Cathedral/T_StainedGlass.png): 2 lancet designs + rose, pixel art.
/// - Portrait meshes (gold frame + canvas) with the PixelPortraitGenerator atlas, 6 per wall.
/// - Scene: Environment/CathedralWalls (walls, box colliders, portraits, NavMeshModifier = not walkable,
///   CathedralWallFade), PlatformSides rebuilt to the new size with an outer floor rim under the walls.
/// Materials are made once (hand tuning wins); meshes + textures are rebuilt in place.
/// Menu: Tools/Survivors/Build Cathedral Walls. Rebake the NavMesh after running it.
/// </summary>
public static class CathedralWallGenerator
{
    // ---------- Layout ----------
    public const float HalfSize = 73.5f;      // floor half-size
    public const float Thickness = 1.2f;
    public const float Height = 13f;
    public const int Bays = 15;
    public const float BayWidth = 2f * HalfSize / Bays; // 9.8 m
    public const float Rim = 3f;              // platform rim outside the floor (wall + buttresses)
    private const float UvTile = 3f;          // metres per stone texture tile (0.75 m blocks)
    private const float Recess = 0.45f;       // interior glass depth
    private const float OuterGlass = 0.75f;   // exterior glass depth (from the interior face)
    private const float HolePad = 0.15f;      // flat wall around each opening

    private const float PortraitW = 4.3f, PortraitH = 5.6f, PortraitBorder = 0.2f;
    private const float PortraitCentreY = 4.1f, PortraitOffset = 0.25f;

    private const string MeshFolder = "Assets/_Project/Art/Meshes";
    private const string TexFolder = "Assets/_Project/Art/Textures/Cathedral";
    private const string MatFolder = "Assets/_Project/Materials";
    private const string GlassTexPath = TexFolder + "/T_StainedGlass.png";
    private const string ShaderName = "Survivors/CathedralWall";

    // Glass atlas: lancet A (0,0,16,48), lancet B (16,0,16,48), rose (32,0,64,64). 128 x 64.
    private const int GlassW = 128, GlassH = 64;
    private static Rect GlassUv(int x, int y, int w, int h) => new(x / (float)GlassW, y / (float)GlassH, w / (float)GlassW, h / (float)GlassH);
    private static readonly Rect LancetA = GlassUv(0, 0, 16, 48), LancetB = GlassUv(16, 0, 16, 48);
    private static readonly Rect LancetTop = GlassUv(0, 20, 16, 28), RoseUv = GlassUv(32, 0, 64, 64);

    private enum BayKind { Lancets, Portrait, Rose }

    private static BayKind KindOf(int bay)
    {
        int d = Mathf.Abs(bay - Bays / 2);
        return d == 0 ? BayKind.Rose : (d % 2 == 1 ? BayKind.Lancets : BayKind.Portrait);
    }

    private static float BayCentre(int bay) => -HalfSize + (bay + 0.5f) * BayWidth;

    [MenuItem("Tools/Survivors/Build Cathedral Walls")]
    public static void BuildAll()
    {
        CharacterGenUtil.EnsureFolder(TexFolder);
        BakeGlass();
        PixelPortraitGenerator.Bake();

        var stone = StoneMaterial();
        var glass = GlassMaterial();
        var portraitMat = PortraitMaterial();

        var wall = SaveMesh("CathedralWall", BuildWall());
        var portraits = new Mesh[PixelPortraitGenerator.Count];
        for (int i = 0; i < portraits.Length; i++)
            portraits[i] = SaveMesh($"Portrait_{i}", BuildPortrait(i));

        PlaceInScene(wall, portraits, stone, glass, portraitMat);
        RebuildPlatform();
        AssetDatabase.SaveAssets();
        Debug.Log("Cathedral walls built. Rebake the NavMesh (Environment NavMeshSurface).");
    }

    // ---------- Mesh builder ----------

    private sealed class Builder
    {
        public readonly List<Vector3> V = new();
        public readonly List<Vector2> Uv = new();
        public readonly List<int>[] Sub;

        public Builder(int subMeshes)
        {
            Sub = new List<int>[subMeshes];
            for (int i = 0; i < subMeshes; i++)
                Sub[i] = new List<int>();
        }

        public int Add(Vector3 p, Vector2 uv)
        {
            V.Add(p);
            Uv.Add(uv);
            return V.Count - 1;
        }

        public void Tri(int sub, int a, int b, int c, Vector3 outward)
        {
            Vector3 n = Vector3.Cross(V[b] - V[a], V[c] - V[a]);
            if (n.sqrMagnitude < 1e-12f)
                return;
            if (Vector3.Dot(n, outward) < 0f)
                (b, c) = (c, b);
            Sub[sub].Add(a);
            Sub[sub].Add(b);
            Sub[sub].Add(c);
        }

        /// <summary>Stone quad with planar UVs (metres / UvTile) picked from the face normal.</summary>
        public void Stone(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 n)
        {
            int ia = Add(a, Planar(a, n)), ib = Add(b, Planar(b, n)), ic = Add(c, Planar(c, n)), id = Add(d, Planar(d, n));
            Tri(0, ia, ib, ic, n);
            Tri(0, ia, ic, id, n);
        }

        public void StoneTri(Vector3 a, Vector3 b, Vector3 c, Vector3 n)
        {
            Tri(0, Add(a, Planar(a, n)), Add(b, Planar(b, n)), Add(c, Planar(c, n)), n);
        }

        private static Vector2 Planar(Vector3 p, Vector3 n)
        {
            Vector3 a = new(Mathf.Abs(n.x), Mathf.Abs(n.y), Mathf.Abs(n.z));
            Vector2 uv = a.y >= a.x && a.y >= a.z ? new Vector2(p.x, p.z)
                       : a.x >= a.z ? new Vector2(p.z, p.y)
                       : new Vector2(p.x, p.y);
            return uv / UvTile;
        }

        /// <summary>Axis-aligned stone box. Skip flags: bit 0 -x, 1 +x, 2 -y, 3 +y, 4 -z, 5 +z.</summary>
        public void Box(Vector3 min, Vector3 max, int skip)
        {
            Vector3 P(int x, int y, int z) => new(x == 0 ? min.x : max.x, y == 0 ? min.y : max.y, z == 0 ? min.z : max.z);
            if ((skip & 1) == 0) Stone(P(0, 0, 0), P(0, 0, 1), P(0, 1, 1), P(0, 1, 0), Vector3.left);
            if ((skip & 2) == 0) Stone(P(1, 0, 0), P(1, 1, 0), P(1, 1, 1), P(1, 0, 1), Vector3.right);
            if ((skip & 4) == 0) Stone(P(0, 0, 0), P(1, 0, 0), P(1, 0, 1), P(0, 0, 1), Vector3.down);
            if ((skip & 8) == 0) Stone(P(0, 1, 0), P(0, 1, 1), P(1, 1, 1), P(1, 1, 0), Vector3.up);
            if ((skip & 16) == 0) Stone(P(0, 0, 0), P(0, 1, 0), P(1, 1, 0), P(1, 0, 0), Vector3.back);
            if ((skip & 32) == 0) Stone(P(0, 0, 1), P(1, 0, 1), P(1, 1, 1), P(0, 1, 1), Vector3.forward);
        }

        public Mesh ToMesh()
        {
            var mesh = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.SetVertices(V);
            mesh.SetUVs(0, Uv);
            mesh.subMeshCount = Sub.Length;
            for (int i = 0; i < Sub.Length; i++)
                mesh.SetTriangles(Sub[i], i);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }
    }

    // ---------- Window openings ----------

    private sealed class Hole
    {
        public Vector2 Centre;
        public List<Vector2> Outline; // convex, CCW
        public Rect Box;               // flat wall cut out around the opening
        public Rect Shape;             // outline bounds (glass UV space)
        public Rect GlassUv;
    }

    private static Hole MakeHole(List<Vector2> outline, Rect glassUv)
    {
        Vector2 min = outline[0], max = outline[0];
        foreach (var p in outline)
        {
            min = Vector2.Min(min, p);
            max = Vector2.Max(max, p);
        }
        var shape = Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        return new Hole
        {
            Centre = shape.center,
            Outline = outline,
            Shape = shape,
            Box = Rect.MinMaxRect(min.x - HolePad, min.y - HolePad, max.x + HolePad, max.y + HolePad),
            GlassUv = glassUv,
        };
    }

    /// <summary>Lancet: rectangle under an equilateral pointed arch (arc radius = width).</summary>
    private static Hole Lancet(float cx, float sill, float spring, float w, Rect uv)
    {
        const int arcSteps = 8;
        float h = w * 0.5f;
        var pts = new List<Vector2> { new(cx - h, sill), new(cx + h, sill), new(cx + h, spring) };
        for (int i = 1; i <= arcSteps; i++) // right flank: circle centred on the left jamb, 0 -> 60 deg
        {
            float a = Mathf.Lerp(0f, 60f, i / (float)arcSteps) * Mathf.Deg2Rad;
            pts.Add(new Vector2(cx - h + w * Mathf.Cos(a), spring + w * Mathf.Sin(a)));
        }
        for (int i = 1; i < arcSteps; i++) // left flank: circle centred on the right jamb, 120 -> 180 deg
        {
            float a = Mathf.Lerp(120f, 180f, i / (float)arcSteps) * Mathf.Deg2Rad;
            pts.Add(new Vector2(cx + h + w * Mathf.Cos(a), spring + w * Mathf.Sin(a)));
        }
        pts.Add(new Vector2(cx - h, spring));
        return MakeHole(pts, uv);
    }

    private static Hole Circle(float cx, float cy, float r, Rect uv)
    {
        const int steps = 40;
        var pts = new List<Vector2>();
        for (int i = 0; i < steps; i++)
        {
            float a = i * Mathf.PI * 2f / steps;
            pts.Add(new Vector2(cx + r * Mathf.Cos(a), cy + r * Mathf.Sin(a)));
        }
        return MakeHole(pts, uv);
    }

    private static List<Hole> BayHoles(int bay)
    {
        float cx = BayCentre(bay);
        var holes = new List<Hole>();
        switch (KindOf(bay))
        {
            case BayKind.Rose:
                holes.Add(Circle(cx, 8.2f, 3.4f, RoseUv));
                break;
            case BayKind.Lancets:
                holes.Add(Lancet(cx - 1.4f, 4f, 8.6f, 1.6f, LancetA));
                holes.Add(Lancet(cx + 1.4f, 4f, 8.6f, 1.6f, LancetB));
                holes.Add(Circle(cx, 11f, 0.65f, RoseUv));
                break;
            default:
                holes.Add(Lancet(cx, 8f, 10f, 1.6f, LancetTop));
                break;
        }
        return holes;
    }

    private static float RayPoly(Vector2 c, Vector2 d, List<Vector2> poly)
    {
        float best = float.MaxValue;
        for (int i = 0; i < poly.Count; i++)
        {
            Vector2 a = poly[i], b = poly[(i + 1) % poly.Count], e = b - a;
            float den = d.x * e.y - d.y * e.x;
            if (Mathf.Abs(den) < 1e-9f)
                continue;
            Vector2 ac = a - c;
            float t = (ac.x * e.y - ac.y * e.x) / den;
            float s = (ac.x * d.y - ac.y * d.x) / den;
            if (t > 0f && s >= -1e-4f && s <= 1f + 1e-4f)
                best = Mathf.Min(best, t);
        }
        return best;
    }

    private static float RayBox(Vector2 c, Vector2 d, Rect box)
    {
        float tx = d.x > 1e-9f ? (box.xMax - c.x) / d.x : d.x < -1e-9f ? (box.xMin - c.x) / d.x : float.MaxValue;
        float ty = d.y > 1e-9f ? (box.yMax - c.y) / d.y : d.y < -1e-9f ? (box.yMin - c.y) / d.y : float.MaxValue;
        return Mathf.Min(tx, ty);
    }

    /// <summary>
    /// Wall plane at depth z (normal sign nz) over the rect, minus the openings: a grid of quads outside the
    /// hole boxes, a ring from each outline to its box, the reveal back to the glass and the glass pane.
    /// </summary>
    private static void FaceWithHoles(Builder b, Rect area, List<Hole> holes, float z, float nz, float glassZ)
    {
        var n = new Vector3(0f, 0f, nz);
        var xs = new List<float> { area.xMin, area.xMax };
        var ys = new List<float> { area.yMin, area.yMax };
        foreach (var h in holes)
        {
            xs.Add(h.Box.xMin); xs.Add(h.Box.xMax);
            ys.Add(h.Box.yMin); ys.Add(h.Box.yMax);
        }
        xs.Sort();
        ys.Sort();
        // Grid cells outside every hole box, merged into runs along each row.
        for (int j = 0; j < ys.Count - 1; j++)
        {
            float y0 = ys[j], y1 = ys[j + 1];
            if (y1 - y0 < 1e-4f)
                continue;
            float runStart = float.NaN;
            for (int i = 0; i < xs.Count - 1; i++)
            {
                float x0 = xs[i], x1 = xs[i + 1];
                var mid = new Vector2((x0 + x1) * 0.5f, (y0 + y1) * 0.5f);
                bool solid = x1 - x0 > 1e-4f;
                foreach (var h in holes)
                    solid &= !h.Box.Contains(mid);
                if (solid && float.IsNaN(runStart))
                    runStart = x0;
                bool last = i == xs.Count - 2;
                if (!float.IsNaN(runStart) && (!solid && x1 - x0 > 1e-4f || last))
                {
                    float end = solid ? x1 : x0;
                    b.Stone(new Vector3(runStart, y0, z), new Vector3(end, y0, z), new Vector3(end, y1, z), new Vector3(runStart, y1, z), n);
                    runStart = float.NaN;
                }
            }
        }

        foreach (var h in holes)
        {
            // Sample angles: every outline vertex + the 4 box corners, so both borders stay exact.
            var angles = new List<float>();
            foreach (var p in h.Outline)
                angles.Add(Mathf.Atan2(p.y - h.Centre.y, p.x - h.Centre.x));
            foreach (var p in new[] { h.Box.min, h.Box.max, new Vector2(h.Box.xMin, h.Box.yMax), new Vector2(h.Box.xMax, h.Box.yMin) })
                angles.Add(Mathf.Atan2(p.y - h.Centre.y, p.x - h.Centre.x));
            angles.Sort();
            var inner = new List<Vector2>();
            var outer = new List<Vector2>();
            for (int i = 0; i < angles.Count; i++)
            {
                if (i > 0 && angles[i] - angles[i - 1] < 1e-5f)
                    continue;
                var d = new Vector2(Mathf.Cos(angles[i]), Mathf.Sin(angles[i]));
                inner.Add(h.Centre + d * RayPoly(h.Centre, d, h.Outline));
                outer.Add(h.Centre + d * RayBox(h.Centre, d, h.Box));
            }

            int count = inner.Count;
            Vector3 glassCentre = new(h.Centre.x, h.Centre.y, glassZ);
            int gc = b.Add(glassCentre, GlassUv(h, h.Centre));
            for (int i = 0; i < count; i++)
            {
                int k = (i + 1) % count;
                Vector3 pi = new(inner[i].x, inner[i].y, z), pk = new(inner[k].x, inner[k].y, z);
                Vector3 qi = new(outer[i].x, outer[i].y, z), qk = new(outer[k].x, outer[k].y, z);
                b.Stone(pi, pk, qk, qi, n);

                // Reveal: faces point into the opening, toward its axis.
                Vector3 gi = new(pi.x, pi.y, glassZ), gk = new(pk.x, pk.y, glassZ);
                Vector2 m = (inner[i] + inner[k]) * 0.5f;
                Vector3 toAxis = new(h.Centre.x - m.x, h.Centre.y - m.y, 0f);
                b.Stone(pi, pk, gk, gi, toAxis.normalized);

                int a1 = b.Add(gi, GlassUv(h, inner[i]));
                int a2 = b.Add(gk, GlassUv(h, inner[k]));
                b.Tri(1, gc, a1, a2, n);
            }
        }
    }

    private static Vector2 GlassUv(Hole h, Vector2 p)
    {
        Vector2 t = new((p.x - h.Shape.xMin) / h.Shape.width, (p.y - h.Shape.yMin) / h.Shape.height);
        return new Vector2(h.GlassUv.x + t.x * h.GlassUv.width, h.GlassUv.y + t.y * h.GlassUv.height);
    }

    // ---------- Wall ----------

    /// <summary>
    /// Local frame: x along the wall (-HalfSize .. HalfSize + Thickness, the extra end closes one corner),
    /// y up, interior face at z = 0 facing +z (into the nave), exterior face at z = -Thickness.
    /// </summary>
    private static Mesh BuildWall()
    {
        var b = new Builder(2);
        float x0 = -HalfSize, x1 = HalfSize, xEnd = HalfSize + Thickness, T = Thickness, H = Height;

        var holes = new List<Hole>();
        for (int bay = 0; bay < Bays; bay++)
            holes.AddRange(BayHoles(bay));

        // Interior face (only along the floor; the corner end hides inside the next wall).
        FaceWithHoles(b, Rect.MinMaxRect(x0, 0f, x1, H), holes, 0f, 1f, -Recess);
        // Exterior face (full length incl. the corner end).
        FaceWithHoles(b, Rect.MinMaxRect(x0, 0f, xEnd, H), holes, -T, -1f, -OuterGlass);
        // Top + corner end cap.
        b.Stone(new Vector3(x0, H, -T), new Vector3(xEnd, H, -T), new Vector3(xEnd, H, 0f), new Vector3(x0, H, 0f), Vector3.up);
        b.Stone(new Vector3(xEnd, 0f, -T), new Vector3(xEnd, H, -T), new Vector3(xEnd, H, 0f), new Vector3(xEnd, 0f, 0f), Vector3.right);
        // The corner end past the interior span still needs its own interior-side face where the
        // next wall does not cover it: none (next wall is Thickness deep). Glass back-faces: none.

        // Horizontal bands start `depth` in from the -x end, so the bands of two walls never overlap.
        void Band(float y0, float y1, float depth) =>
            b.Box(new Vector3(x0 + depth, y0, 0f), new Vector3(x1, y1, depth), 4 | 16 | 2);
        Band(0f, 0.7f, 0.35f);       // plinth
        Band(3.4f, 3.7f, 0.2f);      // string course (sill band)
        Band(12.1f, 12.5f, 0.3f);    // cornice, lower step
        Band(12.5f, H, 0.6f);        // cornice, upper step

        // Pilasters between bays (inside) and buttresses (outside).
        for (int k = 1; k < Bays; k++)
        {
            float x = x0 + k * BayWidth;
            b.Box(new Vector3(x - 0.6f, 0f, 0f), new Vector3(x + 0.6f, 1.2f, 0.6f), 4 | 16);
            b.Box(new Vector3(x - 0.45f, 1.2f, 0f), new Vector3(x + 0.45f, 11.6f, 0.45f), 4 | 8 | 16);
            b.Box(new Vector3(x - 0.6f, 11.6f, 0f), new Vector3(x + 0.6f, 12.1f, 0.6f), 16);

            b.Box(new Vector3(x - 0.65f, 0f, -T - 1.7f), new Vector3(x + 0.65f, 8.5f, -T), 4 | 32);
            b.Box(new Vector3(x - 0.55f, 8.5f, -T - 1f), new Vector3(x + 0.55f, 11.5f, -T), 4 | 32);
            // Sloped water table on the lower step.
            b.Stone(new Vector3(x - 0.65f, 8.5f, -T - 1.7f), new Vector3(x + 0.65f, 8.5f, -T - 1.7f),
                    new Vector3(x + 0.65f, 9.2f, -T - 1f), new Vector3(x - 0.65f, 9.2f, -T - 1f), new Vector3(0f, 1f, -1f));
            b.StoneTri(new Vector3(x - 0.65f, 8.5f, -T - 1.7f), new Vector3(x - 0.65f, 9.2f, -T - 1f), new Vector3(x - 0.65f, 8.5f, -T - 1f), Vector3.left);
            b.StoneTri(new Vector3(x + 0.65f, 8.5f, -T - 1.7f), new Vector3(x + 0.65f, 9.2f, -T - 1f), new Vector3(x + 0.65f, 8.5f, -T - 1f), Vector3.right);
        }

        return b.ToMesh();
    }

    // ---------- Portraits ----------

    /// <summary>Gold frame + canvas. Origin = frame back centre; faces +z; canvas recessed into the frame.</summary>
    private static Mesh BuildPortrait(int index)
    {
        var b = new Builder(1);
        float hw = PortraitW * 0.5f, hh = PortraitH * 0.5f, bw = PortraitBorder;
        float front = 0.2f, canvasZ = 0.12f;
        Rect fuv = PixelPortraitGenerator.FrameUv;

        // Frame strip: quad a-b-c-d with u along a->b (length), v across a->d.
        void Strip(Vector3 a, Vector3 bb, Vector3 c, Vector3 d, Vector3 n)
        {
            int ia = b.Add(a, new Vector2(fuv.xMin, fuv.yMin)), ib = b.Add(bb, new Vector2(fuv.xMax, fuv.yMin));
            int ic = b.Add(c, new Vector2(fuv.xMax, fuv.yMax)), id = b.Add(d, new Vector2(fuv.xMin, fuv.yMax));
            b.Tri(0, ia, ib, ic, n);
            b.Tri(0, ia, ic, id, n);
        }

        Vector3 O(float x, float y, float z) => new(x, y, z);
        float ix = hw - bw, iy = hh - bw;
        // Front faces (mitred trapezoids, outer edge = v 0).
        Strip(O(-hw, -hh, front), O(hw, -hh, front), O(ix, -iy, front), O(-ix, -iy, front), Vector3.forward);
        Strip(O(hw, hh, front), O(-hw, hh, front), O(-ix, iy, front), O(ix, iy, front), Vector3.forward);
        Strip(O(-hw, hh, front), O(-hw, -hh, front), O(-ix, -iy, front), O(-ix, iy, front), Vector3.forward);
        Strip(O(hw, -hh, front), O(hw, hh, front), O(ix, iy, front), O(ix, -iy, front), Vector3.forward);
        // Outer sides.
        Strip(O(-hw, -hh, 0f), O(hw, -hh, 0f), O(hw, -hh, front), O(-hw, -hh, front), Vector3.down);
        Strip(O(hw, hh, 0f), O(-hw, hh, 0f), O(-hw, hh, front), O(hw, hh, front), Vector3.up);
        Strip(O(-hw, hh, 0f), O(-hw, -hh, 0f), O(-hw, -hh, front), O(-hw, hh, front), Vector3.left);
        Strip(O(hw, -hh, 0f), O(hw, hh, 0f), O(hw, hh, front), O(hw, -hh, front), Vector3.right);
        // Inner sides down to the canvas.
        Strip(O(-ix, -iy, canvasZ), O(ix, -iy, canvasZ), O(ix, -iy, front), O(-ix, -iy, front), Vector3.up);
        Strip(O(ix, iy, canvasZ), O(-ix, iy, canvasZ), O(-ix, iy, front), O(ix, iy, front), Vector3.down);
        Strip(O(-ix, iy, canvasZ), O(-ix, -iy, canvasZ), O(-ix, -iy, front), O(-ix, iy, front), Vector3.right);
        Strip(O(ix, -iy, canvasZ), O(ix, iy, canvasZ), O(ix, iy, front), O(ix, -iy, front), Vector3.left);

        // Canvas.
        Rect uv = PixelPortraitGenerator.PortraitUv(index);
        int c0 = b.Add(O(-ix, -iy, canvasZ), new Vector2(uv.xMin, uv.yMin));
        int c1 = b.Add(O(ix, -iy, canvasZ), new Vector2(uv.xMax, uv.yMin));
        int c2 = b.Add(O(ix, iy, canvasZ), new Vector2(uv.xMax, uv.yMax));
        int c3 = b.Add(O(-ix, iy, canvasZ), new Vector2(uv.xMin, uv.yMax));
        b.Tri(0, c0, c1, c2, Vector3.forward);
        b.Tri(0, c0, c2, c3, Vector3.forward);
        return b.ToMesh();
    }

    // ---------- Stained glass ----------

    private static void BakeGlass()
    {
        var px = new Color[GlassW * GlassH];
        for (int i = 0; i < px.Length; i++)
            px[i] = Color.black;
        for (int y = 0; y < 48; y++)
        for (int x = 0; x < 16; x++)
        {
            px[y * GlassW + x] = LancetPixel(x, y, false);
            px[y * GlassW + 16 + x] = LancetPixel(x, y, true);
        }
        for (int y = 0; y < 64; y++)
        for (int x = 0; x < 64; x++)
            px[y * GlassW + 32 + x] = RosePixel(x, y);

        var tex = new Texture2D(GlassW, GlassH, TextureFormat.RGBA32, false);
        tex.SetPixels(px);
        tex.Apply();
        File.WriteAllBytes(GlassTexPath, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(GlassTexPath);
        PixelPortraitGenerator.PixelImport(GlassTexPath);
    }

    private static readonly Color Lead = new(0.03f, 0.02f, 0.03f);
    private static readonly Color GRed = new(0.85f, 0.07f, 0.09f), GBlue = new(0.12f, 0.45f, 1f);
    private static readonly Color GViolet = new(0.45f, 0.18f, 0.9f), GGold = new(1f, 0.68f, 0.18f);
    private static readonly Color GPale = new(0.55f, 0.6f, 0.75f);

    private static Color Vary(Color c, int x, int y, int seed) => c * Mathf.Lerp(0.78f, 1.1f, Hash(x, y, seed));

    /// <summary>16 x 48 lancet: border, diamond quarries, three medallions. variant = blue instead of red.</summary>
    private static Color LancetPixel(int x, int y, bool variant)
    {
        Color main = variant ? GBlue : GRed, second = variant ? GViolet : GBlue;
        if (x == 0 || x == 15)
            return Lead;
        if (x == 1 || x == 14)
            return Vary((y / 3) % 2 == 0 ? (variant ? GRed : GGold) : second, x, y / 3, 3);
        if (x == 2 || x == 13)
            return Lead;
        // Medallions.
        foreach (float my in new[] { 9.5f, 23.5f, 37.5f })
        {
            float d = new Vector2(x - 7.5f, y - my).magnitude;
            if (d < 5.6f)
            {
                if (d > 4.7f)
                    return Lead;
                if (d < 1.6f)
                    return Vary(GGold, x, y, 5);
                float a = Mathf.Atan2(y - my, x - 7.5f);
                return (Mathf.FloorToInt((a + Mathf.PI) / (Mathf.PI / 3f)) & 1) == 0 ? Vary(main, x, y, 7) : Vary(second, x, y, 9);
            }
        }
        // Diamond quarries with lead lines.
        if ((x + y) % 5 == 0 || Mod(x - y, 5) == 0)
            return Lead;
        int cell = (x + y) / 5 * 7 + Mod(x - y, 5);
        return Vary(Hash(cell, (x - y) / 5, 13) < 0.25f ? main * 0.8f : GPale, x, y, 11);
    }

    /// <summary>64 x 64 rose: crimson heart, gold trefoil ring, 12 blue petals, 16 roundels, lead tracery.</summary>
    private static Color RosePixel(int x, int y)
    {
        float dx = x - 31.5f, dy = y - 31.5f;
        float r = Mathf.Sqrt(dx * dx + dy * dy);
        float a = Mathf.Atan2(dy, dx) + Mathf.PI; // 0..2pi
        if (r > 31.5f)
            return Color.black;
        if (r > 30f || Mathf.Abs(r - 25.5f) < 0.75f || Mathf.Abs(r - 10f) < 0.8f || Mathf.Abs(r - 5f) < 0.7f)
            return Lead;
        if (r > 25.5f)
        {
            // 16 roundels.
            float seg = Mathf.PI * 2f / 16f;
            float local = (a % seg) - seg * 0.5f;
            float rd = new Vector2(r - 28f, local * 28f).magnitude;
            if (rd > 1.9f && rd < 2.7f)
                return Lead;
            return rd <= 1.9f ? Vary((Mathf.FloorToInt(a / seg) & 1) == 0 ? GRed : GBlue, x, y, 17) : Vary(GViolet, x, y, 19);
        }
        if (r > 10f)
        {
            // 12 petals (pointed lobes) with lead between them.
            float seg = Mathf.PI * 2f / 12f;
            float local = Mathf.Abs((a % seg) - seg * 0.5f) * r; // distance from petal axis (px)
            float half = Mathf.Lerp(3.2f, 1.2f, (r - 10f) / 15.5f) * (r < 22f ? 1f : Mathf.Lerp(1f, 0.2f, (r - 22f) / 3.5f));
            if (Mathf.Abs(local - half) < 0.7f)
                return Lead;
            if (local < half)
                return local < 0.8f ? Vary(GPale, x, y, 23) : Vary(GBlue, x, y, 29);
            return Vary(GRed, x, y, 31);
        }
        if (r > 5f)
        {
            float seg = Mathf.PI * 2f / 12f;
            return (Mathf.FloorToInt(a / seg) & 1) == 0 ? Vary(GGold, x, y, 37) : Vary(GViolet, x, y, 41);
        }
        return Vary(r < 2f ? GGold : GRed, x, y, 43);
    }

    // ---------- Materials (made once) ----------

    private static Material MaterialOnce(string name, System.Action<Material> init)
    {
        string path = $"{MatFolder}/{name}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m != null)
            return m;
        m = new Material(Shader.Find(ShaderName)) { name = name };
        AssetDatabase.CreateAsset(m, path);
        init(m);
        EditorUtility.SetDirty(m);
        return m;
    }

    private static Material StoneMaterial() => MaterialOnce("M_CathedralWall", m =>
    {
        m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/Art/Textures/Floor/T_StoneFloor_Albedo.png"));
        m.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/Art/Textures/Floor/T_StoneFloor_Normal.png"));
        m.SetFloat("_BumpScale", 1.3f);
        m.SetColor("_BaseColor", new Color(0.8f, 0.8f, 0.82f));
        m.SetFloat("_SelfLight", 0.1f);
        m.SetKeyword(new UnityEngine.Rendering.LocalKeyword(m.shader, "_NORMALMAP"), true);
    });

    private static Material GlassMaterial() => MaterialOnce("M_StainedGlass", m =>
    {
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(GlassTexPath);
        m.SetTexture("_BaseMap", tex);
        m.SetTexture("_EmissionMap", tex);
        m.SetColor("_BaseColor", Color.black);
        m.SetFloat("_SelfLight", 0f);
        m.SetColor("_EmissionColor", new Color(1.6f, 1.6f, 1.6f));
    });

    private static Material PortraitMaterial() => MaterialOnce("M_Portraits", m =>
    {
        m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(PixelPortraitGenerator.TexturePath));
        m.SetColor("_BaseColor", Color.white);
        m.SetFloat("_SelfLight", 0.25f);
    });

    // ---------- Assets + scene ----------

    private static Mesh SaveMesh(string name, Mesh built)
    {
        string path = $"{MeshFolder}/{name}.asset";
        var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (mesh == null)
        {
            built.name = name;
            AssetDatabase.CreateAsset(built, path);
            return built;
        }
        // Mesh API copy (CopySerialized leaves the GPU buffer stale until reload).
        mesh.Clear();
        mesh.indexFormat = built.indexFormat;
        mesh.SetVertices(built.vertices);
        mesh.SetNormals(built.normals);
        mesh.SetTangents(built.tangents);
        var uv = new List<Vector2>();
        built.GetUVs(0, uv);
        mesh.SetUVs(0, uv);
        mesh.subMeshCount = built.subMeshCount;
        for (int i = 0; i < built.subMeshCount; i++)
            mesh.SetTriangles(built.GetTriangles(i), i);
        mesh.RecalculateBounds();
        mesh.name = name;
        Object.DestroyImmediate(built);
        EditorUtility.SetDirty(mesh);
        return mesh;
    }

    private static readonly (string name, Vector3 pos, float yaw)[] Sides =
    {
        ("Wall_South", new Vector3(0f, 0f, -HalfSize), 0f),
        ("Wall_East", new Vector3(HalfSize, 0f, 0f), -90f),
        ("Wall_North", new Vector3(0f, 0f, HalfSize), 180f),
        ("Wall_West", new Vector3(-HalfSize, 0f, 0f), 90f),
    };

    private static void PlaceInScene(Mesh wallMesh, Mesh[] portraitMeshes, Material stone, Material glass, Material portraitMat)
    {
        var env = GameObject.Find("Environment");
        if (env == null)
        {
            Debug.LogError("Cathedral walls: no Environment object in the open scene.");
            return;
        }
        int layer = LayerMask.NameToLayer("Environment");
        var flags = GameObjectUtility.GetStaticEditorFlags(env.transform.Find("TestFloor").gameObject);

        Transform root = env.transform.Find("CathedralWalls");
        if (root == null)
        {
            root = new GameObject("CathedralWalls").transform;
            root.SetParent(env.transform, false);
            Undo.RegisterCreatedObjectUndo(root.gameObject, "Build Cathedral Walls");
        }
        root.gameObject.layer = layer;

        var modifier = root.GetComponent<NavMeshModifier>();
        if (modifier == null)
            modifier = root.gameObject.AddComponent<NavMeshModifier>();
        modifier.overrideArea = true;
        modifier.area = 1; // Not Walkable
        var fade = root.GetComponent<CathedralWallFade>();
        if (fade == null)
            fade = root.gameObject.AddComponent<CathedralWallFade>();
        var player = GameObject.Find("Player");
        if (player != null)
        {
            var so = new SerializedObject(fade);
            so.FindProperty("target").objectReferenceValue = player.transform;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        for (int s = 0; s < Sides.Length; s++)
        {
            var (name, pos, yaw) = Sides[s];
            Transform w = root.Find(name);
            if (w == null)
            {
                w = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer), typeof(BoxCollider)).transform;
                w.SetParent(root, false);
            }
            w.localPosition = pos;
            w.localRotation = Quaternion.Euler(0f, yaw, 0f);
            w.gameObject.layer = layer;
            GameObjectUtility.SetStaticEditorFlags(w.gameObject, flags);
            w.GetComponent<MeshFilter>().sharedMesh = wallMesh;
            var wr = w.GetComponent<MeshRenderer>();
            wr.sharedMaterials = new[] { stone, glass };
            // No cast shadows: with the sun in the south-east the south wall would drop a 12 m dark band
            // along the near edge, right where the wall already hides part of the floor.
            wr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var col = w.GetComponent<BoxCollider>();
            col.center = new Vector3(Thickness * 0.5f, Height * 0.5f, -Thickness * 0.5f);
            col.size = new Vector3(2f * HalfSize + Thickness, Height, Thickness);

            // Portraits: every portrait bay of this wall, each painting once per wall, order shifted per wall.
            Transform holder = w.Find("Portraits");
            if (holder == null)
            {
                holder = new GameObject("Portraits").transform;
                holder.SetParent(w, false);
            }
            holder.gameObject.layer = layer;
            int slot = 0;
            for (int bay = 0; bay < Bays; bay++)
            {
                if (KindOf(bay) != BayKind.Portrait)
                    continue;
                int design = (slot + s * 2) % PixelPortraitGenerator.Count;
                string pname = $"Portrait_{slot}";
                Transform p = holder.Find(pname);
                if (p == null)
                {
                    p = new GameObject(pname, typeof(MeshFilter), typeof(MeshRenderer)).transform;
                    p.SetParent(holder, false);
                }
                p.localPosition = new Vector3(BayCentre(bay), PortraitCentreY, PortraitOffset);
                p.localRotation = Quaternion.identity;
                p.gameObject.layer = layer;
                GameObjectUtility.SetStaticEditorFlags(p.gameObject, flags);
                p.GetComponent<MeshFilter>().sharedMesh = portraitMeshes[design];
                p.GetComponent<MeshRenderer>().sharedMaterial = portraitMat;
                slot++;
            }
        }
        EditorSceneManager.MarkSceneDirty(env.scene);
    }

    /// <summary>
    /// PlatformSides (mesh asset updated in place): the drop into the void at HalfSize + Rim, plus a floor rim
    /// (submesh 1, floor material) from the floor edge out under the walls and buttresses. NavMesh ignores it.
    /// </summary>
    private static void RebuildPlatform()
    {
        var env = GameObject.Find("Environment");
        Transform sides = env != null ? env.transform.Find("PlatformSides") : null;
        if (sides == null)
            return;
        float e = HalfSize + Rim, inner = HalfSize, depth = 4f, tile = 8f;
        var b = new Builder(2);

        void Side(Vector3 a, Vector3 c, Vector3 n)
        {
            float len = (c - a).magnitude / tile;
            int i0 = b.Add(a, new Vector2(0f, 0f)), i1 = b.Add(c, new Vector2(len, 0f));
            int i2 = b.Add(c + Vector3.down * depth, new Vector2(len, -depth / tile)), i3 = b.Add(a + Vector3.down * depth, new Vector2(0f, -depth / tile));
            b.Tri(0, i0, i1, i2, n);
            b.Tri(0, i0, i2, i3, n);
        }
        Side(new Vector3(-e, 0f, e), new Vector3(e, 0f, e), Vector3.forward);
        Side(new Vector3(e, 0f, e), new Vector3(e, 0f, -e), Vector3.right);
        Side(new Vector3(e, 0f, -e), new Vector3(-e, 0f, -e), Vector3.back);
        Side(new Vector3(-e, 0f, -e), new Vector3(-e, 0f, e), Vector3.left);

        // Rim ring: UVs = world / floor size, so the floor material's tiling gives the floor's texel density.
        float floorSize = 2f * HalfSize;
        void RimQuad(float xa, float za, float xb, float zb)
        {
            Vector3 p0 = new(xa, 0f, za), p1 = new(xb, 0f, za), p2 = new(xb, 0f, zb), p3 = new(xa, 0f, zb);
            Vector2 U(Vector3 p) => new(p.x / floorSize, p.z / floorSize);
            int i0 = b.Add(p0, U(p0)), i1 = b.Add(p1, U(p1)), i2 = b.Add(p2, U(p2)), i3 = b.Add(p3, U(p3));
            b.Tri(1, i0, i1, i2, Vector3.up);
            b.Tri(1, i0, i2, i3, Vector3.up);
        }
        RimQuad(-e, inner, e, e);
        RimQuad(-e, -e, e, -inner);
        RimQuad(-e, -inner, -inner, inner);
        RimQuad(inner, -inner, e, inner);

        var built = b.ToMesh();
        var mf = sides.GetComponent<MeshFilter>();
        string path = AssetDatabase.GetAssetPath(mf.sharedMesh);
        string name = Path.GetFileNameWithoutExtension(path);
        SaveMesh(name, built);

        var mr = sides.GetComponent<MeshRenderer>();
        var floorMat = env.transform.Find("TestFloor").GetComponent<MeshRenderer>().sharedMaterial;
        mr.sharedMaterials = new[] { mr.sharedMaterials[0], floorMat };
        var mod = sides.GetComponent<NavMeshModifier>();
        if (mod == null)
            mod = sides.gameObject.AddComponent<NavMeshModifier>();
        mod.ignoreFromBuild = true;
        EditorSceneManager.MarkSceneDirty(env.scene);
    }
}
