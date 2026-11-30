using UnityEngine;

/// <summary>
/// Waves, trickle and endless scaling (Spawning_Scaling.md 3). All values are functions of
/// t = minutes survived, so difficulty never stops growing. Tune in the Inspector.
/// </summary>
[CreateAssetMenu(fileName = "DifficultySettings", menuName = "Survivors/Difficulty Settings")]
public class DifficultySettings : ScriptableObject
{
    [Header("Trickle: base * growth^t enemies per second")]
    [Min(0f)] public float spawnsPerSecond = 0.5f;
    [Tooltip("Multiplier per minute (1.12 = +12% per minute, compounding).")]
    [Min(1f)] public float trickleGrowthPerMinute = 1.12f;

    [Header("Waves: burst of base + perMinute * t enemies")]
    [Min(0)] public int waveSizeBase = 5;
    [Min(0f)] public float waveSizePerMinute = 2f;
    [Tooltip("Seconds between waves at t = 0. Shrinks by intervalDropPerMinute down to minWaveInterval.")]
    [Min(1f)] public float waveIntervalStart = 20f;
    [Min(0f)] public float waveIntervalDropPerMinute = 0.6f;
    [Min(1f)] public float minWaveInterval = 8f;
    [Tooltip("Wave enemies spawned per frame, so a big wave never spikes one frame.")]
    [Min(1)] public int waveSpawnsPerFrame = 8;

    [Header("Enemy stat multipliers: 1 + perMinute * t")]
    [Min(0f)] public float healthPerMinute = 0.20f;
    [Min(0f)] public float damagePerMinute = 0.15f;

    [Header("Spawn ring around player (m)")]
    [Min(0f)] public float spawnRadiusMin = 18f;
    [Min(0f)] public float spawnRadiusMax = 22f;

    [Header("Performance")]
    [Tooltip("Hard cap on living enemies. At cap, no new spawns; HP / damage keep scaling.")]
    [Min(1)] public int maxAliveEnemies = 250;
    [Tooltip("Enemies further than this from the player (m) jump back to the spawn ring.")]
    [Min(1f)] public float recycleDistance = 30f;

    public float TrickleRate(float minutes) => spawnsPerSecond * Mathf.Pow(trickleGrowthPerMinute, minutes);
    public int WaveSize(float minutes) => waveSizeBase + Mathf.FloorToInt(waveSizePerMinute * minutes);
    public float WaveInterval(float minutes) => Mathf.Max(minWaveInterval, waveIntervalStart - waveIntervalDropPerMinute * minutes);
    public float HealthMultiplier(float minutes) => 1f + healthPerMinute * minutes;
    public float DamageMultiplier(float minutes) => 1f + damagePerMinute * minutes;

    private void OnValidate()
    {
        spawnRadiusMax = Mathf.Max(spawnRadiusMin, spawnRadiusMax);
        recycleDistance = Mathf.Max(spawnRadiusMax + 1f, recycleDistance);
    }
}
