using System;
using System.Collections;
using UnityEngine;
using UnityEngine.AI;

// GDD 5.4 Brute: its punch lands a moment after it starts, and its body stays on the ground for a while.
public class EnemyBrute : EnemyMelee
{
    [SerializeField]
    private GameObject _healthBarObject;

    private BruteData _bruteData;
    private bool _isDead;

    // True from the start of the punch until the fist lands.
    public bool IsPunching { get; private set; }

    public event Action OnPunch;
    public event Action OnDied;

    protected override void Awake()
    {
        base.Awake();
        _bruteData = (BruteData)_enemyData;
    }

    protected override void StartAttack(Transform target)
    {
        StartCoroutine(PunchRoutine(target));
    }

    private IEnumerator PunchRoutine(Transform target)
    {
        IsPunching = true;
        OnPunch?.Invoke();

        yield return new WaitForSeconds(_bruteData.punchHitDelay);

        IsPunching = false;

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
        GetComponent<BruteAI>().enabled = false;
        GetComponent<NavMeshAgent>().enabled = false;

        foreach (Collider bodyCollider in GetComponentsInChildren<Collider>())
        {
            bodyCollider.enabled = false;
        }

        _healthBarObject.SetActive(false);

        OnDied?.Invoke();

        Destroy(gameObject, _bruteData.corpseTime);
    }
}
