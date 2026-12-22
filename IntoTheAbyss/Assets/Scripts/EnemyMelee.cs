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

        StartAttack(target);
    }

    // GDD 5.4: the Brute overrides this, its punch lands later than it starts.
    protected virtual void StartAttack(Transform target)
    {
        HitTarget(target);
    }

    protected void HitTarget(Transform target)
    {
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
