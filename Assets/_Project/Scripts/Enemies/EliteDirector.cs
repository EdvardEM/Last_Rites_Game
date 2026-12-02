using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Spawns an elite every RelicSettings.eliteInterval (+- jitter) from firstEliteMinute on: a normal
/// enemy type (by current spawn weight) with more HP + damage, bigger, glowing, with a point light
/// following it. Killing an elite drops a relic chest (PickupDropper.DropChest).
/// Glowing materials are made once per base material and shared by every elite.
/// </summary>
public class EliteDirector : MonoBehaviour
{
    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

    [SerializeField] private RelicSettings settings;
    [SerializeField] private EnemySpawner spawner;
    [SerializeField] private PickupDropper dropper;
    [Tooltip("Run clock (GameManager.ElapsedTime).")]
    [SerializeField] private GameManager game;
    [SerializeField] private float chestDropHeight = 0.5f;

    private readonly Dictionary<Material, Material> eliteVariants = new();
    private readonly List<Enemy> elites = new();
    private Light[] lights;
    private float timer = -1f;

    /// <summary>Raised when an elite spawns (banner / sound hooks).</summary>
    public event System.Action<Enemy> EliteSpawned;

    public int AliveElites => elites.Count;

    private void Awake()
    {
        // One light per possible elite, made at load (never Instantiate mid-play).
        int count = settings != null ? Mathf.Max(1, settings.maxElitesAlive) : 1;
        lights = new Light[count];
        for (int i = 0; i < count; i++)
        {
            var go = new GameObject("EliteLight" + i);
            go.transform.SetParent(transform, false);
            var light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.shadows = LightShadows.None;
            if (settings != null)
            {
                light.color = settings.eliteLightColor;
                light.intensity = settings.eliteLightIntensity;
                light.range = settings.eliteLightRange;
            }
            go.SetActive(false);
            lights[i] = light;
        }
    }

    private void OnEnable()
    {
        if (spawner != null)
            spawner.EnemyKilled += OnEnemyKilled;
    }

    private void OnDisable()
    {
        if (spawner != null)
            spawner.EnemyKilled -= OnEnemyKilled;
    }

    private void OnDestroy()
    {
        foreach (Material m in eliteVariants.Values)
            if (m != null)
                Destroy(m);
        eliteVariants.Clear();
    }

    private float Minutes => (game != null ? game.ElapsedTime : Time.timeSinceLevelLoad) / 60f;

    private void Update()
    {
        if (settings == null || spawner == null)
            return;

        // Drop elites that died or went back to the pool.
        for (int i = elites.Count - 1; i >= 0; i--)
            if (elites[i] == null || !elites[i].IsAlive || !elites[i].IsElite)
                elites.RemoveAt(i);

        if (spawner.IsSpawning && Minutes >= settings.firstEliteMinute)
        {
            if (timer < 0f)
                timer = 0f; // first elite right at firstEliteMinute
            timer -= Time.deltaTime;
            if (timer <= 0f && elites.Count < settings.maxElitesAlive)
            {
                if (SpawnElite() != null)
                    timer = settings.eliteInterval + Random.Range(-settings.eliteIntervalJitter, settings.eliteIntervalJitter);
                else
                    timer = 1f; // no spawn point / no type yet: retry soon
            }
        }
    }

    private void LateUpdate()
    {
        for (int i = 0; i < lights.Length; i++)
        {
            bool on = i < elites.Count;
            if (lights[i].gameObject.activeSelf != on)
                lights[i].gameObject.SetActive(on);
            if (on)
                lights[i].transform.position = elites[i].transform.position + Vector3.up * 1.2f;
        }
    }

    /// <summary>Spawn one elite now (also the MCP test hook). Null if no spawn point or type.</summary>
    public Enemy SpawnElite()
    {
        if (settings == null || spawner == null)
            return null;
        Enemy enemy = spawner.SpawnEliteCandidate(settings.eliteTypes);
        if (enemy == null)
            return null;
        enemy.MakeElite(settings.eliteHealthMultiplier, settings.eliteDamageMultiplier, settings.eliteScale, this);
        elites.Add(enemy);
        EliteSpawned?.Invoke(enemy);
        return enemy;
    }

    private void OnEnemyKilled(Enemy enemy)
    {
        if (enemy == null || !enemy.IsElite)
            return;
        elites.Remove(enemy);
        if (dropper != null)
            dropper.DropChest(enemy.transform.position + Vector3.up * chestDropHeight);
    }

    /// <summary>Glowing copy of <paramref name="source"/>, made once and shared by all elites.</summary>
    public Material EliteMaterial(Material source)
    {
        if (source == null)
            return null;
        if (eliteVariants.TryGetValue(source, out Material variant))
            return variant;

        variant = new Material(source) { name = source.name + " (Elite)" };
        Color glow = settings != null ? settings.eliteGlow : Color.yellow;
        if (variant.HasProperty(BaseColorId))
        {
            Color baseColor = variant.GetColor(BaseColorId);
            Color tint = new Color(Mathf.Clamp01(glow.r), Mathf.Clamp01(glow.g), Mathf.Clamp01(glow.b), baseColor.a);
            variant.SetColor(BaseColorId, Color.Lerp(baseColor, tint, settings != null ? settings.eliteTint : 0.35f));
        }
        if (variant.HasProperty(EmissionColorId))
        {
            // Keep the source's own glow (eyes, cracks, horn rims) and add the elite glow on top.
            Color own = variant.IsKeywordEnabled("_EMISSION") ? variant.GetColor(EmissionColorId) : Color.black;
            variant.EnableKeyword("_EMISSION");
            variant.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            variant.SetColor(EmissionColorId, own + glow * (settings != null ? settings.eliteEmission : 0.12f));
        }
        eliteVariants[source] = variant;
        return variant;
    }
}
