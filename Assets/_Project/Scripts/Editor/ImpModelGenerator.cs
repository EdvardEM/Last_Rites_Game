using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Menu Tools/Survivors/Build Imp. Puts the imported imp model (Prefabs/Enemies/Imp_model/imp.fbx) on Imp.prefab.
/// The skinned mesh is baked once in the clip pose below into a static mesh: 250 imps with Animators + skinning
/// would cost too much frame time, a static mesh batches (SRP Batcher). EnemyScurry adds a cheap run hop.
/// Mesh asset and prefab are updated in place (never deleted). Material is made once, then left to hand tuning.
/// </summary>
public static class ImpModelGenerator
{
    private const string ModelPath = "Assets/_Project/Prefabs/Enemies/Imp_model/imp.fbx";
    private const string AlbedoPath = "Assets/_Project/Prefabs/Enemies/Imp_model/textures/imp_albedo.png";
    private const string EmissionPath = "Assets/_Project/Prefabs/Enemies/Imp_model/textures/imp_emission.png";
    private const string OutFolder = "Assets/_Project/Art/Characters/Imp";
    private const string MeshPath = OutFolder + "/Imp_Baked.asset";
    private const string MaterialPath = OutFolder + "/M_Imp.mat";
    private const string PrefabPath = "Assets/_Project/Prefabs/Enemies/Imp.prefab";
    private const string PoseClip = "Imp_Rig|Imp_ReferencePose";
    private const string ModelChild = "Model";
    private const float HitFlashBoost = 4f;

    /// <summary>Old primitive look (capsule body + sphere eyes), removed from the prefab.</summary>
    private static readonly string[] OldChildren = { "Body", "Eye" };

    [MenuItem("Tools/Survivors/Build Imp")]
    public static void Build()
    {
        if (!AssetDatabase.IsValidFolder(OutFolder))
            AssetDatabase.CreateFolder("Assets/_Project/Art/Characters", "Imp");

        SetupTexture(AlbedoPath);
        SetupTexture(EmissionPath);
        Mesh mesh = BakeMesh();
        Material material = GetOrCreateMaterial();
        UpdatePrefab(mesh, material);
        AssetDatabase.SaveAssets();
        Debug.Log("Imp built: " + MeshPath + " on " + PrefabPath);
    }

    /// <summary>Point filter = same pixel look as the reaper's textures.</summary>
    private static void SetupTexture(string path)
    {
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        if (importer == null || importer.filterMode == FilterMode.Point)
            return;
        importer.filterMode = FilterMode.Point;
        importer.SaveAndReimport();
    }

    /// <summary>Samples the pose clip on a temp instance, bakes the skin and stores it in imp root space.</summary>
    private static Mesh BakeMesh()
    {
        var source = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
        var clip = AssetDatabase.LoadAllAssetsAtPath(ModelPath).OfType<AnimationClip>()
            .FirstOrDefault(c => c.name == PoseClip);
        var instance = Object.Instantiate(source);
        try
        {
            if (clip != null)
                clip.SampleAnimation(instance, 0f);
            else
                Debug.LogWarning("Imp pose clip not found, baking bind pose: " + PoseClip);

            var skin = instance.GetComponentInChildren<SkinnedMeshRenderer>();
            var baked = new Mesh();
            skin.BakeMesh(baked, true);

            // BakeMesh is in the skin transform's space; move it to the root (feet at y 0, facing +Z).
            Matrix4x4 toRoot = instance.transform.worldToLocalMatrix * skin.transform.localToWorldMatrix;
            Vector3[] vertices = baked.vertices;
            Vector3[] normals = baked.normals;
            for (int i = 0; i < vertices.Length; i++)
            {
                vertices[i] = toRoot.MultiplyPoint3x4(vertices[i]);
                normals[i] = toRoot.MultiplyVector(normals[i]).normalized;
            }

            // Stand on the floor even if the crouch pose sinks or lifts the feet.
            float minY = vertices.Min(v => v.y);
            for (int i = 0; i < vertices.Length; i++)
                vertices[i].y -= minY;

            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(MeshPath);
            if (mesh == null)
            {
                mesh = new Mesh { name = "Imp_Baked" };
                AssetDatabase.CreateAsset(mesh, MeshPath);
            }

            // Copy via the Mesh API (CopySerialized leaves the GPU buffer stale until reload).
            mesh.Clear();
            mesh.vertices = vertices;
            mesh.normals = normals;
            mesh.uv = baked.uv;
            mesh.subMeshCount = baked.subMeshCount;
            for (int s = 0; s < baked.subMeshCount; s++)
                mesh.SetTriangles(baked.GetTriangles(s), s);
            mesh.RecalculateBounds();
            mesh.RecalculateTangents();
            EditorUtility.SetDirty(mesh);
            Object.DestroyImmediate(baked);
            return mesh;
        }
        finally
        {
            Object.DestroyImmediate(instance);
        }
    }

    /// <summary>Simple Lit like the reaper. Emission map = eyes + horn rims, HDR x3 for bloom (model README).</summary>
    private static Material GetOrCreateMaterial()
    {
        var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
        if (material != null)
            return material;

        material = new Material(Shader.Find("Universal Render Pipeline/Simple Lit")) { name = "M_Imp" };
        material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(AlbedoPath));
        material.SetColor("_BaseColor", Color.white);
        material.SetTexture("_EmissionMap", AssetDatabase.LoadAssetAtPath<Texture2D>(EmissionPath));
        material.SetColor("_EmissionColor", Color.white * 3f);
        material.EnableKeyword("_EMISSION");
        material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        material.SetFloat("_Smoothness", 0.15f);
        AssetDatabase.CreateAsset(material, MaterialPath);
        return material;
    }

    private static void UpdatePrefab(Mesh mesh, Material material)
    {
        GameObject root = PrefabUtility.LoadPrefabContents(PrefabPath);
        try
        {
            for (int i = root.transform.childCount - 1; i >= 0; i--)
            {
                Transform child = root.transform.GetChild(i);
                if (OldChildren.Contains(child.name))
                    Object.DestroyImmediate(child.gameObject);
            }

            Transform model = root.transform.Find(ModelChild);
            if (model == null)
            {
                model = new GameObject(ModelChild).transform;
                model.SetParent(root.transform, false);
            }
            model.gameObject.layer = root.layer;
            model.localPosition = Vector3.zero;
            model.localRotation = Quaternion.identity;
            model.localScale = Vector3.one;

            var filter = model.GetComponent<MeshFilter>();
            if (filter == null)
                filter = model.gameObject.AddComponent<MeshFilter>();
            filter.sharedMesh = mesh;
            var renderer = model.GetComponent<MeshRenderer>();
            if (renderer == null)
                renderer = model.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;

            if (model.GetComponent<EnemyScurry>() == null)
                model.gameObject.AddComponent<EnemyScurry>();

            // A white _BaseColor tint leaves a textured model unchanged: flash brighter than white instead.
            // Only replaces the untouched default, never a hand-tuned colour.
            var enemy = root.GetComponent<Enemy>();
            if (enemy != null)
            {
                var so = new SerializedObject(enemy);
                SerializedProperty flash = so.FindProperty("hitFlashColor");
                if (flash != null && flash.colorValue == Color.white)
                {
                    flash.colorValue = new Color(HitFlashBoost, HitFlashBoost, HitFlashBoost, 1f);
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
            }

            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }
}
