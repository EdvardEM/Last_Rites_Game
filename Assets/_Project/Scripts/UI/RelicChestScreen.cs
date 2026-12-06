using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Relic chest = hell slot machine (user 2026-12-06). Opens idle: the reel stands still and the machine waits.
/// Click the machine (or Submit) -> the lever is pulled and the reel of relic icons (icons only, no text) rushes
/// right -> left, slows down and lands on the rolled relic between the two centre fangs. On landing the machine
/// flashes and shakes, and the relic's name + description fade in under the machine. Click again to claim.
/// Clicking during the spin skips to the landing. Runs on unscaled time (LevelUpController pauses the game).
/// Drives the shader globals _RelicMachineHeat / _RelicMachineFlash / _RelicReelSpeed (HellLava.cginc).
/// Built by Tools/Survivors/Build Relic Machine (RelicMachineBuilder).
/// </summary>
public class RelicChestScreen : MonoBehaviour
{
    private enum State { Idle, Spinning, Landed }

    [SerializeField] private GameObject panel;
    [SerializeField] private UpgradeSettings upgradeSettings;
    [SerializeField] private Text header;
    [SerializeField] private Text relicName;
    [SerializeField] private Text description;
    [SerializeField] private Text prompt;
    [Tooltip("Name + description under the machine: hidden until the reel lands.")]
    [SerializeField] private CanvasGroup info;
    [Tooltip("The machine body: click starts the spin, skips it, then claims.")]
    [SerializeField] private Button machineButton;
    [Tooltip("Full-screen veil: click claims after landing.")]
    [SerializeField] private Button veilButton;
    [Tooltip("Machine root: breathes while idle, shakes on landing.")]
    [SerializeField] private RectTransform machine;
    [Tooltip("Lever, pivot at its socket: pulled (flipped down) when the spin starts.")]
    [SerializeField] private RectTransform lever;
    [Tooltip("Additive glow behind the middle reel slot (HellAura material): tick pulses, rarity colour on landing.")]
    [SerializeField] private Image selectGlow;
    [Tooltip("Reel icons move inside this (masked) rect, x = 0 is the middle slot.")]
    [SerializeField] private RectTransform reelContent;
    [Tooltip("Template item (children Ghost + Icon images); copies are made at load.")]
    [SerializeField] private RectTransform reelItemTemplate;

    [Header("Reel")]
    [SerializeField] private float itemWidth = 156f;
    [SerializeField] private int maxReelItems = 40;
    [Tooltip("Reel px / s that counts as full speed (shader streaks, heat, motion blur).")]
    [SerializeField] private float fullSpeed = 6000f;
    [Tooltip("Icons stretch along the motion by up to this at full speed.")]
    [SerializeField] private float maxStretch = 0.45f;
    [Tooltip("Ghost trail offset (px) per px/s of reel speed.")]
    [SerializeField] private float ghostOffsetPerSpeed = 0.012f;
    [SerializeField] private float ghostMaxAlpha = 0.5f;

    [Header("Feel")]
    [SerializeField] private float leverPullTime = 0.16f;
    [SerializeField] private float leverReturnTime = 0.5f;
    [Tooltip("Lever y scale at the bottom of the pull (negative = flipped below the socket).")]
    [SerializeField] private float leverPulledScale = -0.7f;
    [SerializeField] private float idleBreath = 0.008f;
    [SerializeField] private float shakeTime = 0.45f;
    [SerializeField] private float shakeAmount = 14f;
    [SerializeField] private float flashTime = 0.8f;
    [SerializeField] private float landPunch = 0.35f;
    [SerializeField] private float landPunchTime = 0.4f;
    [SerializeField] private float infoFadeTime = 0.35f;
    [Tooltip("Seconds after landing before a click claims (stops the skip click from claiming too).")]
    [SerializeField] private float claimDelay = 0.4f;
    [SerializeField] private Color idleGlowColor = new(1f, 0.12f, 0.04f, 0.45f);
    [SerializeField] private float tickGlowBoost = 0.35f;

    [Header("Text")]
    [SerializeField] private string idlePrompt = "Click the machine";
    [SerializeField] private string spinningPrompt = "Click to skip";
    [SerializeField] private string claimPrompt = "Click to claim";

    private static readonly int HeatId = Shader.PropertyToID("_RelicMachineHeat");
    private static readonly int FlashId = Shader.PropertyToID("_RelicMachineFlash");
    private static readonly int SpeedId = Shader.PropertyToID("_RelicReelSpeed");

    private RectTransform[] items;
    private Image[] icons, ghosts;
    private RelicData[] itemRelics;
    private RelicData target;
    private Action<RelicData> onClaim;
    private State state;
    private int itemCount, targetIndex, centerIndex = -1;
    private float spinTime = 2.6f;
    private float elapsed, stateTime, startOffset, endOffset, offset;
    private float leverTime = -1f, shakeLeft, flash, tickPulse, heat;
    private Vector2 machineHome;
    private bool built;

    public bool IsOpen => panel != null && panel.activeSelf;

    /// <summary>A new icon passed the middle slot (tick sound).</summary>
    public event Action Ticked;
    /// <summary>The lever was pulled and the reel starts.</summary>
    public event Action SpinStarted;
    /// <summary>The reel stopped on the relic (reveal sound).</summary>
    public event Action<RelicData> Landed;

    private void Awake()
    {
        Build();
        if (machineButton != null)
            machineButton.onClick.AddListener(OnMachineClicked);
        if (veilButton != null)
            veilButton.onClick.AddListener(OnVeilClicked);
        if (machine != null)
            machineHome = machine.anchoredPosition;
        if (panel != null)
            panel.SetActive(false);
    }

    private void Build()
    {
        if (built)
            return;
        built = true;
        int n = Mathf.Max(6, maxReelItems);
        items = new RectTransform[n];
        icons = new Image[n];
        ghosts = new Image[n];
        itemRelics = new RelicData[n];
        items[0] = reelItemTemplate;
        for (int i = 1; i < n; i++)
            items[i] = Instantiate(reelItemTemplate, reelContent);
        for (int i = 0; i < n; i++)
        {
            Transform icon = items[i].Find("Icon"), ghost = items[i].Find("Ghost");
            icons[i] = icon != null ? icon.GetComponent<Image>() : null;
            ghosts[i] = ghost != null ? ghost.GetComponent<Image>() : null;
        }
    }

    /// <summary>Open idle on <paramref name="relic"/>. The player clicks the machine to spin; <paramref name="claimed"/> runs after the claim click.</summary>
    public void Show(RelicData relic, RelicData[] pool, float spinSeconds, int reelLength, Action<RelicData> claimed)
    {
        Build();
        target = relic;
        onClaim = claimed;
        spinTime = Mathf.Max(0.3f, spinSeconds);
        itemCount = Mathf.Clamp(reelLength, 6, items.Length);
        targetIndex = itemCount - 3; // two more icons to its right show the reel goes on

        for (int i = 0; i < items.Length; i++)
        {
            bool used = i < itemCount;
            items[i].gameObject.SetActive(used);
            if (!used)
                continue;
            RelicData r = i == targetIndex ? relic : RandomRelic(pool, relic, i > 0 ? itemRelics[i - 1] : null);
            itemRelics[i] = r;
            Sprite s = r != null ? r.icon : null;
            SetSprite(icons[i], s);
            SetSprite(ghosts[i], s);
            items[i].localScale = Vector3.one;
        }

        startOffset = 2f * itemWidth;
        endOffset = targetIndex * itemWidth;
        offset = startOffset;
        elapsed = 0f;
        stateTime = 0f;
        centerIndex = -1;
        state = State.Idle;
        leverTime = -1f;
        shakeLeft = 0f;
        flash = 0f;
        tickPulse = 0f;
        heat = 0f;
        Place(offset, 0f);

        if (relicName != null) relicName.text = "";
        if (description != null) description.text = "";
        if (info != null) info.alpha = 0f;
        if (prompt != null) prompt.text = idlePrompt;
        if (lever != null) lever.localScale = Vector3.one;
        if (machine != null)
        {
            machine.anchoredPosition = machineHome;
            machine.localScale = Vector3.one;
        }
        if (selectGlow != null) selectGlow.color = idleGlowColor;
        PushGlobals(0f);

        panel.SetActive(true);
        if (EventSystem.current != null && machineButton != null)
            EventSystem.current.SetSelectedGameObject(machineButton.gameObject);
    }

    public void Hide()
    {
        state = State.Idle;
        if (panel != null)
            panel.SetActive(false);
        heat = flash = 0f;
        PushGlobals(0f);
    }

    private void Update()
    {
        if (!IsOpen)
            return;
        float dt = Time.unscaledDeltaTime;
        float now = Time.unscaledTime;
        stateTime += dt;
        float speed01 = 0f;

        if (state == State.Spinning)
        {
            elapsed += dt;
            float t = Mathf.Clamp01(elapsed / spinTime);
            float eased = 1f - Mathf.Pow(1f - t, 4f); // fast start, long slow-down
            float next = Mathf.Lerp(startOffset, endOffset, eased);
            float speed = dt > 0f ? (next - offset) / dt : 0f;
            offset = next;
            speed01 = Mathf.Clamp01(speed / fullSpeed);
            Place(offset, speed);
            heat = Mathf.Max(heat, 0.35f + 0.65f * speed01);
            if (t >= 1f)
                Land();
        }

        // Heat cools after the spin, flash and tick pulses fade.
        heat = Mathf.MoveTowards(heat, state == State.Spinning ? 0.35f : (state == State.Landed ? 0.2f : 0f), dt * 0.8f);
        flash = Mathf.MoveTowards(flash, 0f, dt / Mathf.Max(0.05f, flashTime));
        tickPulse = Mathf.MoveTowards(tickPulse, 0f, dt * 6f);
        PushGlobals(speed01);

        AnimateLever();
        AnimateMachine(dt, now);
        AnimateLanding();

        if (selectGlow != null)
        {
            Color c = state == State.Landed ? RarityGlow(target) : idleGlowColor;
            c.a = Mathf.Clamp01(c.a + tickPulse * tickGlowBoost + flash * 0.6f);
            selectGlow.color = c;
        }
        if (prompt != null)
        {
            Color c = prompt.color;
            c.a = state == State.Spinning ? 0.7f : 0.8f + 0.2f * Mathf.Sin(now * 4f);
            prompt.color = c;
        }
        if (info != null && state == State.Landed)
            info.alpha = Mathf.Clamp01(stateTime / Mathf.Max(0.01f, infoFadeTime));
    }

    private void PushGlobals(float speed01)
    {
        Shader.SetGlobalFloat(HeatId, heat);
        Shader.SetGlobalFloat(FlashId, flash);
        Shader.SetGlobalFloat(SpeedId, speed01);
    }

    /// <summary>Item i sits i * itemWidth right of the middle slot minus the offset: the reel runs right -> left.</summary>
    private void Place(float off, float speed)
    {
        float s01 = Mathf.Clamp01(speed / fullSpeed);
        float stretch = 1f + maxStretch * s01;
        float ghostX = speed * ghostOffsetPerSpeed;
        float ghostA = ghostMaxAlpha * Mathf.Clamp01(speed / (fullSpeed * 0.4f));
        for (int i = 0; i < itemCount; i++)
        {
            items[i].anchoredPosition = new Vector2(i * itemWidth - off, 0f);
            if (icons[i] != null)
                icons[i].rectTransform.localScale = new Vector3(stretch, 1f, 1f);
            if (ghosts[i] != null)
            {
                ghosts[i].rectTransform.anchoredPosition = new Vector2(ghostX, 0f); // trails to the right
                ghosts[i].rectTransform.localScale = new Vector3(stretch * 1.15f, 0.92f, 1f);
                Color c = ghosts[i].color;
                c.a = ghostA;
                ghosts[i].color = c;
                ghosts[i].enabled = ghostA > 0.01f && ghosts[i].sprite != null;
            }
        }

        int center = Mathf.Clamp(Mathf.RoundToInt(off / itemWidth), 0, itemCount - 1);
        if (center == centerIndex)
            return;
        centerIndex = center;
        if (state == State.Spinning)
        {
            tickPulse = 1f;
            Ticked?.Invoke();
        }
    }

    private void StartSpin()
    {
        state = State.Spinning;
        elapsed = 0f;
        stateTime = 0f;
        leverTime = 0f;
        heat = 0.5f;
        flash = 0.25f;
        if (prompt != null) prompt.text = spinningPrompt;
        SpinStarted?.Invoke();
    }

    private void Land()
    {
        state = State.Landed;
        stateTime = 0f;
        offset = endOffset;
        Place(endOffset, 0f);
        flash = 1f;
        heat = 1f;
        shakeLeft = shakeTime;

        Color c = RarityColor(target);
        if (relicName != null)
        {
            relicName.text = target.displayName;
            relicName.color = Color.Lerp(c, Color.white, 0.25f);
        }
        if (description != null) description.text = target.description;
        if (prompt != null) prompt.text = claimPrompt;
        Landed?.Invoke(target);
    }

    private void AnimateLever()
    {
        if (lever == null || leverTime < 0f)
            return;
        leverTime += Time.unscaledDeltaTime;
        float y;
        if (leverTime < leverPullTime)
        {
            float u = leverTime / leverPullTime;
            y = Mathf.Lerp(1f, leverPulledScale, u * u);
        }
        else
        {
            float u = Mathf.Clamp01((leverTime - leverPullTime) / leverReturnTime);
            float back = 1f - Mathf.Pow(1f - u, 3f);
            y = Mathf.LerpUnclamped(leverPulledScale, 1f, back) + Mathf.Sin(u * Mathf.PI * 2f) * 0.06f * (1f - u);
            if (u >= 1f)
            {
                y = 1f;
                leverTime = -1f;
            }
        }
        lever.localScale = new Vector3(1f, y, 1f);
    }

    private void AnimateMachine(float dt, float now)
    {
        if (machine == null)
            return;
        float breath = state == State.Idle ? idleBreath * Mathf.Sin(now * 2.2f) : 0f;
        machine.localScale = new Vector3(1f + breath, 1f + breath, 1f);
        Vector2 pos = machineHome;
        if (state == State.Spinning)
            pos += UnityEngine.Random.insideUnitCircle * (1.5f * heat); // rattles while it spins
        if (shakeLeft > 0f)
        {
            shakeLeft -= dt;
            float k = Mathf.Clamp01(shakeLeft / Mathf.Max(0.01f, shakeTime));
            pos += UnityEngine.Random.insideUnitCircle * (shakeAmount * k * k);
        }
        machine.anchoredPosition = pos;
    }

    private void AnimateLanding()
    {
        if (state != State.Landed || targetIndex >= items.Length)
            return;
        float u = Mathf.Clamp01(stateTime / Mathf.Max(0.01f, landPunchTime));
        float s = 1f + landPunch * (1f - u) * (1f - u) + 0.04f * Mathf.Sin(stateTime * 3f) * u;
        items[targetIndex].localScale = new Vector3(s, s, 1f);
    }

    private void OnMachineClicked()
    {
        switch (state)
        {
            case State.Idle:
                StartSpin();
                break;
            case State.Spinning:
                elapsed = spinTime; // skip: land on the next frame
                break;
            case State.Landed:
                Claim();
                break;
        }
    }

    private void OnVeilClicked()
    {
        if (state == State.Landed)
            Claim();
    }

    private void Claim()
    {
        if (state != State.Landed || stateTime < claimDelay)
            return;
        Hide();
        Action<RelicData> callback = onClaim;
        onClaim = null;
        callback?.Invoke(target);
    }

    private static void SetSprite(Image img, Sprite s)
    {
        if (img == null)
            return;
        img.sprite = s;
        img.enabled = s != null;
    }

    private Color RarityColor(RelicData relic) =>
        upgradeSettings != null && relic != null ? upgradeSettings.RarityColor(relic.rarity) : Color.white;

    private Color RarityGlow(RelicData relic)
    {
        Color c = RarityColor(relic);
        c.a = 0.75f;
        return c;
    }

    /// <summary>Random relic for the reel, never the same as its left neighbour (so every tick shows a change).</summary>
    private static RelicData RandomRelic(RelicData[] pool, RelicData fallback, RelicData previous)
    {
        if (pool == null || pool.Length == 0)
            return fallback;
        for (int tries = 0; tries < 4; tries++)
        {
            RelicData r = pool[UnityEngine.Random.Range(0, pool.Length)];
            if (r != null && (r != previous || pool.Length < 2))
                return r;
        }
        return fallback;
    }
}
