using UnityEngine;

/// <summary>
/// Archfiend Ground Slam: lava bursting out of the floor inside the slam circle. Glowing crack decal, fire
/// geysers, flying lava blobs and a short orange light flash. One per Archfiend (child of the prefab,
/// detached to the scene root at Awake so it stays where it erupted while the boss walks on).
/// Particles simulate in world space; Play() only moves, resizes and restarts them (no allocation).
/// </summary>
public class LavaEruptionVfx : MonoBehaviour
{
    [SerializeField] private ParticleSystem cracks;
    [SerializeField] private ParticleSystem geysers;
    [SerializeField] private ParticleSystem blobs;
    [SerializeField] private Light flash;
    [SerializeField] private float flashIntensity = 40f;
    [SerializeField] private float flashTime = 0.6f;
    [Tooltip("Crack decal diameter = slam radius x this.")]
    [SerializeField] private float crackScale = 2.3f;

    private float flashTimer;

    private void Awake()
    {
        if (flash != null)
            flash.enabled = false;
    }

    public void Play(Vector3 centre, float radius)
    {
        gameObject.SetActive(true);
        transform.SetPositionAndRotation(centre, Quaternion.identity);
        if (cracks != null)
        {
            var main = cracks.main;
            main.startSize = radius * crackScale;
            Restart(cracks);
        }
        foreach (var ps in new[] { geysers, blobs })
        {
            if (ps == null)
                continue;
            var shape = ps.shape;
            shape.radius = radius * 0.85f;
            Restart(ps);
        }
        if (flash != null)
        {
            flash.range = radius * 3f;
            flash.enabled = true;
            flashTimer = flashTime;
        }
    }

    private static void Restart(ParticleSystem ps)
    {
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        ps.Play(true);
    }

    private void Update()
    {
        if (flashTimer <= 0f)
            return;
        flashTimer -= Time.deltaTime;
        if (flashTimer <= 0f)
        {
            flash.enabled = false;
            return;
        }
        float k = flashTimer / flashTime;
        flash.intensity = flashIntensity * k * k;
    }
}
