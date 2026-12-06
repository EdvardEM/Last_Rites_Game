using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Mark of the Abyss relic (user 2026-12-06: a chance per hit, not a timer). Every weapon hit
/// (PlayerWeapons.EnemyHit, raised by Projectile.Hit) has RelicData.markChance to make the hit enemy explode with
/// the Brimstone Bloater blast (ExplosionPool.PlayBloater + the Bloater explosion sound via the static Blasted
/// event). Enemies in markExplosionRadius, the hit one included, take max(markExplosionMinDamage, its max HP x
/// markExplosionHealthFraction) x PlayerWeapons.TotalDamageMultiplier and get knocked back. Bosses and elites only
/// use the minimum (60% of a boss's HP would wipe the screen). Blast damage goes straight to the enemies, not
/// through a projectile, so a blast never rolls another blast.
/// </summary>
public class AbyssMark : MonoBehaviour
{
    private static readonly Collider[] Hits = new Collider[128];
    private static readonly List<Enemy> Targets = new(64);

    [SerializeField] private PlayerWeapons weapons;
    [SerializeField] private LayerMask enemyMask = 1 << 9;

    private RelicData relic;
    private bool subscribed;

    public bool Active => relic != null;

    /// <summary>Raised on every Mark blast (Bloater explosion sound). Arg = blast centre.</summary>
    public static event System.Action<Vector3> Blasted;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => Blasted = null; // domain reload is off

    private void OnEnable() => Subscribe(relic != null);
    private void OnDisable() => Subscribe(false);

    private void Subscribe(bool on)
    {
        if (on == subscribed || weapons == null)
            return;
        subscribed = on;
        if (on)
            weapons.EnemyHit += OnEnemyHit;
        else
            weapons.EnemyHit -= OnEnemyHit;
    }

    /// <summary>Relic picked up: hits start rolling.</summary>
    public void Activate(RelicData markRelic)
    {
        relic = markRelic;
        Subscribe(isActiveAndEnabled);
    }

    /// <summary>MCP test hook: blow up this enemy now as if the chance hit.</summary>
    public void DebugExplode(Enemy enemy)
    {
        if (relic != null && enemy != null)
            Explode(enemy);
    }

    private void OnEnemyHit(Enemy enemy, WeaponData source)
    {
        if (relic == null || enemy == null || Random.value >= relic.markChance)
            return;
        Explode(enemy);
    }

    private void Explode(Enemy source)
    {
        Vector3 center = source.transform.position;
        float radius = relic.markExplosionRadius;
        float baseHealth = source.IsBoss || source.IsElite ? 0f : source.MaxHealth;
        float damage = Mathf.Max(relic.markExplosionMinDamage, baseHealth * relic.markExplosionHealthFraction);
        if (weapons != null)
            damage *= weapons.TotalDamageMultiplier;

        if (ExplosionPool.Instance != null)
            ExplosionPool.Instance.PlayBloater(center, radius);
        Blasted?.Invoke(center);

        int count = Physics.OverlapSphereNonAlloc(center, radius, Hits, enemyMask, QueryTriggerInteraction.Collide);
        // Copy first: TakeDamage kills raise EnemyKilled, whose handlers may run their own overlap queries.
        Targets.Clear();
        for (int i = 0; i < count; i++)
            if (Hits[i].TryGetComponent(out Enemy enemy) && enemy.IsAlive && !Targets.Contains(enemy))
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
