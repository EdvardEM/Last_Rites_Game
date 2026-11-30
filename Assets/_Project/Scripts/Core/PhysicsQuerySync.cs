using UnityEngine;

/// <summary>
/// The game uses physics only for queries (Overlap*, Raycast, CharacterController).
/// Project Settings > Physics > Simulation Mode = Script and nothing calls Physics.Simulate,
/// so no physics step runs (it re-checked every crowded enemy pair, 1-6 ms spikes).
/// Without a step, moved colliders must be pushed into the physics scene by hand: this does
/// it once per frame, after NavMesh agents move (PreUpdate) and before any Update query.
/// </summary>
[DefaultExecutionOrder(-1000)]
public class PhysicsQuerySync : MonoBehaviour
{
    private void Awake()
    {
        if (Physics.simulationMode != SimulationMode.Script)
            Debug.LogWarning("PhysicsQuerySync expects Physics Simulation Mode = Script (Project Settings > Physics).", this);
    }

    private void Update()
    {
        Physics.SyncTransforms();
    }
}
