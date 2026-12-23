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

    [Header("Poison cloud")]
    // The gas that stays behind after the burst, as wide as the burst. It only poisons players.
    public float cloudDuration = 5f;
    public StatusEffectData poisonEffect;
    public float poisonDamagePerSecond = 4f;
    // How long a player stays poisoned after leaving the cloud.
    public float poisonDuration = 2f;
}
