using UnityEngine;

// GDD 5.4: Brute, a slow tank that punches up close and charges from farther away.
[CreateAssetMenu(fileName = "BruteData", menuName = "Scriptable Objects/BruteData")]
public class BruteData : MeleeEnemyData
{
    [Header("Punch")]
    // The fist lands this long after the punch starts.
    public float punchHitDelay = 0.4f;

    [Header("Death")]
    // The body stays on the ground this long.
    public float corpseTime = 3f;

    [Header("Charge")]
    // It charges only when the player is between these distances.
    public float chargeMinRange;
    public float chargeMaxRange;

    public float chargeWindup;
    public float chargeSpeed;
    public float chargeDistance;
    public float chargeDamage;

    // Players this close to its centre are hit by the charge.
    public float chargeHitRadius;

    // Counted from the end of the previous charge.
    public float chargeCooldown;

    [Header("Stun after hitting a wall")]
    public float stunTime;
}
