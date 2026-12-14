using UnityEngine;

[CreateAssetMenu(fileName = "MeleeEnemyData", menuName = "Scriptable Objects/MeleeEnemyData")]
public class MeleeEnemyData : EnemyData
{
    public float attackRange;

    public float attackCooldown;
}
