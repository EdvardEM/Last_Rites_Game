using System;
using UnityEngine;

/// <summary>
/// Coins the player has picked up this run (CoinCounterHud shows it). Resets with the run: the
/// scene reloads on restart.
/// </summary>
public class PlayerWallet : MonoBehaviour
{
    public int Coins { get; private set; }

    /// <summary>Raised after coins are added. Args = new total, amount added.</summary>
    public event Action<int, int> CoinsChanged;

    public void AddCoins(int amount)
    {
        if (amount <= 0)
            return;
        Coins += amount;
        CoinsChanged?.Invoke(Coins, amount);
    }
}
