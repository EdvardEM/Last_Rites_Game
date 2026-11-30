using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Top-of-screen boss HP bar with name ("The Archfiend", "Archfiend II", ...). Hidden when no
/// boss lives. The name string is built once per boss; the fill only moves an anchor each frame.
/// </summary>
public class BossHealthBar : MonoBehaviour
{
    [SerializeField] private BossDirector bosses;
    [SerializeField] private GameObject root;
    [SerializeField] private Text nameLabel;
    [SerializeField] private RectTransform fill;

    private ArchfiendEnemy boss;

    private void Awake()
    {
        if (root != null)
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
            nameLabel.text = spawned.Appearance <= 1 ? "The Archfiend" : $"Archfiend {Roman(spawned.Appearance)}";
        if (root != null)
            root.SetActive(true);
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
