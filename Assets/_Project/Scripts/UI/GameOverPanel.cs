using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Shown on player death. Time survived, kills, level + Restart / Quit.
/// Held weapons get added in M4.
/// Saved inactive in the scene; Show() activates it.
/// </summary>
public class GameOverPanel : MonoBehaviour
{
    [SerializeField] private Text timeText;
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
        gameObject.SetActive(true);
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(restartButton.gameObject);
    }

    public static string FormatTime(float seconds)
    {
        int total = Mathf.FloorToInt(seconds);
        return $"{total / 60:00}:{total % 60:00}";
    }
}
