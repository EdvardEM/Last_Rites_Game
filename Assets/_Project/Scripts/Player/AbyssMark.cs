using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Mark of the Abyss relic. Charges every markInterval seconds (charged right at pickup). While charged,
/// a glowing eye floats above the player; the next kill uses the charge and the killed enemy explodes:
/// enemies in markExplosionRadius take its max HP x markExplosionHealthFraction (at least
/// markExplosionMinDamage, x PlayerWeapons.TotalDamageMultiplier) and get knocked back. Then the timer restarts.
/// Blast kills never chain (the charge is already used). The eye is made at load.
/// </summary>
public class AbyssMark : MonoBehaviour
{
    private static readonly Collider[] Hits = new Collider[128];
    private static readonly List<Enemy> Targets = new(64);
    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

    [SerializeField] private EnemySpawner spawner;
    [SerializeField] private PlayerHealth player;
    [SerializeField] private PlayerWeapons weapons;
    [SerializeField] private LayerMask enemyMask = 1 << 9;
    [Tooltip("Height of the 'charged' eye above the player's feet.")]
    [SerializeField] private float markerHeight = 2.3f;
    [Tooltip("Crimson-pink: the colour grade keeps reds, violet came out white.")]
    [ColorUsage(false, true)] [SerializeField] private Color eyeColor = new(1.3f, 0.08f, 0.3f);
    [SerializeField] private Color lightColor = new(1f, 0.2f, 0.35f);

    private RelicData relic;
    private float timer;
    private bool charged;
    private Transform marker;
    private Material eyeMaterial;

    public bool Active => relic != null;
    /// <summary>True when the next kill explodes.</summary>
    public bool Charged => charged;
    /// <summary>Seconds until the next charge (0 when charged).</summary>
    public float TimeToCharge => charged ? 0f : Mathf.Max(0f, timer);

    /// <summary>Raised when a kill explodes (sound hook). Arg = blast centre.</summary>
    public event System.Action<Vector3> Exploded;

    private void Awake()
    {
        eyeMaterial = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "M_AbyssMark (runtime)" };
        eyeMaterial.SetColor(BaseColorId, new Color(0.45f, 0.02f, 0.1f));
        eyeMaterial.EnableKeyword("_EMISSION");
        eyeMaterial.SetColor(EmissionColorId, eyeColor);

        marker = new GameObject("AbyssMarkEye").transform;
        marker.SetParent(transform, false);
        // Eye: glowing almond (flattened sphere), faces the camera in LateUpdate.
        var eye = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        Destroy(eye.GetComponent<Collider>());
        eye.transform.SetParent(marker, false);
        eye.transform.localScale = new Vector3(0.8f, 0.42f, 0.42f);
        var eyeRenderer = eye.GetComponent<MeshRenderer>();
        eyeRenderer.sharedMaterial = eyeMaterial;
        eyeRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        var light = marker.gameObject.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = lightColor;
        light.intensity = 2.5f;
        light.range = 3.5f;
        light.shadows = LightShadows.None;
        marker.gameObject.SetActive(false);
    }

    private void OnDestroy()
    {
        if (eyeMaterial != null)
            Destroy(eyeMaterial);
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

    /// <summary>Relic picked up: charged right away.</summary>
    public void Activate(RelicData markRelic)
    {
        relic = markRelic;
        SetCharged(true);
    }

    /// <summary>MCP test hook: charge now (next kill explodes).</summary>
    public void DebugChargeNow()
    {
        if (relic != null)
            SetCharged(true);
    }

    private void SetCharged(bool value)
    {
        charged = value;
        if (!value)
            timer = relic.markInterval;
        marker.gameObject.SetActive(value);
    }

    private void Update()
    {
        if (relic == null || charged || player == null || player.IsDead)
            return;
        timer -= Time.deltaTime;
        if (timer <= 0f)
            SetCharged(true);
    }

    private void LateUpdate()
    {
        if (!charged || player == null)
            return;
        float t = Time.time;
        marker.position = player.transform.position + Vector3.up * (markerHeight + Mathf.Sin(t * 3f) * 0.12f);
        marker.localScale = Vector3.one * (1f + Mathf.Sin(t * 6f) * 0.12f);
        if (Camera.main != null)
            marker.rotation = Quaternion.LookRotation(marker.position - Camera.main.transform.position); // eye faces the camera
    }

    private void OnEnemyKilled(Enemy enemy)
    {
        if (!charged || relic == null)
            return;
        SetCharged(false); // before the blast: its kills must not trigger another one
        Explode(enemy);
    }

    private void Explode(Enemy source)
    {
        Vector3 center = source.transform.position;
        float radius = relic.markExplosionRadius;
        float damage = Mathf.Max(relic.markExplosionMinDamage, source.MaxHealth * relic.markExplosionHealthFraction);
        if (weapons != null)
            damage *= weapons.TotalDamageMultiplier;

        if (ExplosionPool.Instance != null)
            ExplosionPool.Instance.Play(center + Vector3.up * 0.6f, radius);
        Exploded?.Invoke(center);

        int count = Physics.OverlapSphereNonAlloc(center, radius, Hits, enemyMask, QueryTriggerInteraction.Collide);
        // Copy first: TakeDamage kills raise EnemyKilled, whose handlers may run their own overlap queries.
        Targets.Clear();
        for (int i = 0; i < count; i++)
            if (Hits[i].TryGetComponent(out Enemy enemy) && enemy != source && enemy.IsAlive)
                Targets.Add(enemy);
        foreach (Enemy enemy in Targets)
        {
            if (!enemy.IsAlive)
                continue;
            Vector3 away = enemy.transform.position - center;
            away.y = 0f;
            Vector3 kick = away.sqrMagnitude > 0.0001f ? away.normalized * relic.markExplosionKnockback : Vector3.zero;
            enemy.TakeDamage(damage, kick);
        }
        Targets.Clear();
    }
}
