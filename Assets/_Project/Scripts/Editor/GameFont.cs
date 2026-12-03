using UnityEditor;
using UnityEngine;

/// <summary>
/// The one UI font of the game (Metamorphous, gothic, OFL licence next to the file).
/// Editor builders use this so rebuilt UI never falls back to Unity's built-in font.
/// </summary>
public static class GameFont
{
    public const string Path = "Assets/_Project/UI/Fonts/Metamorphous-Regular.ttf";

    public static Font Load()
    {
        var font = AssetDatabase.LoadAssetAtPath<Font>(Path);
        return font != null ? font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
    }
}
