using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Pause menu (user 2026-12-05), toggled with Escape (gamepad Start too). Freezes the run (timeScale 0) and shows:
/// run timer at the top, held weapons / artifacts / relics on the left (the weapon + artifact rows reuse
/// WeaponSlotsHud / ArtifactSlotsHud, which refresh on enable), Continue / Restart / Quit in the middle, and per held
/// weapon its total damage + average DPS on the right (WeaponInstance.TotalDamage / AverageDps).
/// Lives on HUD/PauseMenu (always active, reads the key); the visible part is the "Panel" child.
/// Not opened during game over, level-up, relic chest or boss reward (those pause the game themselves).
/// Built by Tools/Survivors/Build Pause Menu (PauseMenuBuilder). Texts are written only when the menu opens.
/// </summary>
public class PauseMenu : MonoBehaviour
{
    [System.Serializable]
    public struct StatRow
    {
        public WeaponSlotsHud.Slot slot;
        public Text damage;
        public Text dps;
    }

    /// <summary>True while the menu is open (GameAudio muffles the music).</summary>
    public static bool IsPaused { get; private set; }

    [SerializeField] private GameObject panel;
    [SerializeField] private Text timerText;
    [SerializeField] private Button continueButton;
    [SerializeField] private Button restartButton;
    [SerializeField] private Button quitButton;
    [Tooltip("Relic grid icons (pickup order). Frames stay visible; an empty cell shows the bare frame.")]
    [SerializeField] private Image[] relicIcons = new Image[0];
    [SerializeField] private StatRow[] statRows = new StatRow[PlayerWeapons.MaxSlots];
    [Tooltip("Gameplay HUD parts hidden while the menu is open (they sit under the menu rows). Restored as they were.")]
    [SerializeField] private GameObject[] hideWhileOpen = new GameObject[0];

    [Header("Refs")]
    [SerializeField] private GameManager game;
    [SerializeField] private PlayerWeapons weapons;
    [SerializeField] private RelicInventory relics;
    [SerializeField] private LevelUpController levelUp;
    [SerializeField] private UpgradeSettings upgradeSettings;

    [Header("Look")]
    [SerializeField] private Color emptyColor = new(0.55f, 0.55f, 0.55f, 0.85f);
    [Range(0f, 1f)] [SerializeField] private float glowAlpha = 0.85f;

    private float resumeTimeScale = 1f;
    private bool[] hiddenWasActive;

    public bool IsOpen => panel != null && panel.activeSelf;

    private void Awake()
    {
        IsPaused = false; // domain reload is off: statics survive play sessions
        if (panel != null)
            panel.SetActive(false);
        if (continueButton != null)
            continueButton.onClick.AddListener(Resume);
        if (restartButton != null)
            restartButton.onClick.AddListener(() =>
            {
                Close();
                if (game != null)
                    game.Restart();
            });
        if (quitButton != null)
            quitButton.onClick.AddListener(() =>
            {
                if (game != null)
                    game.Quit();
            });
    }

    private void OnDestroy()
    {
        if (IsOpen)
            Time.timeScale = resumeTimeScale;
        IsPaused = false;
    }

    private void Update()
    {
        bool pressed = (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
                       || (Gamepad.current != null && Gamepad.current.startButton.wasPressedThisFrame);
        if (!pressed)
            return;
        if (IsOpen)
            Resume();
        else if (CanOpen())
            Open();
    }

    private bool CanOpen() =>
        panel != null
        && (game == null || !game.IsGameOver)
        && (levelUp == null || !levelUp.IsOpen)
        && Time.timeScale > 0f;

    public void Open()
    {
        resumeTimeScale = Time.timeScale;
        Time.timeScale = 0f;
        IsPaused = true;
        Refresh();
        if (hiddenWasActive == null || hiddenWasActive.Length != hideWhileOpen.Length)
            hiddenWasActive = new bool[hideWhileOpen.Length];
        for (int i = 0; i < hideWhileOpen.Length; i++)
        {
            GameObject go = hideWhileOpen[i];
            hiddenWasActive[i] = go != null && go.activeSelf;
            if (go != null)
                go.SetActive(false);
        }
        panel.SetActive(true); // weapon + artifact rows refresh in their OnEnable
        if (EventSystem.current != null && continueButton != null)
            EventSystem.current.SetSelectedGameObject(continueButton.gameObject);
    }

    public void Resume()
    {
        if (!IsOpen)
            return;
        Close();
        Time.timeScale = resumeTimeScale > 0f ? resumeTimeScale : 1f;
    }

    private void Close()
    {
        panel.SetActive(false);
        IsPaused = false;
        if (hiddenWasActive != null)
            for (int i = 0; i < hideWhileOpen.Length && i < hiddenWasActive.Length; i++)
                if (hideWhileOpen[i] != null && hiddenWasActive[i])
                    hideWhileOpen[i].SetActive(true);
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(null);
    }

    private void Refresh()
    {
        if (timerText != null && game != null)
            timerText.text = GameOverPanel.FormatTime(game.ElapsedTime);

        int shown = 0;
        if (relics != null)
            foreach (RelicData relic in relics.Owned)
            {
                if (relic == null || shown >= relicIcons.Length)
                    continue;
                relicIcons[shown].sprite = relic.icon;
                relicIcons[shown].enabled = relic.icon != null;
                shown++;
            }
        for (int i = shown; i < relicIcons.Length; i++)
            if (relicIcons[i] != null)
                relicIcons[i].enabled = false;

        var held = weapons != null ? weapons.Weapons : null;
        for (int i = 0; i < statRows.Length; i++)
        {
            bool filled = held != null && i < held.Count;
            WeaponInstance w = filled ? held[i] : null;
            Color rarity = filled && upgradeSettings != null ? upgradeSettings.RarityColor(w.Rarity) : Color.clear;
            WeaponSlotsHud.SetSlot(statRows[i].slot, filled ? w.Data.icon : null, rarity, glowAlpha, emptyColor,
                                   filled && w.UpgradeCount > 0 ? $"+{w.UpgradeCount}" : "");
            if (statRows[i].damage != null)
                statRows[i].damage.text = filled ? $"{Mathf.RoundToInt(w.TotalDamage):N0} dmg" : "";
            if (statRows[i].dps != null)
                statRows[i].dps.text = filled ? $"{w.AverageDps:0.0} DPS" : "";
        }
    }
}
