using System.IO;
using UnityEditor;
using UnityEngine;
using static ProceduralNoise;

/// <summary>
/// Bakes the tileable billowy noise used by the Survivors/VoidFog shader
/// (Assets/_Project/Art/Textures/Fog/T_FogNoise.png). Menu: Tools/Survivors/Bake Fog Noise.
/// </summary>
public static class FogNoiseGenerator
{
    private const string Folder = "Assets/_Project/Art/Textures/Fog";
    public const string NoisePath = Folder + "/T_FogNoise.png";
    private const int Size = 512;

    [MenuItem("Tools/Survivors/Bake Fog Noise")]
    public static void Bake()
    {
        var px = new Color32[Size * Size];
        for (int y = 0; y < Size; y++)
        for (int x = 0; x < Size; x++)
        {
            float u = (x + 0.5f) / Size, v = (y + 0.5f) / Size;
            // Domain-warped fbm: soft, billowy clouds instead of grainy noise.
            float wu = u + (Fbm(u, v, 3, 3, 501) - 0.5f) * 0.25f;
            float wv = v + (Fbm(u, v, 3, 3, 509) - 0.5f) * 0.25f;
            float n = Fbm(wu, wv, 4, 5, 523);
            n = Smooth(0.2f, 0.8f, n);
            byte g = (byte)Mathf.RoundToInt(n * 255f);
            px[y * Size + x] = new Color32(g, g, g, 255);
        }

        Directory.CreateDirectory(Folder);
        var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
        tex.SetPixels32(px);
        tex.Apply();
        File.WriteAllBytes(NoisePath, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.Refresh();

        var imp = (TextureImporter)AssetImporter.GetAtPath(NoisePath);
        imp.sRGBTexture = false;
        imp.wrapMode = TextureWrapMode.Repeat;
        imp.mipmapEnabled = true;
        imp.SaveAndReimport();
        Debug.Log("Fog noise baked: " + NoisePath);
    }
}
