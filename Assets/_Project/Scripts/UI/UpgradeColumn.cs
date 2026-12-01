using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// One level-up card: stone lancet column filled with rarity-coloured fluid
/// (Survivors/UI/RarityFluid on <see cref="fluid"/>). Owns its material copy, fills up when shown,
/// glows + grows while selected. Mouse hover selects the card, so mouse and keys/pad share one
/// highlight. Runs on unscaled time (the level-up screen pauses the game).
/// </summary>
public class UpgradeColumn : MonoBehaviour, IPointerEnterHandler, ISelectHandler, IDeselectHandler
{
    private static readonly int FillId = Shader.PropertyToID("_Fill");
    private static readonly int HoverId = Shader.PropertyToID("_Hover");
    private static readonly int AspectId = Shader.PropertyToID("_Aspect");
    private static readonly int DarkId = Shader.PropertyToID("_FluidDark");
    private static readonly int MidId = Shader.PropertyToID("_FluidMid");
    private static readonly int LightId = Shader.PropertyToID("_FluidLight");

    [Tooltip("Image using the Survivors/UI/RarityFluid material (sprite = column mask).")]
    [SerializeField] private Graphic fluid;

    [Header("Fluid colours from the rarity colour")]
    [SerializeField] private float darkMultiplier = 0.1f;
    [SerializeField] private float midMultiplier = 0.62f;
    [Range(0f, 1f)] [SerializeField] private float lightWhiten = 0.45f;

    [Header("Fill + selection")]
    [Range(0f, 1f)] [SerializeField] private float restFill = 0.84f;
    [Range(0f, 1f)] [SerializeField] private float selectedFill = 0.93f;
    [Tooltip("Seconds the fluid takes to fill the column when the cards appear.")]
    [SerializeField] private float fillTime = 0.55f;
    [SerializeField] private float selectedScale = 1.04f;
    [Tooltip("Hover glow fade speed (per second).")]
    [SerializeField] private float hoverSpeed = 8f;

    private Material material;
    private bool selected;
    private float hover;
    private float fillAnim = 1f;
    private float delay;

    private void Awake() => EnsureMaterial();

    /// <summary>
    /// Own material instance per card (each shows its own rarity colour). Lazy: the panel starts
    /// inactive, so the controller fills a card before its Awake has run.
    /// </summary>
    private bool EnsureMaterial()
    {
        if (material != null)
            return true;
        if (fluid == null || fluid.material == null)
            return false;
        material = new Material(fluid.material);
        fluid.material = material;
        UpdateAspect();
        return true;
    }

    private void OnDestroy()
    {
        if (material != null)
            Destroy(material);
    }

    private void OnRectTransformDimensionsChange() => UpdateAspect();

    private void UpdateAspect()
    {
        if (material == null || fluid == null)
            return;
        Rect r = fluid.rectTransform.rect;
        if (r.height > 0f)
            material.SetFloat(AspectId, r.width / r.height);
    }

    /// <summary>Tint the fluid: dark depths, mid body and light glints all from one rarity colour.</summary>
    public void SetRarityColor(Color c)
    {
        if (!EnsureMaterial())
            return;
        material.SetColor(DarkId, c * darkMultiplier);
        material.SetColor(MidId, c * midMultiplier);
        material.SetColor(LightId, Color.Lerp(c, Color.white, lightWhiten));
    }

    /// <summary>Empty the column and fill it again after <paramref name="startDelay"/> seconds.</summary>
    public void PlayFill(float startDelay)
    {
        EnsureMaterial();
        delay = startDelay;
        fillAnim = 0f;
        hover = selected ? 1f : 0f;
        transform.localScale = Vector3.one;
        Push();
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(gameObject);
    }

    public void OnSelect(BaseEventData eventData) => selected = true;

    public void OnDeselect(BaseEventData eventData) => selected = false;

    private void OnDisable()
    {
        selected = false;
        hover = 0f;
        transform.localScale = Vector3.one;
    }

    private void Update()
    {
        float dt = Time.unscaledDeltaTime;
        if (delay > 0f)
            delay -= dt;
        else if (fillAnim < 1f)
            fillAnim = Mathf.Min(1f, fillAnim + dt / Mathf.Max(0.01f, fillTime));
        hover = Mathf.MoveTowards(hover, selected ? 1f : 0f, hoverSpeed * dt);
        float s = Mathf.Lerp(1f, selectedScale, EaseOut(hover));
        transform.localScale = new Vector3(s, s, 1f);
        Push();
    }

    private void Push()
    {
        if (material == null)
            return;
        float level = Mathf.Lerp(restFill, selectedFill, EaseOut(hover));
        material.SetFloat(FillId, level * EaseOut(fillAnim));
        material.SetFloat(HoverId, hover);
    }

    private static float EaseOut(float t)
    {
        t = Mathf.Clamp01(t);
        return 1f - (1f - t) * (1f - t) * (1f - t);
    }
}
