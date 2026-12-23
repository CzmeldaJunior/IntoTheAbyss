using UnityEngine;

// GDD 5.4: enemies that shoot projectiles (Spitter).
[CreateAssetMenu(fileName = "RangeEnemyData", menuName = "Scriptable Objects/RangeEnemyData")]
public class RangeEnemyData : EnemyData
{
    [Header("Ranged attack")]
    public AcidProjectile projectilePrefab;
    public float projectileSpeed;

    // The enemy walks closer until it is this far from the player.
    public float preferredDistance;

    // Closer than this, the enemy backs away.
    public float retreatDistance;

    // GDD 6.3: a hit also poisons the player.
    [Header("Poison")]
    public StatusEffectData poisonEffect;
    public float poisonDamagePerSecond;
    public float poisonDuration;

    [Header("Death")]
    // The body stays on the ground this long.
    public float corpseTime = 3f;
}
