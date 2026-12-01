using UnityEngine;

/// <summary>
/// Relic pool + elite enemies (who drop relic chests) + chest reel timing.
/// Read by EliteDirector, RelicInventory and RelicChestScreen.
/// </summary>
[CreateAssetMenu(fileName = "RelicSettings", menuName = "Survivors/Relic Settings")]
public class RelicSettings : ScriptableObject
{
    [Tooltip("Relics a chest can land on. Unique ones held already and multicast with no free weapon are skipped.")]
    public RelicData[] relicPool;

    [Header("Elites")]
    [Tooltip("Types that may spawn as an elite (picked by their current spawn weight).")]
    public EnemyData[] eliteTypes;
    [Tooltip("Run minute of the first elite.")]
    [Min(0f)] public float firstEliteMinute = 1.5f;
    [Tooltip("Seconds between elites.")]
    [Min(5f)] public float eliteInterval = 75f;
    [Tooltip("Random +- seconds on each interval.")]
    [Min(0f)] public float eliteIntervalJitter = 15f;
    [Min(1)] public int maxElitesAlive = 3;
    [Tooltip("HP x this on top of the run multiplier.")]
    [Min(1f)] public float eliteHealthMultiplier = 6f;
    [Min(0f)] public float eliteDamageMultiplier = 1.25f;
    [Min(0.5f)] public float eliteScale = 1.35f;
    [Tooltip("Body tint + emission (HDR).")]
    [ColorUsage(false, true)] public Color eliteGlow = new(1.6f, 0.95f, 0.25f);
    [Range(0f, 1f)] public float eliteTint = 0.3f;
    [Tooltip("Emission = eliteGlow x this. High values bloom the elite into a white blob.")]
    [Range(0f, 1f)] public float eliteEmission = 0.12f;
    [Tooltip("Point light that follows each elite.")]
    public Color eliteLightColor = new(1f, 0.75f, 0.3f);
    [Min(0f)] public float eliteLightIntensity = 3f;
    [Min(0f)] public float eliteLightRange = 4f;

    [Header("Chest reel")]
    [Min(0.3f)] public float spinTime = 2.6f;
    [Tooltip("Names on the reel before it stops (more = faster spin).")]
    [Min(4)] public int reelLength = 30;
}
