using System;
using UnityEngine;
using UnityEngine.AI;

// GDD 5.4: an enemy that shoots projectiles at players it has a clear line to (Spitter).
// Its body stays on the ground for a while after it dies.
public class EnemyRanged : EnemyBase, IAttacker
{
    // Where the projectile starts.
    [SerializeField]
    private Transform _firePoint;
    [SerializeField]
    private GameObject _healthBarObject;

    private RangeEnemyData _rangeData;
    private float _nextAttackTime;
    private bool _isDead;
    private RaycastHit[] _sightHits = new RaycastHit[16];

    public event Action OnSpit;
    public event Action OnDied;

    public float AttackRange => _rangeData.attackRange;

    protected override void Awake()
    {
        base.Awake();
        _rangeData = (RangeEnemyData)_enemyData;
    }

    public void TryAttack(Transform target)
    {
        if (target == null || Time.time < _nextAttackTime) return;

        if (Vector3.Distance(transform.position, target.position) > _rangeData.attackRange) return;

        if (!HasClearLine(target)) return;

        _nextAttackTime = Time.time + _rangeData.attackCooldown;

        Vector3 direction = (GetCenter(target) - _firePoint.position).normalized;

        AcidProjectile projectile = Instantiate(_rangeData.projectilePrefab, _firePoint.position, Quaternion.LookRotation(direction));
        projectile.Launch(direction, _rangeData);

        OnSpit?.Invoke();
    }

    // Walls and other objects block the line. Enemies and players do not.
    public bool HasClearLine(Transform target)
    {
        Vector3 toTarget = GetCenter(target) - _firePoint.position;

        int count = Physics.RaycastNonAlloc(_firePoint.position, toTarget.normalized, _sightHits, toTarget.magnitude, ~0, QueryTriggerInteraction.Ignore);

        for (int i = 0; i < count; i++)
        {
            if (_sightHits[i].collider.GetComponentInParent<IDamageable>() == null)
            {
                return false;
            }
        }

        return true;
    }

    protected override void Die()
    {
        // Several hits can land in the same frame.
        if (_isDead) return;

        _isDead = true;

        // The body only lies there: it does not move, notice players, or block players and bullets.
        GetComponent<EnemyAI>().enabled = false;
        GetComponent<NavMeshAgent>().enabled = false;

        foreach (Collider bodyCollider in GetComponentsInChildren<Collider>())
        {
            bodyCollider.enabled = false;
        }

        _healthBarObject.SetActive(false);

        OnDied?.Invoke();

        Destroy(gameObject, _rangeData.corpseTime);
    }

    private Vector3 GetCenter(Transform target)
    {
        if (target.TryGetComponent<Collider>(out var targetCollider))
        {
            return targetCollider.bounds.center;
        }

        return target.position;
    }
}
