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

    protected virtual void Awake()
    {
        _maxHp = _enemyData.hp;

        _movementSpeed = _enemyData.movementSpeed;

        _attackDamage = _enemyData.attackDamage;

        _currentHp = _maxHp;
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

    protected virtual void Die()
    {
        Destroy(this.gameObject);
    }
}
