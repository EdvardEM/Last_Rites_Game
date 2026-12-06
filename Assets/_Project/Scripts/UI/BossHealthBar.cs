using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Top-of-screen boss HP bar with the boss name above it ("Archfiend I", "Archfiend II", ...). Hidden when no
/// boss lives. The name string is built once per boss.
/// Look (user 2026-12-06): magma bar = one Image with Survivors/UI/BossMagmaBar (magma crust outline, molten fluid
/// fill). This drives its own material copy: _Fill, _Lag (damage trail that drains after a delay), _Hit (flash on
/// damage), _T (unscaled time, so it keeps flowing in the pause menu). Built by Tools/Survivors/Build Boss Bar.
/// Pause menu (user 2026-12-06): the bar stays visible. While paused it draws over the menu veil (nested
/// Canvas, sorting override on) and slides down by pausedOffset so it sits under the menu timer.
/// </summary>
public class BossHealthBar : MonoBehaviour
{
    [SerializeField] private BossDirector bosses;
    [SerializeField] private GameObject root;
    [SerializeField] private Text nameLabel;
    [Tooltip("Image with the Survivors/UI/BossMagmaBar material.")]
    [SerializeField] private Graphic magmaBar;
    [Tooltip("Old plain fill, used only when magmaBar is not set.")]
    [SerializeField] private RectTransform fill;
    [Tooltip("Seconds the damage trail waits before it drains.")]
    [SerializeField] private float lagDelay = 0.5f;
    [Tooltip("Bar fraction the trail drains per second.")]
    [SerializeField] private float lagSpeed = 0.35f;
    [SerializeField] private float hitFlashTime = 0.25f;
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
    private Material material;
    private float fraction = 1f, lag = 1f, lagHold, hit;

    private static readonly int FillId = Shader.PropertyToID("_Fill");
    private static readonly int LagId = Shader.PropertyToID("_Lag");
    private static readonly int HitId = Shader.PropertyToID("_Hit");
    private static readonly int TimeId = Shader.PropertyToID("_T");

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
        if (magmaBar != null && magmaBar.material != null)
        {
            // Own instance: the shared asset stays untouched in the editor.
            material = new Material(magmaBar.material);
            magmaBar.material = material;
        }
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
        fraction = lag = 1f;
        lagHold = 0f;
        hit = 0f;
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

        float now = Mathf.Clamp01(boss.Health / Mathf.Max(1f, boss.MaxHealth));
        float dt = Time.unscaledDeltaTime;
        if (now < fraction - 1e-4f)
        {
            hit = 1f;
            lagHold = lagDelay;
        }
        fraction = now;
        if (lag < fraction)
            lag = fraction;
        else if ((lagHold -= Time.deltaTime) <= 0f)
            lag = Mathf.MoveTowards(lag, fraction, lagSpeed * Time.deltaTime); // trail freezes in the pause menu
        hit = Mathf.MoveTowards(hit, 0f, dt / Mathf.Max(0.01f, hitFlashTime));

        if (material != null)
        {
            material.SetFloat(FillId, fraction);
            material.SetFloat(LagId, lag);
            material.SetFloat(HitId, hit);
            material.SetFloat(TimeId, Time.unscaledTime);
        }
        else if (fill != null)
        {
            Vector2 max = fill.anchorMax;
            max.x = fraction;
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
