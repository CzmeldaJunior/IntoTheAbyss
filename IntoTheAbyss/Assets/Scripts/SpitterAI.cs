using UnityEngine;

// GDD 5.4 Spitter: keeps its distance from the closest player and spits acid when it has a clear line.
[RequireComponent(typeof(EnemyRanged))]
public class SpitterAI : EnemyAI
{
    // How far it tries to walk each time it backs away.
    private const float RetreatStep = 4f;

    private EnemyRanged _ranged;
    private RangeEnemyData _rangeData;

    protected override void Awake()
    {
        base.Awake();
        _ranged = GetComponent<EnemyRanged>();
        _rangeData = (RangeEnemyData)_enemyData;
    }

    protected override void UpdateChase()
    {
        ForgetLostPlayers();

        Transform target = GetClosestPlayer();

        if (target == null)
        {
            EnterWander();
            return;
        }

        // It keeps facing the player, also while it backs away.
        _agent.updateRotation = false;
        FacePlayer(target);

        float distance = Vector3.Distance(transform.position, target.position);

        if (distance < _rangeData.retreatDistance)
        {
            MoveAwayFrom(target, RetreatStep);
        }
        else if (distance > _rangeData.preferredDistance || !_ranged.HasClearLine(target))
        {
            _agent.isStopped = false;
            _agent.SetDestination(target.position);
        }
        else
        {
            _agent.isStopped = true;
        }

        // Checks range, clear line and cooldown itself.
        _iAttacker.TryAttack(target);
    }

    protected override void EnterWander()
    {
        base.EnterWander();

        _agent.updateRotation = true;
        _agent.isStopped = false;
    }
}
