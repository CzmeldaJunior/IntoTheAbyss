using UnityEngine;

[CreateAssetMenu(fileName = "EnemyData", menuName = "Scriptable Objects/EnemyData")]
public class EnemyData : ScriptableObject
{
    public string enemyName;
    public float hp;
    public float movementSpeed;
    public float wanderMovementSpeedMultiplier;
    public float wanderRadius;
    public float wanderCooldown;
    public float attackDamage;
    public float attackRange;
    public float attackCooldown;
    public float detectionRange;
    public float investigateRange;

    // GDD 5.2: a chasing enemy gives up only when every player is farther than this (a bit more than detectionRange).
    public float loseRange;
    public float rotationSpeed;

    // GDD 5.5: sprays when it is hit. Empty = no blood.
    public BloodSpatter bloodEffect;

}
