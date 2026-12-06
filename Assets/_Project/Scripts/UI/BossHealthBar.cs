using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Top-of-screen boss HP bar with the boss name above it ("Archfiend I", "Archfiend II", ...). Hidden when no
/// boss lives. The name string is built once per boss; the fill only moves an anchor each frame.
/// Pause menu (user 2026-12-06): the bar stays visible. While paused it draws over the menu veil (nested
/// Canvas, sorting override on) and slides down by pausedOffset so it sits under the menu timer.
/// </summary>
public class BossHealthBar : MonoBehaviour
{
    [SerializeField] private BossDirector bosses;
    [SerializeField] private GameObject root;
    [SerializeField] private Text nameLabel;
    [SerializeField] private RectTransform fill;
    [SerializeField] private string bossName = "Archfiend";
    [Tooltip("Moves the bar by this while the pause menu is open (clear of the menu timer).")]
    [SerializeField] private Vector2 pausedOffset = new Vector2(0f, -52f);
    [Tooltip("Sorting order over the HUD canvas while paused, so the menu veil does not cover the bar.")]
    [SerializeField] private int pausedSortingOrder = 50;

    private ArchfiendEnemy boss;
    private RectTransform rootRect;
    private Vector2 basePosition;
    private Canvas layer;
    private bool shownPaused;

    private void Awake()
    {
        if (root == null)
            return;
        rootRect = root.transform as RectTransform;
        if (rootRect != null)
            basePosition = rootRect.anchoredPosition;
        // Own canvas: off = drawn with the HUD as before; on while paused = over the pause veil.
        if (!root.TryGetComponent(out layer))
            layer = root.AddComponent<Canvas>();
        layer.overrideSorting = false;
        root.SetActive(false);
    }

    private void OnEnable()
    {
        if (bosses != null)
            bosses.BossSpawned += OnBossSpawned;
    }

    private void OnDisable()
    {
        if (bosses != null)
            bosses.BossSpawned -= OnBossSpawned;
    }

    private void OnBossSpawned(ArchfiendEnemy spawned)
    {
        boss = spawned;
        if (nameLabel != null)
            nameLabel.text = $"{bossName} {Roman(Mathf.Max(1, spawned.Appearance))}";
        if (root != null)
            root.SetActive(true);
        shownPaused = !PauseMenu.IsPaused; // force the layout pass below
    }

    private void Update()
    {
        if (boss == null)
            return;
        if (!boss.IsAlive)
        {
            boss = null;
            if (root != null)
                root.SetActive(false);
            return;
        }

        bool paused = PauseMenu.IsPaused;
        if (paused != shownPaused)
        {
            shownPaused = paused;
            if (rootRect != null)
                rootRect.anchoredPosition = paused ? basePosition + pausedOffset : basePosition;
            if (layer != null)
            {
                layer.overrideSorting = paused;
                if (paused)
                    layer.sortingOrder = pausedSortingOrder;
            }
        }

        if (fill != null)
        {
            Vector2 max = fill.anchorMax;
            max.x = Mathf.Clamp01(boss.Health / Mathf.Max(1f, boss.MaxHealth));
            fill.anchorMax = max;
        }
    }

    /// <summary>2 -> "II", 4 -> "IV". Good to 3999.</summary>
    public static string Roman(int n)
    {
        if (n <= 0)
            return n.ToString();
        int[] values = { 1000, 900, 500, 400, 100, 90, 50, 40, 10, 9, 5, 4, 1 };
        string[] numerals = { "M", "CM", "D", "CD", "C", "XC", "L", "XL", "X", "IX", "V", "IV", "I" };
        var sb = new System.Text.StringBuilder();
        for (int i = 0; i < values.Length; i++)
            while (n >= values[i])
            {
                sb.Append(numerals[i]);
                n -= values[i];
            }
        return sb.ToString();
    }
}
