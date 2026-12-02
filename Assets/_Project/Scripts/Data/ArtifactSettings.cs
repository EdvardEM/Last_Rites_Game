using UnityEngine;

/// <summary>Artifact pool + limits + card colour (artifacts roll no rarity).</summary>
[CreateAssetMenu(fileName = "ArtifactSettings", menuName = "Survivors/Artifact Settings")]
public class ArtifactSettings : ScriptableObject
{
    public ArtifactData[] artifactPool;
    [Tooltip("Most different artifacts held at once.")]
    [Min(1)] public int maxHeld = 4;
    [Tooltip("Card fluid + HUD colour for artifacts.")]
    public Color cardColor = new(0.2f, 0.75f, 0.7f);
}
