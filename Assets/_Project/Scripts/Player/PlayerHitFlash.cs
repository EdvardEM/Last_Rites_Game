using UnityEngine;

/// <summary>
/// Tints the player's renderers on hit, then blinks during i-frames.
/// Uses a MaterialPropertyBlock so shared materials stay untouched. The block is set only
/// while tinted and touched only on state change (a kept block breaks SRP Batcher).
/// </summary>
[RequireComponent(typeof(PlayerHealth))]
public class PlayerHitFlash : MonoBehaviour
{
    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

    [SerializeField] private Renderer[] renderers;
    [SerializeField] private Color flashColor = new(1f, 0.15f, 0.1f);
    [SerializeField] private float flashDuration = 0.12f;
    [Tooltip("Blinks per second while invulnerable.")]
    [SerializeField] private float blinkRate = 12f;

    private PlayerHealth health;
    private MaterialPropertyBlock flashBlock;
    private float hitTime = float.NegativeInfinity;
    private bool tinted;
    private bool hidden;

    private void Awake()
    {
        health = GetComponent<PlayerHealth>();
        flashBlock = new MaterialPropertyBlock();
        flashBlock.SetColor(BaseColorId, flashColor);
        if (renderers == null || renderers.Length == 0)
            renderers = GetComponentsInChildren<Renderer>();
    }

    private void OnEnable() => health.Damaged += OnDamaged;

    private void OnDisable()
    {
        health.Damaged -= OnDamaged;
        SetTint(false);
        SetHidden(false);
    }

    private void OnDamaged(float _) => hitTime = Time.time;

    private void Update()
    {
        float sinceHit = Time.time - hitTime;
        bool flashing = sinceHit < flashDuration;
        bool blinkOff = !flashing && !health.IsDead && health.IsInvulnerable
                        && Mathf.Repeat(sinceHit * blinkRate, 1f) < 0.5f;

        SetTint(flashing);
        SetHidden(blinkOff);
    }

    private void SetTint(bool on)
    {
        if (tinted == on)
            return;
        tinted = on;
        for (int i = 0; i < renderers.Length; i++)
            renderers[i].SetPropertyBlock(on ? flashBlock : null);
    }

    private void SetHidden(bool on)
    {
        if (hidden == on)
            return;
        hidden = on;
        for (int i = 0; i < renderers.Length; i++)
            renderers[i].enabled = !on;
    }
}
