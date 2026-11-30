using UnityEngine;

/// <summary>
/// Spawn + scaling tuning. M2 = steady trickle only.
/// M5 adds waves and HP / damage / spawn-rate curves (see Spawning_Scaling.md).
/// </summary>
[CreateAssetMenu(fileName = "DifficultySettings", menuName = "Survivors/Difficulty Settings")]
public class DifficultySettings : ScriptableObject
{
    [Header("Trickle spawning")]
    [Tooltip("Enemies spawned per second between waves.")]
    [Min(0f)] public float spawnsPerSecond = 0.5f;

    [Header("Spawn ring around player (m)")]
    [Min(0f)] public float spawnRadiusMin = 18f;
    [Min(0f)] public float spawnRadiusMax = 22f;

    [Header("Performance")]
    [Tooltip("Hard cap on living enemies. At cap, no new spawns.")]
    [Min(1)] public int maxAliveEnemies = 250;

    private void OnValidate()
    {
        spawnRadiusMax = Mathf.Max(spawnRadiusMin, spawnRadiusMax);
    }
}
