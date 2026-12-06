using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Start menu (user 2026-12-06): "Pick your character" with one square card per playable character (only the
/// Reaper for now). Opens when the scene loads and freezes the run (timeScale 0: no spawns, no timer, pause menu
/// blocked) until the player clicks the card (or Submit). Restart skips it: the pick carries over (GameManager.Restart
/// sets SkipNextOpen). Hover / selection lifts the card and brightens its glow. Unscaled time.
/// Built by Tools/Survivors/Build Character Select (CharacterSelectBuilder).
/// </summary>
public class CharacterSelectScreen : MonoBehaviour
{
    [SerializeField] private GameObject panel;
    [Tooltip("The Reaper card: click starts the run.")]
    [SerializeField] private Button reaperCard;
    [SerializeField] private RectTransform cardVisual;
    [Tooltip("Rarity-style glow ring on the card, pulses, brighter on hover.")]
    [SerializeField] private Image cardGlow;
    [SerializeField] private Text prompt;
    [SerializeField] private Color glowColor = new(0.9f, 0.1f, 0.05f, 1f);
    [SerializeField] private float hoverScale = 1.06f;

    /// <summary>The character select screen is up (run frozen).</summary>
    public static bool IsOpen { get; private set; }
    /// <summary>Set by GameManager.Restart: the next scene load starts straight away with the same pick.</summary>
    public static bool SkipNextOpen { get; set; }

    private float hover;
    private float openedAt;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        // Domain reload is off in the editor: statics survive play sessions.
        IsOpen = false;
        SkipNextOpen = false;
    }

    private void Start()
    {
        if (reaperCard != null)
            reaperCard.onClick.AddListener(Pick);
        if (SkipNextOpen)
        {
            SkipNextOpen = false;
            Close();
            return;
        }
        Open();
    }

    private void OnDestroy()
    {
        if (IsOpen)
        {
            IsOpen = false;
            Time.timeScale = 1f;
        }
    }

    private void Open()
    {
        IsOpen = true;
        openedAt = Time.unscaledTime;
        Time.timeScale = 0f; // GameManager.Awake set 1; Start runs before the first gameplay frame
        if (panel != null)
            panel.SetActive(true);
        if (EventSystem.current != null && reaperCard != null)
            EventSystem.current.SetSelectedGameObject(reaperCard.gameObject);
    }

    private void Close()
    {
        IsOpen = false;
        if (panel != null)
            panel.SetActive(false);
    }

    private void Pick()
    {
        if (!IsOpen || Time.unscaledTime - openedAt < 0.15f)
            return;
        Close();
        Time.timeScale = 1f;
    }

    private void Update()
    {
        if (!IsOpen)
            return;
        float t = Time.unscaledTime;
        bool over = false;
        if (cardVisual != null && Mouse.current != null)
            over = RectTransformUtility.RectangleContainsScreenPoint(cardVisual, Mouse.current.position.ReadValue(), null);
        hover = Mathf.MoveTowards(hover, over ? 1f : 0f, Time.unscaledDeltaTime * 6f);

        if (cardVisual != null)
        {
            float s = Mathf.Lerp(1f, hoverScale, hover) + 0.01f * Mathf.Sin(t * 2f);
            cardVisual.localScale = new Vector3(s, s, 1f);
        }
        if (cardGlow != null)
        {
            Color c = glowColor;
            c.a = Mathf.Lerp(0.45f, 0.9f, hover) * (0.8f + 0.2f * Mathf.Sin(t * 3f));
            cardGlow.color = c;
        }
        if (prompt != null)
        {
            Color c = prompt.color;
            c.a = 0.7f + 0.3f * Mathf.Sin(t * 4f);
            prompt.color = c;
        }
    }
}
