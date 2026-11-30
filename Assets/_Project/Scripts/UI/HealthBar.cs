using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Simple HP bar: scales the fill rect's right anchor to current / max.
/// </summary>
public class HealthBar : MonoBehaviour
{
    [SerializeField] private PlayerHealth player;
    [SerializeField] private RectTransform fill;
    [SerializeField] private Text label;

    private void OnEnable()
    {
        if (player != null)
            player.HealthChanged += OnHealthChanged;
    }

    private void OnDisable()
    {
        if (player != null)
            player.HealthChanged -= OnHealthChanged;
    }

    private void OnHealthChanged(float current, float max)
    {
        float t = max > 0f ? Mathf.Clamp01(current / max) : 0f;
        Vector2 anchorMax = fill.anchorMax;
        anchorMax.x = t;
        fill.anchorMax = anchorMax;
        if (label != null)
            label.text = $"{Mathf.CeilToInt(current)} / {Mathf.CeilToInt(max)}";
    }
}
