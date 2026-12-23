using System;
using System.Collections;
using UnityEngine;
using UnityEngine.AI;

// GDD 5.4 Runner: its claw lands a moment after the swipe starts, and its body stays on the ground for a while.
public class EnemyRunner : EnemyMelee
{
    [SerializeField]
    private GameObject _healthBarObject;

    private RunnerData _runnerData;
    private bool _isDead;

    public event Action OnAttack;
    public event Action OnDied;

    protected override void Awake()
    {
        base.Awake();
        _runnerData = (RunnerData)_enemyData;
    }

    protected override void StartAttack(Transform target)
    {
        StartCoroutine(AttackRoutine(target));
    }

    // It keeps chasing during the swipe.
    private IEnumerator AttackRoutine(Transform target)
    {
        OnAttack?.Invoke();

        yield return new WaitForSeconds(_runnerData.attackHitDelay);

        // A player who got out of reach in time is not hit.
        if (target != null && Vector3.Distance(transform.position, target.position) <= AttackRange)
        {
            HitTarget(target);
        }
    }

    protected override void Die()
    {
        // Several hits can land in the same frame.
        if (_isDead) return;

        _isDead = true;

        StopAllCoroutines();

        // The body only lies there: it does not move, notice players, or block players and bullets.
        GetComponent<EnemyAI>().enabled = false;
        GetComponent<NavMeshAgent>().enabled = false;

        foreach (Collider bodyCollider in GetComponentsInChildren<Collider>())
        {
            bodyCollider.enabled = false;
        }

        _healthBarObject.SetActive(false);

        OnDied?.Invoke();

        Destroy(gameObject, _runnerData.corpseTime);
    }
}
