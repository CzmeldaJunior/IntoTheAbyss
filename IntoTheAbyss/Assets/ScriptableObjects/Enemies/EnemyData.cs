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
    
    [HideInInspector]
    public float loseRange;
    public float rotationSpeed;

    private void Awake()
    {
        loseRange = detectionRange + 2f;
    }


}
