using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Eye of the Abyss relic. Once active: every markInterval seconds the nearest unmarked enemy in range
/// gets marked (glowing violet eye floats above it + light). When a marked enemy is killed it
/// explodes: enemies in markExplosionRadius take marked max HP x markExplosionHealthFraction
/// (at least markExplosionMinDamage, x PlayerWeapons.DamageMultiplier) and get knocked back.
/// Blasts can kill other marked enemies, which then explode too. Markers are made at load (pooled).
/// </summary>
public class AbyssEye : MonoBehaviour
{
    private static readonly Collider[] Hits = new Collider[128];
    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

    [SerializeField] private EnemySpawner spawner;
    [SerializeField] private PlayerHealth player;
    [SerializeField] private PlayerWeapons weapons;
    [SerializeField] private LayerMask enemyMask = 1 << 9;
    [Tooltip("Markers made at load = most marked enemies at once.")]
    [SerializeField] private int maxMarks = 6;
    [SerializeField] private float markerHeight = 2.3f;
    [Tooltip("Crimson-pink: the colour grade keeps reds, violet came out white.")]
    [ColorUsage(false, true)] [SerializeField] private Color eyeColor = new(1.3f, 0.08f, 0.3f);
    [SerializeField] private Color lightColor = new(1f, 0.2f, 0.35f);

    private struct Mark
    {
        public Enemy enemy;
        public Transform marker;
    }

    private readonly List<Mark> marks = new();
    private readonly Stack<Transform> freeMarkers = new();
    private RelicData relic;
    private float timer;
    private Material eyeMaterial;

    public bool Active => relic != null;
    public int MarkedCount => marks.Count;

    /// <summary>Raised when a marked enemy explodes (sound hook). Arg = blast centre.</summary>
    public event System.Action<Vector3> Exploded;

    private void Awake()
    {
        eyeMaterial = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "M_AbyssEye (runtime)" };
        eyeMaterial.SetColor(BaseColorId, new Color(0.45f, 0.02f, 0.1f));
        eyeMaterial.EnableKeyword("_EMISSION");
        eyeMaterial.SetColor(EmissionColorId, eyeColor);

        for (int i = 0; i < maxMarks; i++)
        {
            var root = new GameObject("AbyssMark" + i).transform;
            root.SetParent(transform, false);
            // Eye: glowing violet almond (flattened sphere), faces the camera in LateUpdate.
            var eye = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(eye.GetComponent<Collider>());
            eye.transform.SetParent(root, false);
            eye.transform.localScale = new Vector3(0.8f, 0.42f, 0.42f);
            var eyeRenderer = eye.GetComponent<MeshRenderer>();
            eyeRenderer.sharedMaterial = eyeMaterial;
            eyeRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var light = root.gameObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = lightColor;
            light.intensity = 2.5f;
            light.range = 3.5f;
            light.shadows = LightShadows.None;
            root.gameObject.SetActive(false);
            freeMarkers.Push(root);
        }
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

    /// <summary>Relic picked up: start marking (first mark right away).</summary>
    public void Activate(RelicData eyeRelic)
    {
        relic = eyeRelic;
        timer = 0f;
    }

    private void Update()
    {
        if (relic == null || player == null || player.IsDead)
            return;

        // Drop marks whose enemy died without a kill (fuse) or went back to the pool.
        for (int i = marks.Count - 1; i >= 0; i--)
            if (marks[i].enemy == null || !marks[i].enemy.IsAlive)
                ReleaseMark(i);

        timer -= Time.deltaTime;
        if (timer <= 0f)
            timer = MarkNearest() != null ? relic.markInterval : 0.5f; // nobody in range: retry soon
    }

    private void LateUpdate()
    {
        float t = Time.time;
        for (int i = 0; i < marks.Count; i++)
        {
            Transform m = marks[i].marker;
            Transform e = marks[i].enemy.transform;
            m.position = e.position + Vector3.up * (markerHeight * e.localScale.y + Mathf.Sin(t * 3f + i) * 0.12f);
            m.localScale = Vector3.one * (1f + Mathf.Sin(t * 6f + i) * 0.12f);
            if (Camera.main != null)
                m.rotation = Quaternion.LookRotation(m.position - Camera.main.transform.position); // eye faces the camera
        }
    }

    /// <summary>Mark the nearest unmarked enemy in range now (also the MCP test hook). Null if none.</summary>
    public Enemy MarkNearest()
    {
        if (relic == null || player == null || freeMarkers.Count == 0)
            return null;
        Vector3 p = player.transform.position;
        int count = Physics.OverlapSphereNonAlloc(p, relic.markRange, Hits, enemyMask, QueryTriggerInteraction.Collide);
        Enemy best = null;
        float bestSqr = float.MaxValue;
        for (int i = 0; i < count; i++)
        {
            if (!Hits[i].TryGetComponent(out Enemy enemy) || !enemy.IsAlive || IsMarked(enemy))
                continue;
            float d = (enemy.transform.position - p).sqrMagnitude;
            if (d < bestSqr)
            {
                bestSqr = d;
                best = enemy;
            }
        }
        if (best == null)
            return null;
        Transform marker = freeMarkers.Pop();
        marker.gameObject.SetActive(true);
        marks.Add(new Mark { enemy = best, marker = marker });
        return best;
    }

    public bool IsMarked(Enemy enemy)
    {
        for (int i = 0; i < marks.Count; i++)
            if (marks[i].enemy == enemy)
                return true;
        return false;
    }

    private void OnEnemyKilled(Enemy enemy)
    {
        for (int i = 0; i < marks.Count; i++)
        {
            if (marks[i].enemy != enemy)
                continue;
            ReleaseMark(i);
            Explode(enemy);
            return;
        }
    }

    private void Explode(Enemy source)
    {
        Vector3 center = source.transform.position;
        float radius = relic.markExplosionRadius;
        float damage = Mathf.Max(relic.markExplosionMinDamage, source.MaxHealth * relic.markExplosionHealthFraction);
        if (weapons != null)
            damage *= weapons.DamageMultiplier;

        if (ExplosionPool.Instance != null)
            ExplosionPool.Instance.Play(center + Vector3.up * 0.6f, radius);
        Exploded?.Invoke(center);

        int count = Physics.OverlapSphereNonAlloc(center, radius, Hits, enemyMask, QueryTriggerInteraction.Collide);
        // Copy first: TakeDamage can kill a marked enemy whose blast reuses Hits.
        var targets = ListPool.Get();
        for (int i = 0; i < count; i++)
            if (Hits[i].TryGetComponent(out Enemy enemy) && enemy != source && enemy.IsAlive)
                targets.Add(enemy);
        foreach (Enemy enemy in targets)
        {
            if (!enemy.IsAlive)
                continue;
            Vector3 away = enemy.transform.position - center;
            away.y = 0f;
            Vector3 kick = away.sqrMagnitude > 0.0001f ? away.normalized * relic.markExplosionKnockback : Vector3.zero;
            enemy.TakeDamage(damage, kick);
        }
        ListPool.Release(targets);
    }

    private void ReleaseMark(int index)
    {
        Transform marker = marks[index].marker;
        marker.gameObject.SetActive(false);
        freeMarkers.Push(marker);
        marks.RemoveAt(index);
    }

    /// <summary>Tiny list pool: chain blasts nest, so one shared list is not enough. GC-free after warm-up.</summary>
    private static class ListPool
    {
        private static readonly Stack<List<Enemy>> Free = new();
        public static List<Enemy> Get() => Free.Count > 0 ? Free.Pop() : new List<Enemy>(32);
        public static void Release(List<Enemy> list)
        {
            list.Clear();
            Free.Push(list);
        }
    }
}
