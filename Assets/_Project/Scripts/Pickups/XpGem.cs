using UnityEngine;
using UnityEngine.Pool;

/// <summary>
/// Pooled XP gem (soul shard). Idles with a slow spin + bob. Once the player's
/// magnet touches it, it accelerates toward the player and is collected on arrival.
/// </summary>
public class XpGem : MonoBehaviour
{
    [SerializeField] private Transform visual;
    [SerializeField] private float spinSpeed = 120f;
    [SerializeField] private float bobHeight = 0.12f;
    [SerializeField] private float bobSpeed = 3f;
    [SerializeField] private float startFlySpeed = 4f;
    [SerializeField] private float flyAcceleration = 40f;
    [SerializeField] private float collectDistance = 0.6f;
    [Tooltip("Visual scale of a big gem that holds merged overflow XP.")]
    [SerializeField] private float mergedScale = 1.8f;

    private IObjectPool<XpGem> pool;
    private PlayerExperience collector;
    private float flySpeed;
    private float bobOffset;
    private Vector3 baseVisualScale = Vector3.one;

    public int Value { get; private set; }
    public bool IsAttracted => collector != null;
    /// <summary>True once this gem has absorbed overflow XP (shown bigger).</summary>
    public bool IsMerged { get; private set; }

    private void Awake()
    {
        if (visual != null)
            baseVisualScale = visual.localScale;
    }

    public void Drop(Vector3 position, int value, IObjectPool<XpGem> ownerPool)
    {
        pool = ownerPool;
        Value = value;
        collector = null;
        IsMerged = false;
        if (visual != null)
            visual.localScale = baseVisualScale;
        bobOffset = Random.value * Mathf.PI * 2f;
        transform.SetPositionAndRotation(position, Quaternion.identity);
        gameObject.SetActive(true);
    }

    /// <summary>Add overflow XP to this gem and show it as a big gem.</summary>
    public void Merge(int amount)
    {
        Value += amount;
        if (IsMerged)
            return;
        IsMerged = true;
        if (visual != null)
            visual.localScale = baseVisualScale * mergedScale;
    }

    /// <summary>Start flying toward the player. Called by PlayerPickupMagnet.</summary>
    public void Attract(PlayerExperience target)
    {
        if (collector != null)
            return;
        collector = target;
        flySpeed = startFlySpeed;
    }

    private void Update()
    {
        if (visual != null)
        {
            visual.Rotate(0f, spinSpeed * Time.deltaTime, 0f, Space.World);
            visual.localPosition = new Vector3(0f, Mathf.Sin(Time.time * bobSpeed + bobOffset) * bobHeight, 0f);
        }

        if (collector == null)
            return;

        Vector3 targetPos = collector.transform.position + Vector3.up * 0.8f;
        Vector3 toTarget = targetPos - transform.position;
        float distance = toTarget.magnitude;
        if (distance <= collectDistance)
        {
            collector.AddXp(Value);
            Release();
            return;
        }

        flySpeed += flyAcceleration * Time.deltaTime;
        transform.position += toTarget / distance * Mathf.Min(flySpeed * Time.deltaTime, distance);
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
