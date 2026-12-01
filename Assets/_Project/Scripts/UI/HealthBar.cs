using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Gothic blood health bar. Drives the Survivors/UI/BloodBar material on <see cref="blood"/>:
/// fill = current / max, a dull damage trail that drains after a short delay, a flash on each hit
/// and a heartbeat pulse at low health. The frame is a separate baked sprite on top.
/// Falls back to scaling <see cref="fill"/> if no blood graphic is set.
/// </summary>
public class HealthBar : MonoBehaviour
{
    private static readonly int FillId = Shader.PropertyToID("_Fill");
    private static readonly int LagId = Shader.PropertyToID("_Lag");
    private static readonly int HitId = Shader.PropertyToID("_Hit");
    private static readonly int LowId = Shader.PropertyToID("_Low");
    private static readonly int AspectId = Shader.PropertyToID("_Aspect");

    [SerializeField] private PlayerHealth player;
    [Tooltip("Image using the Survivors/UI/BloodBar material.")]
    [SerializeField] private Graphic blood;
    [Tooltip("Optional plain fill (old bar). Used only when blood is not set.")]
    [SerializeField] private RectTransform fill;
    [SerializeField] private Text label;

    [Header("Damage trail")]
    [Tooltip("Seconds the trail waits before it drains.")]
    [SerializeField] private float lagDelay = 0.45f;
    [Tooltip("Bar fraction drained per second.")]
    [SerializeField] private float lagSpeed = 0.5f;

    [Header("Feedback")]
    [SerializeField] private float hitFlashTime = 0.3f;
    [Range(0f, 1f)] [SerializeField] private float lowHealthThreshold = 0.3f;

    private Material material;
    private float fraction = 1f;
    private float lag = 1f;
    private float lagHold;
    private float hit;

    private void Awake()
    {
        if (blood != null && blood.material != null)
        {
            // Own instance: the shared asset stays untouched in the editor.
            material = new Material(blood.material);
            blood.material = material;
        }
    }

    private void OnEnable()
    {
        if (player != null)
            player.HealthChanged += OnHealthChanged;
    }

    private void OnDisable()
    {
        if (player != null)
            player.HealthChanged -= OnHealthChanged;
    }

    private void OnDestroy()
    {
        if (material != null)
            Destroy(material);
    }

    private void Start()
    {
        UpdateAspect();
        Push();
    }

    private void OnRectTransformDimensionsChange() => UpdateAspect();

    private void UpdateAspect()
    {
        if (material == null)
            return;
        Rect r = blood.rectTransform.rect;
        if (r.height > 0f)
            material.SetFloat(AspectId, r.width / r.height);
    }

    private void OnHealthChanged(float current, float max)
    {
        float t = max > 0f ? Mathf.Clamp01(current / max) : 0f;
        if (t < fraction)
        {
            hit = 1f;
            lagHold = lagDelay;
            lag = Mathf.Max(lag, fraction);
        }
        fraction = t;
        if (lag < fraction)
            lag = fraction; // healed past the trail

        if (fill != null && material == null)
        {
            Vector2 anchorMax = fill.anchorMax;
            anchorMax.x = t;
            fill.anchorMax = anchorMax;
        }
        if (label != null)
            label.text = $"{Mathf.CeilToInt(current)} / {Mathf.CeilToInt(max)}";
        Push();
    }

    private void Update()
    {
        if (material == null)
            return;
        float dt = Time.unscaledDeltaTime;
        bool changed = false;
        if (lag > fraction)
        {
            if (lagHold > 0f)
                lagHold -= dt;
            else
                lag = Mathf.MoveTowards(lag, fraction, lagSpeed * dt);
            changed = true;
        }
        if (hit > 0f)
        {
            hit = Mathf.Max(0f, hit - dt / Mathf.Max(0.01f, hitFlashTime));
            changed = true;
        }
        if (changed)
            Push();
    }

    private void Push()
    {
        if (material == null)
            return;
        material.SetFloat(FillId, fraction);
        material.SetFloat(LagId, lag);
        material.SetFloat(HitId, hit);
        material.SetFloat(LowId, fraction > 0f && fraction <= lowHealthThreshold ? 1f : 0f);
    }
}
