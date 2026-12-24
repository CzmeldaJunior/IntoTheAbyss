using UnityEngine;

// GDD 5.4: Screamer, an enemy that does not attack but calls the others.
[CreateAssetMenu(fileName = "ScreamerData", menuName = "Scriptable Objects/ScreamerData")]
public class ScreamerData : EnemyData
{
    [Header("Scream")]
    public float screamWindup;

    // It stands still with its mask open for this long before it runs away.
    public float screamDuration = 1.2f;

    // Loudness multiplies the hearing range of enemies (gunshot = 1).
    public float screamLoudness;

    [Header("Death")]
    // The body stays on the ground this long.
    public float corpseTime = 3f;

    [Header("Flee")]
    // How far ahead it picks the point it runs to.
    public float fleeDistance;
}
