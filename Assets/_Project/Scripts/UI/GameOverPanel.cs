using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Shown on player death. Time survived, kills, level, held weapons + Restart / Quit.
/// Saved inactive in the scene; Show() activates it.
/// </summary>
public class GameOverPanel : MonoBehaviour
{
    [SerializeField] private Text timeText;
    [SerializeField] private Text weaponsText;
    [SerializeField] private PlayerWeapons weapons;
    [SerializeField] private UpgradeSettings upgradeSettings;
    [SerializeField] private Button restartButton;
    [SerializeField] private Button quitButton;

    private GameManager game;

    private void Awake()
    {
        restartButton.onClick.AddListener(() => game?.Restart());
        quitButton.onClick.AddListener(() => game?.Quit());
    }

    public void Show(GameManager gameManager)
    {
        game = gameManager;
        timeText.text = $"Survived {FormatTime(gameManager.ElapsedTime)}   ·   Kills {gameManager.Kills}   ·   Level {gameManager.Level}";
        if (weaponsText != null)
            weaponsText.text = DescribeWeapons();
        gameObject.SetActive(true);
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(restartButton.gameObject);
    }

    private string DescribeWeapons()
    {
        if (weapons == null)
            return "";
        var sb = new System.Text.StringBuilder();
        foreach (WeaponInstance w in weapons.Weapons)
        {
            if (sb.Length > 0)
                sb.Append("   ·   ");
            if (upgradeSettings != null)
                sb.Append("<color=#").Append(ColorUtility.ToHtmlStringRGB(upgradeSettings.RarityColor(w.Rarity))).Append('>');
            sb.Append(WeaponSlotsHud.Describe(w));
            if (upgradeSettings != null)
                sb.Append("</color>");
        }
        return sb.ToString();
    }

    public static string FormatTime(float seconds)
    {
        int total = Mathf.FloorToInt(seconds);
        return $"{total / 60:00}:{total % 60:00}";
    }
}
