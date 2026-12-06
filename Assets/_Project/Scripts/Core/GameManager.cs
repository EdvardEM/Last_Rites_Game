using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Run state: survival timer, game over on player death, restart / quit.
/// </summary>
public class GameManager : MonoBehaviour
{
    [SerializeField] private PlayerHealth player;
    [SerializeField] private PlayerMovement playerMovement;
    [SerializeField] private PlayerExperience playerExperience;
    [SerializeField] private EnemySpawner spawner;
    [SerializeField] private GameOverPanel gameOverPanel;

    [Header("Frame pacing")]
    [Tooltip("FPS cap. Steady frame times feel smoother than uncapped 300+ fps with spikes. <= 0 = uncapped.")]
    [SerializeField] private int targetFrameRate = 240;

    public float ElapsedTime { get; private set; }
    public bool IsGameOver { get; private set; }
    public int Kills { get; private set; }
    public int Level => playerExperience != null ? playerExperience.Level : 1;

    private void Awake()
    {
        Time.timeScale = 1f;
        // vSyncCount must be 0, otherwise Unity ignores targetFrameRate.
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = targetFrameRate > 0 ? targetFrameRate : -1;
    }

    private void OnEnable()
    {
        if (player != null)
            player.Died += OnPlayerDied;
        if (spawner != null)
            spawner.EnemyKilled += OnEnemyKilled;
    }

    private void OnDisable()
    {
        if (player != null)
            player.Died -= OnPlayerDied;
        if (spawner != null)
            spawner.EnemyKilled -= OnEnemyKilled;
    }

    private void OnEnemyKilled(Enemy _) => Kills++;

    private void Update()
    {
        if (!IsGameOver)
            ElapsedTime += Time.deltaTime;
    }

    private void OnPlayerDied()
    {
        IsGameOver = true;
        if (playerMovement != null)
            playerMovement.enabled = false;
        Time.timeScale = 0f;
        if (gameOverPanel != null)
            gameOverPanel.Show(this);
    }

    /// <summary>Debug / test: jump the run clock (difficulty follows). Skip-to-4:50 key uses this.</summary>
    public void DebugSetElapsed(float seconds) => ElapsedTime = Mathf.Max(0f, seconds);

    public void Restart()
    {
        Time.timeScale = 1f;
        CharacterSelectScreen.SkipNextOpen = true; // same character: straight back into a run
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
