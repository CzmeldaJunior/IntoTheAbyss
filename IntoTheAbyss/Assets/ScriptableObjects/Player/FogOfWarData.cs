using UnityEngine;

// GDD 7.1: how far players see and how the world looks outside their sight.
[CreateAssetMenu(fileName = "FogOfWar", menuName = "Scriptable Objects/FogOfWarData")]
public class FogOfWarData : ScriptableObject
{
    [Header("--SIGHT--")]

    // Full angle of the vision cone in degrees, without a flashlight (GDD 3.7).
    [Range(1f, 360f)]
    public float coneAngle = 100f;

    // Length of the vision cone in metres.
    public float coneRange = 25f;

    // Players see this far in every direction.
    public float nearRange = 4f;

    // Only these layers block sight.
    public LayerMask wallMask;

    // Rays of one player, spread evenly all around. More rays = cleaner edges of the shadows behind walls.
    [Range(90, 2048)]
    public int rayCount = 720;

    [Header("--SOFT EDGES--")]

    // Width of the soft edge on each side of the cone, in degrees. It lies inside the cone.
    public float coneEdgeSoftness = 8f;

    // The end of the cone fades over this many metres.
    public float coneRangeSoftness = 4f;

    // The edge of the near circle fades over this many metres, outside the circle.
    public float nearRangeSoftness = 1f;

    [Header("--LOOK--")]

    // The world outside sight is multiplied by this colour.
    public Color hiddenTint = new Color(0.16f, 0.18f, 0.24f);

    // How far behind the visible side of a wall the picture stays lit, so the walls themselves can be seen.
    // It fades out over another 0.15 m. Together they must not be more than the thinnest wall (0.5 m), or light shows behind it.
    public float wallDepth = 0.35f;
}
