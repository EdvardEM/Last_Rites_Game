using UnityEngine;

/// <summary>
/// Checks for touching enemies each physics step and applies the strongest
/// contact damage. Enemy colliders are triggers, so the player walks through
/// crowds instead of getting body-blocked.
/// </summary>
[RequireComponent(typeof(PlayerHealth))]
public class PlayerContactSensor : MonoBehaviour
{
    [SerializeField] private LayerMask enemyMask;
    [SerializeField] private Vector3 offset = new(0f, 1f, 0f);
    [SerializeField] private float radius = 0.8f;

    private readonly Collider[] hits = new Collider[32];
    private PlayerHealth health;

    /// <summary>Hurtbox sphere radius (m). Enemies touching this sphere deal contact damage.</summary>
    public float Radius => radius;

    private void Awake()
    {
        health = GetComponent<PlayerHealth>();
    }

    private void FixedUpdate()
    {
        if (health.IsDead || health.IsInvulnerable)
            return;

        int count = Physics.OverlapSphereNonAlloc(transform.position + offset, radius, hits, enemyMask,
                                                  QueryTriggerInteraction.Collide);
        float strongest = 0f;
        for (int i = 0; i < count; i++)
        {
            if (hits[i].TryGetComponent(out Enemy enemy) && enemy.IsAlive)
                strongest = Mathf.Max(strongest, enemy.ContactDamage);
        }

        if (strongest > 0f)
            health.TakeDamage(strongest);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position + offset, radius);
    }
}
