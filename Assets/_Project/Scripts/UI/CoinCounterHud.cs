using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// HUD coin counter right of the HP bar: pixel-art coin icon + the number of coins held
/// (PlayerWallet). The icon gives a short pop each time coins come in (unscaled time, so it still
/// settles if a level-up pauses the game). Text only changes when the count changes (no per-frame
/// string building).
/// </summary>
public class CoinCounterHud : MonoBehaviour
{
    [SerializeField] private PlayerWallet wallet;
    [SerializeField] private Text count;
    [SerializeField] private RectTransform icon;
    [SerializeField] private float popScale = 1.3f;
    [SerializeField] private float popTime = 0.18f;

    private float popLeft;

    private void OnEnable()
    {
        if (wallet == null)
            wallet = FindAnyObjectByType<PlayerWallet>();
        if (wallet != null)
            wallet.CoinsChanged += OnCoinsChanged;
        SetCount(wallet != null ? wallet.Coins : 0);
    }

    private void OnDisable()
    {
        if (wallet != null)
            wallet.CoinsChanged -= OnCoinsChanged;
    }

    private void OnCoinsChanged(int total, int added)
    {
        SetCount(total);
        popLeft = popTime;
    }

    private void SetCount(int total)
    {
        if (count != null)
            count.text = total.ToString();
    }

    private void Update()
    {
        if (icon == null || popLeft <= 0f)
            return;
        popLeft = Mathf.Max(0f, popLeft - Time.unscaledDeltaTime);
        float t = popLeft / popTime; // 1 -> 0
        icon.localScale = Vector3.one * Mathf.Lerp(1f, popScale, t * t);
    }
}
