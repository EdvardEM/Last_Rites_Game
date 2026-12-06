using System;
using UnityEngine;

/// <summary>
/// Coins the player has picked up this run (CoinCounterHud shows it). Resets with the run: the
/// scene reloads on restart.
/// </summary>
public class PlayerWallet : MonoBehaviour
{
    public int Coins { get; private set; }
    /// <summary>Gilded Fortune relic: coin value multiplier (1.25 = +25%). Fractions carry to the next coin.</summary>
    public float CoinMultiplier { get; set; } = 1f;

    private float carry;

    /// <summary>Raised after coins are added. Args = new total, amount added.</summary>
    public event Action<int, int> CoinsChanged;

    public void AddCoins(int amount)
    {
        if (amount <= 0)
            return;
        float scaled = amount * Mathf.Max(0f, CoinMultiplier) + carry;
        int gained = Mathf.FloorToInt(scaled);
        carry = scaled - gained;
        if (gained <= 0)
            return;
        Coins += gained;
        CoinsChanged?.Invoke(Coins, gained);
    }
}
