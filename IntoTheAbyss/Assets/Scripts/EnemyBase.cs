using System.Runtime.CompilerServices;
using UnityEngine;

public class EnemyBase : MonoBehaviour, IDamageable
{
    [SerializeField]
    protected EnemyData _enemyData;
    [SerializeField]
    private EnemyHealthBar _enemyHealthBar;

    protected float _maxHp;
    protected float _currentHp;
    protected float _movementSpeed;
    protected float _attackDamage;

    public float MovementSpeed => _movementSpeed;
    public float AttackDamage => _attackDamage;

    public EnemyData EnemyData => _enemyData;

    // GDD 5.5
    public bool Bleeds => _enemyData.bloodEffect != null;

    protected virtual void Awake()
    {
        _maxHp = _enemyData.hp;

        _movementSpeed = _enemyData.movementSpeed;

        _attackDamage = _enemyData.attackDamage;

        _currentHp = _maxHp;

        // GDD 7.1
        HiddenInFog.AddTo(gameObject);
    }

    public void TakeDamage(float damageToTake)
    {
        _currentHp -= damageToTake;

        _enemyHealthBar.SetHealth(_currentHp, _maxHp);

        if (_currentHp <= 0)
        {
            Die();
        }
    }

    // GDD 5.5: looks only. The direction is where the bullet was flying.
    public void ShowBulletHit(Vector3 point, Vector3 direction, float damage)
    {
        if (!Bleeds) return;

        Instantiate(_enemyData.bloodEffect, point, Quaternion.identity).SprayBullet(direction, damage);
    }

    public void ShowExplosionHit()
    {
        if (!Bleeds) return;

        Instantiate(_enemyData.bloodEffect, transform.position, Quaternion.identity).SprayExplosion();
    }

    protected virtual void Die()
    {
        Destroy(this.gameObject);
    }
}
