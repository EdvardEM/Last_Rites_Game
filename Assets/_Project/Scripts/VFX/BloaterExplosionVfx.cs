using UnityEngine;

/// <summary>
/// Brimstone Bloater blast (user 2026-12-06): flash, billowing fireball, short upward fire jet, smoke, hot iron
/// shards that bounce on the floor, a few sparks, and a scorch mark + embers left on the floor for a moment.
/// Pure visuals (no damage). Built by BloaterExplosionGenerator, played by ExplosionPool.PlayBloater.
/// Root sits on the floor at the blast centre and is scaled by radius / designRadius (all systems use
/// Hierarchy scaling). Kept gentle on the eyes because many can go off at once: modest HDR, and at most
/// maxLights flash lights burn at the same time across all blasts.
/// </summary>
public class BloaterExplosionVfx : MonoBehaviour
{
    [SerializeField] private ParticleSystem[] systems = new ParticleSystem[0];
    [SerializeField] private Light flash;
    [Tooltip("Blast radius the effect is modelled at (Bloater blastRadius). Other radii scale the root.")]
    [SerializeField] private float designRadius = 3f;
    [SerializeField] private float duration = 3f;
    [SerializeField] private float lightTime = 0.28f;
    [SerializeField] private float lightIntensity = 3f;
    [SerializeField] private float lightRangePerRadius = 2.2f;
    [Tooltip("Most flash lights alive at once over every Bloater blast (chain reactions stay cheap + calm).")]
    [SerializeField] private int maxLights = 4;

    private static int litCount;
    private float timer;
    private float radius;
    private bool lit;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => litCount = 0; // domain reload is off

    public void Play(Vector3 floorPosition, float blastRadius)
    {
        radius = blastRadius;
        timer = 0f;
        transform.SetPositionAndRotation(floorPosition, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
        transform.localScale = Vector3.one * Mathf.Clamp(blastRadius / Mathf.Max(0.01f, designRadius), 0.5f, 2f);
        gameObject.SetActive(true);

        for (int i = 0; i < systems.Length; i++)
        {
            if (systems[i] == null)
                continue;
            systems[i].Clear(false);
            systems[i].Play(false);
        }

        if (flash != null)
        {
            if (!lit && litCount < maxLights)
            {
                lit = true;
                litCount++;
            }
            flash.enabled = lit;
            if (lit)
            {
                flash.range = blastRadius * lightRangePerRadius;
                flash.intensity = lightIntensity;
            }
        }
    }

    private void Update()
    {
        timer += Time.deltaTime;
        if (lit)
        {
            float k = 1f - timer / lightTime;
            if (k <= 0f)
                ReleaseLight();
            else
                flash.intensity = lightIntensity * k * k;
        }
        if (timer >= duration)
            gameObject.SetActive(false);
    }

    private void OnDisable() => ReleaseLight();

    private void ReleaseLight()
    {
        if (!lit)
            return;
        lit = false;
        litCount = Mathf.Max(0, litCount - 1);
        if (flash != null)
            flash.enabled = false;
    }
}
