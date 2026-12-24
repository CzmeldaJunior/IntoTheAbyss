using UnityEngine;

// GDD 5.4: Runner, a fast enemy that slashes with its claws.
[CreateAssetMenu(fileName = "RunnerData", menuName = "Scriptable Objects/RunnerData")]
public class RunnerData : MeleeEnemyData
{
    [Header("Claw attack")]
    // The claw lands this long after the swipe starts.
    public float attackHitDelay = 0.2f;

    [Header("Death")]
    // The body stays on the ground this long.
    public float corpseTime = 3f;
}
