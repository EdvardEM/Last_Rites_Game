using System.IO;
using UnityEditor;
using UnityEngine;
using static ProceduralNoise;

/// <summary>
/// Purple fog look for the Unholy Pentagram (user 2026-12-03). Edits Prefabs/Weapons/Pentagram.prefab
/// in place (the AuraProjectile, its radius and the WeaponData reference stay): violet steady light,
/// and a "FogBurst" child = local-space particle burst that shoots fog puffs from the centre out to
/// the rim each time the pooled pentagram is launched (= each damage tick; play on awake, one burst).
/// Bakes T_FogPuff (soft noisy puff), makes M_PentagramFog (Survivors/BloodParticle: texture x
/// particle colour, alpha blended) once. The sigil itself is the Survivors/Pentagram shader (M_Pentagram).
/// Menu: Tools/Survivors/Build Pentagram Fog.
/// </summary>
public static class PentagramFogGenerator
{
    private const string PrefabPath = "Assets/_Project/Prefabs/Weapons/Pentagram.prefab";
    private const string TexPath = "Assets/_Project/VFX/Textures/T_FogPuff.png";
    private const string MatPath = "Assets/_Project/Materials/M_PentagramFog.mat";
    /// <summary>Sigil radius at size 1 (AuraProjectile.baseRadius), in prefab-local units.</summary>
    private const float Radius = 2.4f;

    [MenuItem("Tools/Survivors/Build Pentagram Fog")]
    public static void Build()
    {
        var tex = BakePuff();
        var mat = AssetDatabase.LoadAssetAtPath<Material>(MatPath);
        if (mat == null)
        {
            mat = new Material(Shader.Find("Survivors/BloodParticle"));
            AssetDatabase.CreateAsset(mat, MatPath);
            mat.SetTexture("_MainTex", tex);
            mat.SetFloat("_Brightness", 1.15f);
            EditorUtility.SetDirty(mat);
        }

        var root = PrefabUtility.LoadPrefabContents(PrefabPath);
        try
        {
            var aura = root.GetComponent<AuraProjectile>();
            var light = root.GetComponentInChildren<Light>(true);
            if (light != null)
            {
                light.color = new Color(0.55f, 0.22f, 1f);
                light.range = 5f;
                light.intensity = 0.6f;
            }
            var so = new SerializedObject(aura);
            so.FindProperty("glowIntensity").floatValue = 0.6f;
            so.ApplyModifiedPropertiesWithoutUndo();

            var burst = root.transform.Find("FogBurst");
            if (burst == null)
            {
                burst = new GameObject("FogBurst").transform;
                burst.SetParent(root.transform, false);
            }
            burst.gameObject.layer = root.layer;
            burst.localPosition = new Vector3(0f, 0.12f, 0f);
            burst.localRotation = Quaternion.identity;
            burst.localScale = Vector3.one;
            BuildBurst(burst.gameObject, mat);

            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
        AssetDatabase.SaveAssets();
        Debug.Log("Pentagram fog built.");
    }

    private static void BuildBurst(GameObject go, Material mat)
    {
        if (!go.TryGetComponent(out ParticleSystem ps))
            ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.duration = 1f;
        main.loop = false;
        main.playOnAwake = true; // pool activation (= each tick) plays one burst
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.42f, 0.52f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(6.5f, 8f); // reaches the rim (2.4) with the slow-down below
        main.startSize = new ParticleSystem.MinMaxCurve(0.9f, 1.4f);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.62f, 0.26f, 0.95f, 0.6f), new Color(0.38f, 0.1f, 0.62f, 0.55f));
        main.simulationSpace = ParticleSystemSimulationSpace.Local; // stays on the sigil while the player moves
        main.scalingMode = ParticleSystemScalingMode.Hierarchy;   // follows weapon size
        main.maxParticles = 64;

        var emission = ps.emission;
        emission.rateOverTime = 0f;
        emission.rateOverDistance = 0f;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 22) });

        // Ring in the floor plane, emitting outward from near the centre.
        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.rotation = new Vector3(90f, 0f, 0f);
        shape.radius = 0.25f;
        shape.radiusThickness = 1f;
        shape.arc = 360f;
        shape.arcMode = ParticleSystemShapeMultiModeValue.Random;

        var vel = ps.velocityOverLifetime;
        vel.enabled = true;
        vel.speedModifier = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0.25f)));

        var size = ps.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.5f), new Keyframe(1f, 1.7f)));

        var rot = ps.rotationOverLifetime;
        rot.enabled = true;
        rot.z = new ParticleSystem.MinMaxCurve(-1f, 1f);

        var col = ps.colorOverLifetime;
        col.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(0.6f, 0.5f, 0.7f), 1f) },
                  new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.12f), new GradientAlphaKey(0.6f, 0.6f), new GradientAlphaKey(0f, 1f) });
        col.color = g;

        var r = go.GetComponent<ParticleSystemRenderer>();
        r.renderMode = ParticleSystemRenderMode.Billboard;
        r.sharedMaterial = mat;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
        r.sortingFudge = -5f; // over the sigil quad
    }

    /// <summary>Soft noisy fog puff, 64 px. RGB = light shading, A = density.</summary>
    private static Texture2D BakePuff()
    {
        const int size = 64;
        Directory.CreateDirectory(Path.GetDirectoryName(TexPath));
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float u = (x + 0.5f) / size, v = (y + 0.5f) / size;
            float px = u * 2f - 1f, py = v * 2f - 1f;
            float r = Mathf.Sqrt(px * px + py * py);
            float n = Fbm(u, v, 4, 4, 2203);
            float n2 = Fbm(u, v, 8, 3, 2207);
            float a = (1f - Smooth(0.25f, 1f, r)) * Mathf.Lerp(0.35f, 1f, n) * Mathf.Lerp(0.7f, 1f, n2);
            float shade = 0.75f + 0.25f * n2;
            tex.SetPixel(x, y, new Color(shade, shade, shade, Mathf.Clamp01(a)));
        }
        tex.Apply();
        File.WriteAllBytes(TexPath, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(TexPath);
        var imp = (TextureImporter)AssetImporter.GetAtPath(TexPath);
        imp.alphaIsTransparency = true;
        imp.mipmapEnabled = true;
        imp.wrapMode = TextureWrapMode.Clamp;
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(TexPath);
    }
}
