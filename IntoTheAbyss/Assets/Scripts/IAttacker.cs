using UnityEngine;

public interface IAttacker
{
    float AttackRange { get; }

    void TryAttack(Transform target);
}
