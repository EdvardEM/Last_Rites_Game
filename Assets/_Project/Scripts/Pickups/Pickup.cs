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
    [Tooltip("Blink flashes per second in the last seconds before despawn.")]
    [SerializeField] private float blinkRate = 6f;

    private IObjectPool<Pickup> pool;
    private PickupDropper owner;
    private Transform player;
    private float attractRadiusSqr;
    private bool attracted;
    private float flySpeed;
    private float phase;
    private Vector3 baseScale = Vector3.one;
    private float lifeLeft;      // <= 0 at drop = never despawns
    private bool expires;
    private float blinkTime;

    public PickupKind Kind => kind;

    private void Awake()
    {
        if (visual != null)
            baseScale = visual.localScale;
    }

    /// <param name="lifetime">Seconds on the floor before it vanishes; 0 = never.</param>
    /// <param name="blinkSeconds">It blinks this long before vanishing.</param>
    public void Drop(Vector3 position, Transform playerTarget, float attractRadius, PickupDropper dropper, IObjectPool<Pickup> ownerPool,
                     float lifetime = 0f, float blinkSeconds = 0f)
    {
        pool = ownerPool;
        owner = dropper;
        player = playerTarget;
        attractRadiusSqr = attractRadius * attractRadius;
        attracted = false;
        expires = lifetime > 0f;
        lifeLeft = lifetime;
        blinkTime = blinkSeconds;
        SetVisible(true);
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

        // Despawn clock: game time (stops in menus), frozen while flying to the player.
        if (expires && !attracted)
        {
            lifeLeft -= Time.deltaTime;
            if (lifeLeft <= 0f)
            {
                Release();
                return;
            }
            SetVisible(lifeLeft > blinkTime || Mathf.Repeat(lifeLeft * blinkRate, 1f) > 0.35f);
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
        SetVisible(true);
    }

    private void SetVisible(bool on)
    {
        if (visual != null && visual.gameObject.activeSelf != on)
            visual.gameObject.SetActive(on);
    }

    private void Release()
    {
        attracted = false;
        SetVisible(true);
        if (pool != null)
            pool.Release(this);
        else
            gameObject.SetActive(false);
    }
}
