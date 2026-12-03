using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Relic chest slot machine: one fluid column with a reel of relic names that spins, slows down and
/// lands on the rolled relic. Fluid colour follows the name in the centre and settles on the relic's
/// rarity colour. Click / Submit during the spin skips to the end; after landing it claims.
/// Runs on unscaled time (LevelUpController pauses the game and owns the queue).
/// </summary>
public class RelicChestScreen : MonoBehaviour
{
    [SerializeField] private GameObject panel;
    [SerializeField] private UpgradeSettings upgradeSettings;
    [SerializeField] private Text header;
    [SerializeField] private Text relicName;
    [SerializeField] private Text description;
    [SerializeField] private Text prompt;
    [Tooltip("Big icon next to the name: dim while the reel spins (shows the relic in the centre), full on landing.")]
    [SerializeField] private Image relicIcon;
    [SerializeField] private Color spinningIconColor = new(0.45f, 0.42f, 0.45f, 1f);
    [Tooltip("Column button: skip the spin, then claim.")]
    [SerializeField] private Button columnButton;
    [SerializeField] private UpgradeColumn column;
    [Tooltip("Reel names move inside this (masked) rect.")]
    [SerializeField] private RectTransform reelContent;
    [Tooltip("Template name; copies are made at load.")]
    [SerializeField] private Text reelItemTemplate;
    [SerializeField] private float itemHeight = 80f;
    [SerializeField] private Color reelTextColor = new(0.96f, 0.93f, 0.86f);
    [SerializeField] private int maxReelItems = 40;
    [SerializeField] private string spinningPrompt = "Click to skip";
    [SerializeField] private string claimPrompt = "Click to claim";
    [SerializeField] private string unknownName = "? ? ?";

    private Text[] items;
    private Image[] itemIcons;     // child "Icon" of each reel item (optional)
    private RelicData[] itemRelics;
    private RelicData target;
    private Action<RelicData> onClaim;
    private int itemCount;
    private float spinTime = 2.6f;
    private float elapsed;
    private float endOffset;
    private int centerIndex = -1;
    private bool spinning;
    private bool landed;

    public bool IsOpen => panel != null && panel.activeSelf;

    /// <summary>A new name passed the centre line (tick sound).</summary>
    public event Action Ticked;
    /// <summary>The reel stopped on the relic (reveal sound).</summary>
    public event Action<RelicData> Landed;

    private void Awake()
    {
        int n = Mathf.Max(4, maxReelItems);
        items = new Text[n];
        itemRelics = new RelicData[n];
        items[0] = reelItemTemplate;
        for (int i = 1; i < n; i++)
            items[i] = Instantiate(reelItemTemplate, reelContent);
        itemIcons = new Image[n];
        for (int i = 0; i < n; i++)
        {
            Transform icon = items[i].transform.Find("Icon");
            itemIcons[i] = icon != null ? icon.GetComponent<Image>() : null;
        }
        if (columnButton != null)
            columnButton.onClick.AddListener(OnColumnClicked);
        if (panel != null)
            panel.SetActive(false);
    }

    /// <summary>Open and spin onto <paramref name="relic"/>. <paramref name="claimed"/> runs after the click.</summary>
    public void Show(RelicData relic, RelicData[] pool, float spinSeconds, int reelLength, Action<RelicData> claimed)
    {
        target = relic;
        onClaim = claimed;
        spinTime = Mathf.Max(0.3f, spinSeconds);
        itemCount = Mathf.Clamp(reelLength, 4, items.Length);

        // Random names, the relic second to last (one more below it shows the reel goes on).
        for (int i = 0; i < items.Length; i++)
        {
            bool used = i < itemCount;
            items[i].gameObject.SetActive(used);
            if (!used)
                continue;
            RelicData r = i == itemCount - 2 ? relic : RandomRelic(pool, relic);
            itemRelics[i] = r;
            items[i].text = r.displayName;
            items[i].color = reelTextColor; // rarity shows in the fluid; coloured text vanished on it
            if (itemIcons[i] != null)
            {
                itemIcons[i].sprite = r.icon;
                itemIcons[i].enabled = r.icon != null;
            }
        }

        endOffset = (itemCount - 2) * itemHeight;
        elapsed = 0f;
        centerIndex = -1;
        spinning = true;
        landed = false;
        relicName.text = unknownName;
        relicName.color = Color.white;
        description.text = "";
        prompt.text = spinningPrompt;
        Place(0f);

        panel.SetActive(true);
        if (column != null)
            column.PlayFill(0f);
        if (EventSystem.current != null && columnButton != null)
            EventSystem.current.SetSelectedGameObject(columnButton.gameObject);
    }

    public void Hide()
    {
        spinning = false;
        if (panel != null)
            panel.SetActive(false);
    }

    private void Update()
    {
        if (!spinning)
            return;
        elapsed += Time.unscaledDeltaTime;
        float t = Mathf.Clamp01(elapsed / spinTime);
        float eased = 1f - Mathf.Pow(1f - t, 4f); // fast start, long slow-down
        Place(endOffset * eased);
        if (t >= 1f)
            Land();
    }

    /// <summary>Item i sits i * itemHeight below the top; offset scrolls them up through the centre.</summary>
    private void Place(float offset)
    {
        for (int i = 0; i < itemCount; i++)
            items[i].rectTransform.anchoredPosition = new Vector2(0f, offset - i * itemHeight);

        int center = Mathf.Clamp(Mathf.RoundToInt(offset / itemHeight), 0, itemCount - 1);
        if (center == centerIndex)
            return;
        centerIndex = center;
        if (column != null)
            column.SetRarityColor(RarityColor(itemRelics[center]));
        ShowIcon(itemRelics[center], spinningIconColor);
        if (spinning && elapsed > 0f)
            Ticked?.Invoke();
    }

    private void Land()
    {
        spinning = false;
        landed = true;
        Place(endOffset);
        Color c = RarityColor(target);
        if (column != null)
            column.SetRarityColor(c);
        relicName.text = target.displayName;
        relicName.color = Color.Lerp(c, Color.white, 0.3f);
        ShowIcon(target, Color.white);
        description.text = target.description;
        prompt.text = claimPrompt;
        Landed?.Invoke(target);
    }

    private void OnColumnClicked()
    {
        if (spinning)
        {
            elapsed = spinTime; // skip: land on the next frame
            return;
        }
        if (!landed)
            return;
        landed = false;
        Hide();
        Action<RelicData> callback = onClaim;
        onClaim = null;
        callback?.Invoke(target);
    }

    private void ShowIcon(RelicData relic, Color tint)
    {
        if (relicIcon == null)
            return;
        Sprite s = relic != null ? relic.icon : null;
        relicIcon.sprite = s;
        relicIcon.enabled = s != null;
        relicIcon.color = tint;
    }

    private Color RarityColor(RelicData relic) =>
        upgradeSettings != null && relic != null ? upgradeSettings.RarityColor(relic.rarity) : Color.white;

    private static RelicData RandomRelic(RelicData[] pool, RelicData fallback)
    {
        if (pool == null || pool.Length == 0)
            return fallback;
        RelicData r = pool[UnityEngine.Random.Range(0, pool.Length)];
        return r != null ? r : fallback;
    }
}
