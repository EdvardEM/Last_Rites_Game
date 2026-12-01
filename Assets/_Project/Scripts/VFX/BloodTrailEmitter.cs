using UnityEngine;

/// <summary>
/// One world-space particle system for all blood droplets (scythe slash trails). Droplets fall
/// with gravity, hit a plane just above the floor (particle-internal collision, no physics engine)
/// and spawn a fading splat (sub-emitter). Particles outlive the pooled projectile that emitted them.
/// Created once at load by the first <see cref="BloodSlashTrail"/> (pool prewarm), never mid-play.
/// </summary>
public class BloodTrailEmitter : MonoBehaviour
{
    public static BloodTrailEmitter Instance { get; private set; }

    [SerializeField] private ParticleSystem droplets;

    private ParticleSystem.EmitParams emitParams;

    /// <summary>Spawns the shared emitter from <paramref name="prefab"/> if none exists yet.</summary>
    public static void Ensure(BloodTrailEmitter prefab)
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
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    /// <summary>Emit one droplet. GC-free.</summary>
    public void Emit(Vector3 position, Vector3 velocity, float size, float lifetime, Color32 color)
    {
        emitParams.position = position;
        emitParams.velocity = velocity;
        emitParams.startSize = size;
        emitParams.startLifetime = lifetime;
        emitParams.startColor = color;
        droplets.Emit(emitParams, 1);
    }
}
