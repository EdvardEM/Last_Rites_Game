using UnityEngine;

/// <summary>
/// Rare drops from dying enemies: magnet (pulls every XP gem on the map) and heart (heals).
/// Each is rolled on its own for every enemy death.
/// </summary>
[CreateAssetMenu(fileName = "PickupSettings", menuName = "Survivors/Pickup Settings")]
public class PickupSettings : ScriptableObject
{
    [Header("Drop chance per enemy death (0-1)")]
    [Range(0f, 1f)] public float magnetChance = 0.01f;
    [Range(0f, 1f)] public float heartChance = 0.02f;

    [Header("Effects")]
    [Min(0f)] public float heartHeal = 30f;

    [Header("Despawn (seconds on the floor, 0 = never)")]
    [Tooltip("Magnet vanishes after this long if not picked up. Clock runs in game time (paused menus stop it).")]
    [Min(0f)] public float magnetLifetime = 60f;
    [Tooltip("Heart vanishes after this long if not picked up. Clock runs in game time (paused menus stop it).")]
    [Min(0f)] public float heartLifetime = 60f;
    [Tooltip("Pickup blinks for this long before it vanishes.")]
    [Min(0f)] public float despawnBlinkTime = 3f;

    [Header("Limits")]
    [Tooltip("Pooled per kind at load = most that can lie on the floor at once. Extra drops are skipped. Capped at 64 (PickupDropper.MaxPoolSize).")]
    [Min(1)] public int maxPerKind = 12;
}
