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

    private void Start()
    {
        XpChanged?.Invoke(Xp, XpToNext, Level);
    }

    public void AddXp(int amount)
    {
        if (amount <= 0)
            return;

        Xp += amount;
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
