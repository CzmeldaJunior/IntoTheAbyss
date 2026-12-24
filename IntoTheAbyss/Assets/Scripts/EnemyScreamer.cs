using System;
using UnityEngine;
using UnityEngine.AI;

// GDD 5.4 Screamer: its body stays on the ground for a while after it dies.
public class EnemyScreamer : EnemyBase
{
    [SerializeField]
    private GameObject _healthBarObject;

    private ScreamerData _screamerData;
    private bool _isDead;

    public event Action OnDied;

    protected override void Awake()
    {
        base.Awake();
        _screamerData = (ScreamerData)_enemyData;
    }

    protected override void Die()
    {
        // Several hits can land in the same frame.
        if (_isDead) return;

        _isDead = true;

        // The body only lies there: it does not scream, move, or block players and bullets.
        GetComponent<ScreamerAI>().enabled = false;
        GetComponent<NavMeshAgent>().enabled = false;

        foreach (Collider bodyCollider in GetComponentsInChildren<Collider>())
        {
            bodyCollider.enabled = false;
        }

        _healthBarObject.SetActive(false);

        OnDied?.Invoke();

        Destroy(gameObject, _screamerData.corpseTime);
    }
}
