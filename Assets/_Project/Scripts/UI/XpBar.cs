using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Top-of-screen XP bar + level label.
/// </summary>
public class XpBar : MonoBehaviour
{
    [SerializeField] private PlayerExperience experience;
    [SerializeField] private RectTransform fill;
    [SerializeField] private Text levelLabel;

    private void OnEnable()
    {
        if (experience != null)
            experience.XpChanged += OnXpChanged;
    }

    private void OnDisable()
    {
        if (experience != null)
            experience.XpChanged -= OnXpChanged;
    }

    private void OnXpChanged(int xp, int toNext, int level)
    {
        Vector2 anchorMax = fill.anchorMax;
        anchorMax.x = toNext > 0 ? Mathf.Clamp01((float)xp / toNext) : 0f;
        fill.anchorMax = anchorMax;
        if (levelLabel != null)
            levelLabel.text = $"Lv {level}";
    }
}
