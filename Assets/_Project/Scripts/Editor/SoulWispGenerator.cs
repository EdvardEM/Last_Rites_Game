using UnityEditor;
using UnityEngine;

/// <summary>
/// Menu Tools/Survivors/Build Soul Wisp. XP gems look like the souls slain enemies leave behind:
/// a teardrop "ghost flame" (round bulb, tapering curled tip) with shader Survivors/SoulWisp
/// (see-through blue body, bright rim, glowing core, swaying tip that breaks into wisps).
/// Same footprint as the old crystal shard (~0.3 x 0.38 m). Mesh + prefab updated in place,
/// material made once (hand tuning wins).
/// </summary>
public static class SoulWispGenerator
{
    private const string MeshPath = "Assets/_Project/Art/Meshes/SoulWisp.asset";
    private const string MaterialPath = "Assets/_Project/Materials/M_SoulWisp.mat";
    private const string PrefabPath = "Assets/_Project/Prefabs/Pickups/XpGem.prefab";
    private const string ShaderName = "Survivors/SoulWisp";
    private const string VisualChild = "Visual";
    private const string SoulChild = "Soul";
    private const string OldChild = "Shard";

    private const float BulbRadius = 0.14f;
    private const float Height = 0.38f;
    private const float BulbPart = 0.35f;    // share of the height below the widest point
    private const float TaperPower = 1.5f;
    private const float TipCurl = 0.05f;     // tip leans sideways like a flame tongue
    private const int Rings = 24;
    private const int Segments = 20;

    [MenuItem("Tools/Survivors/Build Soul Wisp")]
    public static void Build()
    {
        Mesh mesh = BuildMesh();
        Material material = GetOrCreateMaterial();
        UpdatePrefab(mesh, material);
        AssetDatabase.SaveAssets();
        Debug.Log("Soul wisp built: " + MeshPath + " on " + PrefabPath);
    }

    private static float Radius(float t)
    {
        if (t <= BulbPart)
        {
            float k = (t - BulbPart) / BulbPart;            // -1 at the bottom, 0 at the widest point
            return BulbRadius * Mathf.Sqrt(Mathf.Max(0f, 1f - k * k));
        }
        float u = (t - BulbPart) / (1f - BulbPart);
        return BulbRadius * Mathf.Pow(1f - u, TaperPower);
    }

    private static float Curl(float t) => TipCurl * Mathf.Pow(Mathf.Max(0f, t - BulbPart) / (1f - BulbPart), 2f);

    /// <summary>Surface of revolution, centred on the old shard's centre, uv = (around, up), analytic normals.</summary>
    private static Mesh BuildMesh()
    {
        float bottom = -Height * 0.45f;
        int columns = Segments + 1;                      // seam column duplicated for uv
        var vertices = new Vector3[(Rings + 1) * columns];
        var normals = new Vector3[vertices.Length];
        var uvs = new Vector2[vertices.Length];

        for (int r = 0; r <= Rings; r++)
        {
            // Denser rings in the bulb, where the silhouette curves most.
            float t = Mathf.Pow((float)r / Rings, 1.15f);
            float radius = Radius(t);
            float y = bottom + t * Height;
            const float e = 0.002f;
            float dr = (Radius(Mathf.Min(1f, t + e)) - Radius(Mathf.Max(0f, t - e))) / (2f * e);
            var profileNormal = new Vector2(Height, -dr).normalized; // (radial, up)
            if (r == 0)
                profileNormal = new Vector2(0f, -1f);
            else if (r == Rings)
                profileNormal = new Vector2(0f, 1f);

            for (int s = 0; s < columns; s++)
            {
                float a = (float)s / Segments * Mathf.PI * 2f;
                float cos = Mathf.Cos(a), sin = Mathf.Sin(a);
                int i = r * columns + s;
                vertices[i] = new Vector3(cos * radius + Curl(t), y, sin * radius);
                normals[i] = new Vector3(cos * profileNormal.x, profileNormal.y, sin * profileNormal.x).normalized;
                uvs[i] = new Vector2((float)s / Segments, t);
            }
        }

        var triangles = new int[Rings * Segments * 6];
        int n = 0;
        for (int r = 0; r < Rings; r++)
            for (int s = 0; s < Segments; s++)
            {
                int a = r * columns + s, b = a + 1, c = a + columns, d = c + 1;
                triangles[n++] = a; triangles[n++] = c; triangles[n++] = b;
                triangles[n++] = b; triangles[n++] = c; triangles[n++] = d;
            }

        var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(MeshPath);
        if (mesh == null)
        {
            mesh = new Mesh { name = "SoulWisp" };
            AssetDatabase.CreateAsset(mesh, MeshPath);
        }
        // Mesh API, not CopySerialized (stale GPU buffer until reload).
        mesh.Clear();
        mesh.vertices = vertices;
        mesh.normals = normals;
        mesh.uv = uvs;
        mesh.triangles = triangles;
        mesh.RecalculateBounds();
        // Room for the shader's tip sway.
        Bounds bounds = mesh.bounds;
        bounds.Expand(0.08f);
        mesh.bounds = bounds;
        EditorUtility.SetDirty(mesh);
        return mesh;
    }

    private static Material GetOrCreateMaterial()
    {
        var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
        if (material != null)
            return material;
        material = new Material(Shader.Find(ShaderName)) { name = "M_SoulWisp" };
        AssetDatabase.CreateAsset(material, MaterialPath);
        return material;
    }

    private static void UpdatePrefab(Mesh mesh, Material material)
    {
        GameObject root = PrefabUtility.LoadPrefabContents(PrefabPath);
        try
        {
            Transform visual = root.transform.Find(VisualChild);
            if (visual == null)
            {
                Debug.LogError("XpGem has no Visual child: " + PrefabPath);
                return;
            }
            Transform old = visual.Find(OldChild);
            if (old != null)
                Object.DestroyImmediate(old.gameObject);

            Transform soul = visual.Find(SoulChild);
            if (soul == null)
            {
                soul = new GameObject(SoulChild).transform;
                soul.SetParent(visual, false);
            }
            soul.gameObject.layer = root.layer;
            soul.localPosition = Vector3.zero;
            soul.localRotation = Quaternion.identity;
            soul.localScale = Vector3.one;

            var filter = soul.GetComponent<MeshFilter>();
            if (filter == null)
                filter = soul.gameObject.AddComponent<MeshFilter>();
            filter.sharedMesh = mesh;
            var renderer = soul.GetComponent<MeshRenderer>();
            if (renderer == null)
                renderer = soul.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            renderer.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;

            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }
}
