using UnityEngine;

/// <summary>
/// Tuning numbers for the player. One asset per character.
/// </summary>
[CreateAssetMenu(fileName = "PlayerData", menuName = "Survivors/Player Data")]
public class PlayerData : ScriptableObject
{
    [Header("Movement")]
    [Tooltip("Top speed in m/s.")]
    [Min(0f)] public float moveSpeed = 5f;

    [Tooltip("How fast the player reaches top speed (and stops), in m/s².")]
    [Min(0f)] public float acceleration = 40f;

    [Tooltip("Body turn speed in degrees per second.")]
    [Min(0f)] public float turnSpeed = 720f;

    [Header("Health")]
    [Min(1f)] public float maxHealth = 100f;

    [Tooltip("Seconds of invulnerability after taking a hit.")]
    [Min(0f)] public float invulnerabilityDuration = 0.5f;

    [Header("Pickups")]
    [Tooltip("XP gems inside this radius fly to the player (m).")]
    [Min(0f)] public float pickupRadius = 2f;

    [Header("Leveling: xpToNext = xpBase + xpPerLevel * (level - 1)")]
    [Min(1)] public int xpBase = 5;
    [Min(0)] public int xpPerLevel = 10;

    public int XpToNext(int level) => xpBase + xpPerLevel * (level - 1);
}
