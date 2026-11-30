using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Top-of-screen run info: survival timer, kill count, "Wave N" banner that fades out.
/// Rebuilds strings only when the shown value changes (once per second / on kills, throttled).
/// </summary>
public class RunHud : MonoBehaviour
{
    [SerializeField] private GameManager game;
    [SerializeField] private EnemySpawner spawner;
    [SerializeField] private Text timerText;
    [SerializeField] private Text killsText;
    [SerializeField] private Text waveBanner;
    [SerializeField] private float bannerHold = 1.2f;
    [SerializeField] private float bannerFade = 0.8f;
    [Tooltip("Seconds between kill label refreshes.")]
    [SerializeField] private float killsRefresh = 0.25f;

    private int shownSecond = -1;
    private int shownKills = -1;
    private float killsTimer;
    private float bannerTimer;
    private Color bannerColor;

    private void Awake()
    {
        if (waveBanner != null)
        {
            bannerColor = waveBanner.color;
            waveBanner.enabled = false;
        }
    }

    private void OnEnable()
    {
        if (spawner != null)
            spawner.WaveStarted += OnWaveStarted;
    }

    private void OnDisable()
    {
        if (spawner != null)
            spawner.WaveStarted -= OnWaveStarted;
    }

    private void OnWaveStarted(int wave)
    {
        if (waveBanner == null)
            return;
        waveBanner.text = $"Wave {wave}";
        waveBanner.color = bannerColor;
        waveBanner.enabled = true;
        bannerTimer = bannerHold + bannerFade;
    }

    private void Update()
    {
        if (game == null)
            return;

        int second = Mathf.FloorToInt(game.ElapsedTime);
        if (second != shownSecond && timerText != null)
        {
            shownSecond = second;
            timerText.text = GameOverPanel.FormatTime(second);
        }

        killsTimer -= Time.unscaledDeltaTime;
        if (killsTimer <= 0f && game.Kills != shownKills && killsText != null)
        {
            killsTimer = killsRefresh;
            shownKills = game.Kills;
            killsText.text = $"Kills {shownKills}";
        }

        if (bannerTimer > 0f && waveBanner != null)
        {
            bannerTimer -= Time.deltaTime;
            if (bannerTimer <= 0f)
            {
                waveBanner.enabled = false;
            }
            else if (bannerTimer < bannerFade)
            {
                Color c = bannerColor;
                c.a *= bannerTimer / bannerFade;
                waveBanner.color = c;
            }
        }
    }
}
