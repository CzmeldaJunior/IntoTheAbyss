using System.Runtime.CompilerServices;
using UnityEngine;

public class EnemyBase : MonoBehaviour, IDamageable
{
    [SerializeField]
    private EnemyData _enemyData;
    [SerializeField]
    private EnemyHealthBar _enemyHealthBar;

    private float _maxHp;
    private float _currentHp;
    private float _movementSpeed;
    private float _attackDamage;

    private void Awake()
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
