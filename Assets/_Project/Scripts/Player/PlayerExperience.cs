using System;
using UnityEngine;

/// <summary>
/// XP + level. Each level-up raises LeveledUp once (several in a row if a big pickup overflows).
/// </summary>
public class PlayerExperience : MonoBehaviour
{
    [SerializeField] private PlayerData data;

    public int Level { get; private set; } = 1;
    public int Xp { get; private set; }
    public int XpToNext => data.XpToNext(Level);

    /// <summary>(xp, xpToNext, level)</summary>
    public event Action<int, int, int> XpChanged;
    /// <summary>New level.</summary>
    public event Action<int> LeveledUp;
    /// <summary>XP amount of one pickup (one gem). Sound hook.</summary>
    public event Action<int> XpCollected;

    /// <summary>Relics (Unlimited Potential): XP x this. Fractions carry over, so +10% works on 1-XP gems.</summary>
    public float XpMultiplier { get; set; } = 1f;
    private float xpCarry;

    private void Start()
    {
        XpChanged?.Invoke(Xp, XpToNext, Level);
    }

    public void AddXp(int amount)
    {
        if (amount <= 0)
            return;

        float scaled = amount * XpMultiplier + xpCarry;
        int gained = Mathf.FloorToInt(scaled);
        xpCarry = scaled - gained;
        Xp += gained;
        XpCollected?.Invoke(amount);
        while (Xp >= XpToNext)
        {
            Xp -= XpToNext;
            Level++;
            LeveledUp?.Invoke(Level);
        }
        XpChanged?.Invoke(Xp, XpToNext, Level);
    }
}
