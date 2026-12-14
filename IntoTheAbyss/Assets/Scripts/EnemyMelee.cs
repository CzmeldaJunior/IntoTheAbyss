using UnityEngine;

public class EnemyMelee : EnemyBase, IAttacker
{
    protected MeleeEnemyData _meleeData;

    private float _nextAttackTime;

    public float AttackRange => _meleeData.attackRange;

    protected override void Awake()
    {
        base.Awake();
        _meleeData = (MeleeEnemyData)_enemyData;
    }

    public void TryAttack(Transform target)
    {
        if (target == null || Time.time < _nextAttackTime) return;

        if (Vector3.Distance(transform.position, target.position) > _meleeData.attackRange) return;

        _nextAttackTime = Time.time + _meleeData.attackCooldown;

        if (target.TryGetComponent<IDamageable>(out var damageable))
        {
            OnHit(damageable);
        }
    }

    //Subtypes of enemies will overwrite
    public virtual void OnHit(IDamageable target)
    {
        target.TakeDamage(_attackDamage);
    }
}
