using UnityEngine;

/// <summary>
/// One world-space particle system for blood smeared on the floor (Blood Chalice orb trail).
/// Each particle is a flat stamp lying on the floor that darkens and fades out over a few seconds,
/// so the trail outlives the pooled orb that painted it. Created once at load by the first
/// <see cref="BloodOrbRoller"/> (pool prewarm), never mid-play.
/// </summary>
public class BloodSmearEmitter : MonoBehaviour
{
    public static BloodSmearEmitter Instance { get; private set; }

    [SerializeField] private ParticleSystem stamps;

    private ParticleSystem.EmitParams emitParams;

    /// <summary>Spawns the shared emitter from <paramref name="prefab"/> if none exists yet.</summary>
    public static void Ensure(BloodSmearEmitter prefab)
    {
        if (Instance == null && prefab != null)
            Instantiate(prefab);
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        emitParams.applyShapeToPosition = false;
        emitParams.velocity = Vector3.zero;
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    /// <summary>Emit one floor stamp. <paramref name="rotation"/> in degrees around the up axis. GC-free.</summary>
    public void Emit(Vector3 position, float size, float rotation, float lifetime, Color32 color)
    {
        emitParams.position = position;
        emitParams.startSize = size;
        emitParams.rotation = rotation;
        emitParams.startLifetime = lifetime;
        emitParams.startColor = color;
        stamps.Emit(emitParams, 1);
    }
}
