using System;
using UnityEngine;

// GDD 5.4 Bloater: walks up to the closest player, swells and bursts. Once it swells it always bursts.
[RequireComponent(typeof(EnemyBloater))]
public class BloaterAI : EnemyAI
{
    private EnemyBloater _bloater;
    private BloaterData _bloaterData;
    private bool _isSwelling;
    private float _swellTimer;

    public event Action OnSwellStarted;

    protected override void Awake()
    {
        base.Awake();
        _bloater = GetComponent<EnemyBloater>();
        _bloaterData = (BloaterData)_enemyData;
    }

    protected override void UpdateChase()
    {
        if (_isSwelling)
        {
            UpdateSwelling();
            return;
        }

        ForgetLostPlayers();

        Transform target = GetClosestPlayer();

        if (target == null)
        {
            EnterWander();
            return;
        }

        if (Vector3.Distance(transform.position, target.position) <= _bloaterData.swellRange)
        {
            _isSwelling = true;
            _swellTimer = 0f;
            _agent.isStopped = true;
            OnSwellStarted?.Invoke();
            return;
        }

        _agent.isStopped = false;
        _agent.SetDestination(target.position);
    }

    private void UpdateSwelling()
    {
        _swellTimer += Time.deltaTime;

        if (_swellTimer >= _bloaterData.swellTime)
        {
            _bloater.Burst();
        }
    }
}
