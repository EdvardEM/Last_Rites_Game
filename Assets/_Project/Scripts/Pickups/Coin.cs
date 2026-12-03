using UnityEngine;
using UnityEngine.Pool;

/// <summary>
/// Pooled gold coin. Pops out of a dead enemy in a small hop, then spins upright around itself and
/// bobs. Once the player's magnet touches it, it accelerates toward the player and is banked in the
/// PlayerWallet on arrival. One coin object can carry several coins (Value): big drops are split
/// over a capped number of objects (CoinDropper).
/// </summary>
public class Coin : MonoBehaviour
{
    [SerializeField] private Transform visual;
    [Tooltip("Spin around the coin's own upright axis (degrees per second).")]
    [SerializeField] private float spinSpeed = 220f;
    [SerializeField] private float bobHeight = 0.08f;
    [SerializeField] private float bobSpeed = 3.5f;
    [SerializeField] private float hopTime = 0.4f;
    [SerializeField] private float hopHeight = 0.6f;
    [SerializeField] private float startFlySpeed = 4f;
    [SerializeField] private float flyAcceleration = 40f;
    [SerializeField] private float collectDistance = 0.6f;
    [Tooltip("Visual scale of a coin that holds merged overflow coins.")]
    [SerializeField] private float mergedScale = 1.7f;

    private IObjectPool<Coin> pool;
    private PlayerWallet collector;
    private Vector3 hopFrom;
    private Vector3 hopTo;
    private float hopAge;
    private float flySpeed;
    private float bobOffset;
    private float spin;
    private Vector3 baseVisualScale = Vector3.one;

    public int Value { get; private set; }
    public bool IsAttracted => collector != null;
    public bool IsMerged { get; private set; }

    private void Awake()
    {
        if (visual != null)
            baseVisualScale = visual.localScale;
    }

    /// <summary>Activate at <paramref name="from"/> (the enemy) and hop to <paramref name="to"/> on the floor.</summary>
    public void Drop(Vector3 from, Vector3 to, int value, IObjectPool<Coin> ownerPool)
    {
        pool = ownerPool;
        Value = value;
        collector = null;
        IsMerged = false;
        hopFrom = from;
        hopTo = to;
        hopAge = 0f;
        bobOffset = Random.value * Mathf.PI * 2f;
        spin = Random.Range(0f, 360f);
        if (visual != null)
            visual.localScale = baseVisualScale;
        transform.SetPositionAndRotation(from, Quaternion.identity);
        gameObject.SetActive(true);
    }

    /// <summary>Add overflow coins to this one and show it bigger.</summary>
    public void Merge(int amount)
    {
        Value += amount;
        if (IsMerged)
            return;
        IsMerged = true;
        if (visual != null)
            visual.localScale = baseVisualScale * mergedScale;
    }

    /// <summary>Start flying toward the player. Called by PlayerPickupMagnet / magnet pickup.</summary>
    public void Attract(PlayerWallet target)
    {
        if (collector != null)
            return;
        collector = target;
        flySpeed = startFlySpeed;
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        if (visual != null)
        {
            spin = Mathf.Repeat(spin + spinSpeed * dt, 360f);
            visual.localRotation = Quaternion.Euler(0f, spin, 0f);
            visual.localPosition = new Vector3(0f, Mathf.Sin(Time.time * bobSpeed + bobOffset) * bobHeight, 0f);
        }

        if (collector == null)
        {
            if (hopAge < hopTime)
            {
                hopAge += dt;
                float t = Mathf.Clamp01(hopAge / hopTime);
                Vector3 p = Vector3.Lerp(hopFrom, hopTo, t);
                p.y += 4f * hopHeight * t * (1f - t); // parabola, lands on hopTo
                transform.position = p;
            }
            return;
        }

        Vector3 targetPos = collector.transform.position + Vector3.up * 0.8f;
        Vector3 toTarget = targetPos - transform.position;
        float distance = toTarget.magnitude;
        if (distance <= collectDistance)
        {
            collector.AddCoins(Value);
            Release();
            return;
        }

        flySpeed += flyAcceleration * dt;
        transform.position += toTarget / distance * Mathf.Min(flySpeed * dt, distance);
    }

    private void Release()
    {
        collector = null;
        if (pool != null)
            pool.Release(this);
        else
            gameObject.SetActive(false);
    }
}
