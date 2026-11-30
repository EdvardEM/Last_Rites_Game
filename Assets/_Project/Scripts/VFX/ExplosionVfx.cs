using UnityEngine;
using UnityEngine.Pool;

/// <summary>
/// Pooled explosion: expanding fire shell, particle burst, short point-light flash.
/// Pure visuals, no damage. Spawned by ExplosionPool.
/// </summary>
public class ExplosionVfx : MonoBehaviour
{
    [SerializeField] private Transform shell;
    [SerializeField] private ParticleSystem sparks;
    [SerializeField] private Light flash;
    [SerializeField] private float duration = 0.9f;
    [Tooltip("Seconds the shell takes to grow to full radius, then it shrinks away.")]
    [SerializeField] private float shellGrowTime = 0.15f;
    [SerializeField] private float shellLifetime = 0.35f;
    [SerializeField] private float lightIntensity = 8f;

    private IObjectPool<ExplosionVfx> pool;
    private float timer;
    private float radius;

    public void Play(Vector3 position, float blastRadius, IObjectPool<ExplosionVfx> ownerPool)
    {
        pool = ownerPool;
        radius = blastRadius;
        timer = 0f;
        transform.position = position;
        gameObject.SetActive(true);

        if (shell != null)
        {
            shell.gameObject.SetActive(true);
            shell.localScale = Vector3.zero;
        }
        if (sparks != null)
        {
            sparks.Clear();
            sparks.Play();
        }
        if (flash != null)
        {
            flash.range = blastRadius * 3f;
            flash.intensity = lightIntensity;
            flash.enabled = true;
        }
    }

    private void Update()
    {
        timer += Time.deltaTime;

        if (shell != null && shell.gameObject.activeSelf)
        {
            float s;
            if (timer < shellGrowTime)
                s = timer / shellGrowTime;
            else
                s = 1f - Mathf.Clamp01((timer - shellGrowTime) / Mathf.Max(0.01f, shellLifetime - shellGrowTime));
            shell.localScale = Vector3.one * (radius * 2f * Mathf.Max(0f, s));
            if (timer >= shellLifetime)
                shell.gameObject.SetActive(false);
        }

        if (flash != null && flash.enabled)
        {
            flash.intensity = lightIntensity * Mathf.Clamp01(1f - timer / shellLifetime);
            if (timer >= shellLifetime)
                flash.enabled = false;
        }

        if (timer >= duration)
        {
            if (pool != null)
                pool.Release(this);
            else
                gameObject.SetActive(false);
        }
    }
}
