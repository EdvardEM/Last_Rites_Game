using UnityEditor;
using UnityEngine;

/// <summary>
/// The one UI font of the game: Exocet Heavy (Diablo's font, all caps; user 2026-12-06, was Metamorphous).
/// File supplied by the user in Assets/_Project/Font (EXH = Heavy, EXL = Light, unused).
/// Editor builders use this so rebuilt UI never falls back to Unity's built-in font.
/// </summary>
public static class GameFont
{
    public const string Path = "Assets/_Project/Font/films.EXH_____.ttf";

    public static Font Load()
    {
        var font = AssetDatabase.LoadAssetAtPath<Font>(Path);
        return font != null ? font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
    }
}
