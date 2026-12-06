using System;
using UnityEngine;

/// <summary>
/// Player HP with a short invulnerability window after each hit.
/// </summary>
public class PlayerHealth : MonoBehaviour
{
    [SerializeField] private PlayerData data;

    private float invulnerableUntil;

    public float Current { get; private set; }
    public float Max => data.maxHealth * MaxHealthMultiplier;
    /// <summary>Artifact of Vitality: max HP multiplier. Set via SetMaxHealthMultiplier.</summary>
    public float MaxHealthMultiplier { get; private set; } = 1f;
    public bool IsDead { get; private set; }
    public bool IsInvulnerable => Time.time < invulnerableUntil;
    /// <summary>Vitality's Embrace relic: HP regenerated per second (0 = none).</summary>
    public float RegenPerSecond { get; set; }

    private const float RegenTick = 0.5f; // heal in ticks: every HealthChanged rebuilds the HP label string
    private float regenTimer;

    /// <summary>Damage actually taken.</summary>
    public event Action<float> Damaged;
    /// <summary>(current, max)</summary>
    public event Action<float, float> HealthChanged;
    public event Action Died;

    private void Awake()
    {
        Current = data.maxHealth;
    }

    private void Start()
    {
        HealthChanged?.Invoke(Current, Max);
    }

    private void Update()
    {
        if (RegenPerSecond <= 0f || IsDead || Current >= Max)
        {
            regenTimer = 0f;
            return;
        }
        regenTimer += Time.deltaTime; // game time: no regen in menus
        if (regenTimer < RegenTick)
            return;
        Heal(RegenPerSecond * regenTimer);
        regenTimer = 0f;
    }

    /// <summary>New max HP multiplier. Extra max HP is added to current HP too (missing HP stays the same).</summary>
    public void SetMaxHealthMultiplier(float multiplier)
    {
        float oldMax = Max;
        MaxHealthMultiplier = Mathf.Max(0.01f, multiplier);
        if (!IsDead)
            Current = Mathf.Clamp(Current + (Max - oldMax), 1f, Max);
        HealthChanged?.Invoke(Current, Max);
    }

    /// <summary>Restore HP, capped at max. No effect once dead.</summary>
    public void Heal(float amount)
    {
        if (IsDead || amount <= 0f || Current >= Max)
            return;
        Current = Mathf.Min(Max, Current + amount);
        HealthChanged?.Invoke(Current, Max);
    }

    /// <returns>True if the hit landed (not dead, not invulnerable).</returns>
    public bool TakeDamage(float amount)
    {
        if (IsDead || IsInvulnerable || amount <= 0f)
            return false;

        Current = Mathf.Max(0f, Current - amount);
        invulnerableUntil = Time.time + data.invulnerabilityDuration;

        Damaged?.Invoke(amount);
        HealthChanged?.Invoke(Current, Max);

        if (Current <= 0f)
        {
            IsDead = true;
            Died?.Invoke();
        }
        return true;
    }
}
