using UnityEngine;

/// <summary>
/// Pulls XP gems inside PlayerData.pickupRadius toward the player.
/// </summary>
[RequireComponent(typeof(PlayerExperience))]
public class PlayerPickupMagnet : MonoBehaviour
{
    [SerializeField] private PlayerData data;
    [SerializeField] private LayerMask pickupMask;

    private readonly Collider[] hits = new Collider[64];
    private PlayerExperience experience;

    private void Awake()
    {
        experience = GetComponent<PlayerExperience>();
    }

    private void FixedUpdate()
    {
        int count = Physics.OverlapSphereNonAlloc(transform.position, data.pickupRadius, hits, pickupMask,
                                                  QueryTriggerInteraction.Collide);
        for (int i = 0; i < count; i++)
        {
            if (hits[i].TryGetComponent(out XpGem gem) && !gem.IsAttracted)
                gem.Attract(experience);
        }
    }

    private void OnDrawGizmosSelected()
    {
        if (data == null)
            return;
        Gizmos.color = new Color(0.3f, 1f, 0.8f);
        Gizmos.DrawWireSphere(transform.position, data.pickupRadius);
    }
}
