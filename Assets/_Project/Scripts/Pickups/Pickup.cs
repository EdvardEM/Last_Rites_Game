using UnityEngine;
using UnityEngine.Pool;

public enum PickupKind
{
    Magnet,
    Heart,
    /// <summary>Relic chest from an elite: opens the relic reel (LevelUpController.ShowRelicChest).</summary>
    Chest,
}

/// <summary>
/// Pooled special pickup (magnet, heart). Spins and bobs; once the player is inside the pickup
/// radius it flies to them like an XP gem, and PickupDropper applies the effect on arrival.
/// Pickups the player cannot use yet (heart at full health, see PickupDropper.CanCollect) stay
/// on the floor, or stop flying, until they can. A magnet pulls every heart (Attract).
/// Distance checks only (a handful exist at once), no collider.
/// </summary>
public class Pickup : MonoBehaviour
{
    [SerializeField] private PickupKind kind;
    [SerializeField] private Transform visual;
    [SerializeField] private float spinSpeed = 90f;
    [SerializeField] private float bobHeight = 0.15f;
    [SerializeField] private float bobSpeed = 2.5f;
    [Tooltip("Gentle size pulse so it reads as special next to XP gems.")]
    [SerializeField] private float pulseAmount = 0.12f;
    [SerializeField] private float pulseSpeed = 4f;
    [SerializeField] private float startFlySpeed = 4f;
    [SerializeField] private float flyAcceleration = 40f;
    [SerializeField] private float collectDistance = 0.7f;

    private IObjectPool<Pickup> pool;
    private PickupDropper owner;
    private Transform player;
    private float attractRadiusSqr;
    private bool attracted;
    private float flySpeed;
    private float phase;
    private Vector3 baseScale = Vector3.one;

    public PickupKind Kind => kind;

    private void Awake()
    {
        if (visual != null)
            baseScale = visual.localScale;
    }

    public void Drop(Vector3 position, Transform playerTarget, float attractRadius, PickupDropper dropper, IObjectPool<Pickup> ownerPool)
    {
        pool = ownerPool;
        owner = dropper;
        player = playerTarget;
        attractRadiusSqr = attractRadius * attractRadius;
        attracted = false;
        phase = Random.value * Mathf.PI * 2f;
        transform.SetPositionAndRotation(position, Quaternion.identity);
        gameObject.SetActive(true);
    }

    private void Update()
    {
        float t = Time.time;
        if (visual != null)
        {
            visual.Rotate(0f, spinSpeed * Time.deltaTime, 0f, Space.World);
            visual.localPosition = new Vector3(0f, Mathf.Sin(t * bobSpeed + phase) * bobHeight, 0f);
            visual.localScale = baseScale * (1f + Mathf.Sin(t * pulseSpeed + phase) * pulseAmount);
        }

        if (player == null)
            return;

        Vector3 target = player.position + Vector3.up * 0.8f;
        Vector3 to = target - transform.position;
        float distSqr = to.sqrMagnitude;

        bool usable = owner == null || owner.CanCollect(kind);
        if (!attracted)
        {
            Vector3 flat = to;
            flat.y = 0f;
            if (usable && flat.sqrMagnitude <= attractRadiusSqr)
                Attract();
            return;
        }
        if (!usable)
        {
            attracted = false; // e.g. healed to full on the way: wait here
            return;
        }

        float dist = Mathf.Sqrt(distSqr);
        if (dist <= collectDistance)
        {
            owner?.Collect(this);
            Release();
            return;
        }
        flySpeed += flyAcceleration * Time.deltaTime;
        transform.position += to / dist * Mathf.Min(flySpeed * Time.deltaTime, dist);
    }

    /// <summary>Fly to the player now, from anywhere on the map (magnet).</summary>
    public void Attract()
    {
        if (attracted)
            return;
        attracted = true;
        flySpeed = startFlySpeed;
    }

    private void Release()
    {
        attracted = false;
        if (pool != null)
            pool.Release(this);
        else
            gameObject.SetActive(false);
    }
}
