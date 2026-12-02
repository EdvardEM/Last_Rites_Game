using UnityEngine;

/// <summary>
/// Feeds the see-through hole of the cathedral walls (shader Survivors/CathedralWall): every frame the
/// global _SurvivorsWallFade = player chest position (xyz) + hole radius (w). Wall fragments between the
/// camera and the player inside that radius (on screen) dither away. Off (w = 0) while disabled, so the
/// walls render whole in edit mode. Lives on the CathedralWalls root.
/// </summary>
public class CathedralWallFade : MonoBehaviour
{
    private static readonly int FadeId = Shader.PropertyToID("_SurvivorsWallFade");

    [Tooltip("Followed target. Empty = the object tagged Player.")]
    [SerializeField] private Transform target;
    [Tooltip("Hole centre height above the target pivot (m).")]
    [SerializeField] private float heightOffset = 1f;
    [Tooltip("Hole radius on screen (m). Inner 60% fully clear, outer edge dithers.")]
    [SerializeField] private float radius = 7f;

    private void OnEnable()
    {
        if (target == null)
        {
            var player = GameObject.FindWithTag("Player");
            if (player != null)
                target = player.transform;
        }
    }

    private void LateUpdate()
    {
        if (target == null)
        {
            Shader.SetGlobalVector(FadeId, Vector4.zero);
            return;
        }
        Vector3 p = target.position + Vector3.up * heightOffset;
        Shader.SetGlobalVector(FadeId, new Vector4(p.x, p.y, p.z, radius));
    }

    private void OnDisable() => Shader.SetGlobalVector(FadeId, Vector4.zero);
}
