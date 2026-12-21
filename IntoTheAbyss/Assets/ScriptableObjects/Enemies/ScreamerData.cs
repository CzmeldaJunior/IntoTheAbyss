using UnityEngine;

// GDD 5.4: Screamer, an enemy that does not attack but calls the others.
[CreateAssetMenu(fileName = "ScreamerData", menuName = "Scriptable Objects/ScreamerData")]
public class ScreamerData : EnemyData
{
    [Header("Scream")]
    public float screamWindup;

    // Loudness multiplies the hearing range of enemies (gunshot = 1).
    public float screamLoudness;

    [Header("Flee")]
    // How far ahead it picks the point it runs to.
    public float fleeDistance;
}
