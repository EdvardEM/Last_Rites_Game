using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Pause menu (user 2026-12-05), toggled with Escape (gamepad Start too). Freezes the run (timeScale 0) and shows:
/// run timer at the top, held weapons / artifacts / relics on the left (relics: bare icons on a soft dark disc, 4-column
/// grid, no limit: more cells are cloned from the first one when needed, the grid shrinks to stay on screen) (the weapon + artifact rows reuse
/// WeaponSlotsHud / ArtifactSlotsHud, which refresh on enable), Continue / Restart / Quit in the middle, and per held
/// weapon its total damage + average DPS on the right (WeaponInstance.TotalDamage / AverageDps).
/// Lives on HUD/PauseMenu (always active, reads the key); the visible part is the "Panel" child.
/// Not opened during game over, level-up, relic chest or boss reward (those pause the game themselves).
/// Hovering a weapon, artifact or relic (PauseTooltipTarget) shows a small tooltip beside it: name (rarity colour),
/// a short line (rarity + upgrades / level) and what it does (WeaponData / RelicData description, artifact bonus).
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
    [Tooltip("Relic grid (GridLayoutGroup, 4 columns). Cells = children with a Shadow disc + Icon, shown in pickup order.")]
    [SerializeField] private RectTransform relicGrid;
    [Tooltip("Pre-made relic cell icons. Owning more relics clones the first cell (only while paused, so no hitch).")]
    [SerializeField] private Image[] relicIcons = new Image[0];
    [Tooltip("Most height (canvas px) the relic grid may take; more rows scale the grid down to fit.")]
    [SerializeField] private float relicMaxHeight = 490f;
    [SerializeField] private StatRow[] statRows = new StatRow[PlayerWeapons.MaxSlots];
    [Tooltip("Gameplay HUD parts hidden while the menu is open (they sit under the menu rows). Restored as they were.")]
    [SerializeField] private GameObject[] hideWhileOpen = new GameObject[0];

    [Header("Tooltip")]
    [SerializeField] private RectTransform tooltip;
    [SerializeField] private Text tooltipTitle;
    [SerializeField] private Text tooltipSub;
    [SerializeField] private Text tooltipBody;
    [Tooltip("Gap (canvas px) between the hovered box and the tooltip.")]
    [SerializeField] private float tooltipGap = 14f;

    [Header("Refs")]
    [SerializeField] private GameManager game;
    [SerializeField] private PlayerWeapons weapons;
    [SerializeField] private RelicInventory relics;
    [SerializeField] private ArtifactInventory artifacts;
    [SerializeField] private LevelUpController levelUp;
    [SerializeField] private UpgradeSettings upgradeSettings;

    [Header("Look")]
    [SerializeField] private Color emptyColor = new(0.55f, 0.55f, 0.55f, 0.85f);
    [Range(0f, 1f)] [SerializeField] private float glowAlpha = 0.85f;

    private float resumeTimeScale = 1f;
    private readonly List<Image> relicCells = new();
    private readonly List<RelicData> shownRelics = new();
    private PauseTooltipTarget tooltipOwner;
    private bool[] hiddenWasActive;

    public bool IsOpen => panel != null && panel.activeSelf;

    private void Awake()
    {
        IsPaused = false; // domain reload is off: statics survive play sessions
        foreach (Image icon in relicIcons)
            if (icon != null)
                relicCells.Add(icon);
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
        HideTooltip(null);
        panel.SetActive(false);
        IsPaused = false;
        if (hiddenWasActive != null)
            for (int i = 0; i < hideWhileOpen.Length && i < hiddenWasActive.Length; i++)
                if (hideWhileOpen[i] != null && hiddenWasActive[i])
                    hideWhileOpen[i].SetActive(true);
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(null);
    }

    /// <summary>One cell per owned relic (no empty cells), extra cells cloned on demand, grid scaled to fit.</summary>
    private void RefreshRelics()
    {
        int shown = 0;
        shownRelics.Clear();
        if (relics != null && relicCells.Count > 0)
            foreach (RelicData relic in relics.Owned)
            {
                if (relic == null || relic.icon == null)
                    continue;
                if (shown >= relicCells.Count)
                {
                    GameObject proto = Cell(relicCells[0]);
                    GameObject copy = Instantiate(proto, proto.transform.parent);
                    copy.name = "Relic" + relicCells.Count;
                    relicCells.Add(copy.transform.Find("Icon").GetComponent<Image>());
                }
                relicCells[shown].sprite = relic.icon;
                relicCells[shown].enabled = true;
                GameObject cell = Cell(relicCells[shown]);
                cell.SetActive(true);
                if (cell.TryGetComponent(out PauseTooltipTarget target))
                {
                    target.menu = this;
                    target.kind = PauseTooltipTarget.Kind.Relic;
                    target.index = shown;
                }
                shownRelics.Add(relic);
                shown++;
            }
        for (int i = shown; i < relicCells.Count; i++)
            Cell(relicCells[i]).SetActive(false);

        if (relicGrid == null)
            return;
        var layout = relicGrid.GetComponent<GridLayoutGroup>();
        if (layout == null)
            return;
        int cols = Mathf.Max(1, layout.constraintCount);
        int rows = Mathf.CeilToInt(shown / (float)cols);
        float height = rows * layout.cellSize.y + Mathf.Max(0, rows - 1) * layout.spacing.y;
        float scale = height > relicMaxHeight && height > 0f ? relicMaxHeight / height : 1f;
        relicGrid.localScale = new Vector3(scale, scale, 1f);
    }

    // ---------- tooltip ----------

    /// <summary>Shows the tooltip for the hovered item beside its box. Empty slots show nothing.</summary>
    public void ShowTooltip(PauseTooltipTarget target)
    {
        if (tooltip == null || target == null || !IsOpen || !Describe(target, out string title, out Color titleColor, out string sub, out string body))
        {
            HideTooltip(null);
            return;
        }
        tooltipOwner = target;
        tooltipTitle.text = title;
        tooltipTitle.color = titleColor;
        tooltipSub.text = sub;
        tooltipSub.gameObject.SetActive(!string.IsNullOrEmpty(sub));
        tooltipBody.text = body;
        tooltipBody.gameObject.SetActive(!string.IsNullOrEmpty(body));
        tooltip.gameObject.SetActive(true);
        LayoutRebuilder.ForceRebuildLayoutImmediate(tooltip);
        Place((RectTransform)target.transform);
    }

    /// <summary>Hides the tooltip if <paramref name="target"/> owns it (null = always).</summary>
    public void HideTooltip(PauseTooltipTarget target)
    {
        if (target != null && target != tooltipOwner)
            return;
        tooltipOwner = null;
        if (tooltip != null)
            tooltip.gameObject.SetActive(false);
    }

    private bool Describe(PauseTooltipTarget t, out string title, out Color titleColor, out string sub, out string body)
    {
        title = sub = body = "";
        titleColor = new Color(0.93f, 0.86f, 0.72f);
        switch (t.kind)
        {
            case PauseTooltipTarget.Kind.Weapon:
                if (weapons == null || t.index >= weapons.Weapons.Count)
                    return false;
                WeaponInstance w = weapons.Weapons[t.index];
                title = WeaponSlotsHud.Describe(w);
                if (upgradeSettings != null)
                    titleColor = upgradeSettings.RarityColor(w.Rarity);
                sub = w.Rarity.ToString();
                body = w.Data.description;
                return true;
            case PauseTooltipTarget.Kind.Artifact:
                if (artifacts == null || t.index >= artifacts.Owned.Count)
                    return false;
                ArtifactInventory.Held a = artifacts.Owned[t.index];
                title = a.data.displayName;
                titleColor = artifacts.CardColor;
                sub = a.level >= a.data.MaxLevel ? "MAX" : $"Lv {a.level} / {a.data.MaxLevel}";
                body = $"{a.data.statLabel} {a.data.BonusText(a.level)}";
                return true;
            default:
                if (t.index >= shownRelics.Count)
                    return false;
                RelicData r = shownRelics[t.index];
                title = r.displayName;
                if (upgradeSettings != null)
                    titleColor = upgradeSettings.RarityColor(r.rarity);
                body = r.description;
                return true;
        }
    }

    /// <summary>Right of the box for the left column, left of it for the damage table; kept inside the screen.</summary>
    private void Place(RectTransform box)
    {
        var corners = new Vector3[4]; // bl, tl, tr, br (world = screen px on an overlay canvas)
        box.GetWorldCorners(corners);
        float scale = tooltip.lossyScale.x;
        bool toRight = corners[0].x < Screen.width * 0.5f;
        tooltip.pivot = new Vector2(toRight ? 0f : 1f, 1f);
        Vector3 anchor = toRight ? corners[2] : corners[1];
        tooltip.position = anchor + new Vector3((toRight ? 1f : -1f) * tooltipGap * scale, 0f, 0f);

        tooltip.GetWorldCorners(corners);
        float below = -corners[0].y + 8f * scale;
        if (below > 0f)
            tooltip.position += new Vector3(0f, below, 0f);
    }

    private static GameObject Cell(Image icon) =>
        icon.transform.parent != null ? icon.transform.parent.gameObject : icon.gameObject;

    private void Refresh()
    {
        if (timerText != null && game != null)
            timerText.text = GameOverPanel.FormatTime(game.ElapsedTime);

        RefreshRelics();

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
