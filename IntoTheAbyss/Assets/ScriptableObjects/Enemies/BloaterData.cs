using UnityEngine;

// GDD 5.4: Bloater, bursts next to a player or when killed. The burst deals attackDamage.
[CreateAssetMenu(fileName = "BloaterData", menuName = "Scriptable Objects/BloaterData")]
public class BloaterData : EnemyData
{
    [Header("Burst")]
    // It starts swelling when a player is this close.
    public float swellRange;
    public float swellTime;
    public float burstRadius;

    // Loudness multiplies the hearing range of enemies (gunshot = 1).
    public float burstLoudness;
}
