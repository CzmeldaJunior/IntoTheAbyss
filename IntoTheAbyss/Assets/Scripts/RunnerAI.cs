using UnityEngine;

// GDD 5.4 Runner: chases like the Walker, but keeps up with its target while it swipes instead of standing still.
public class RunnerAI : EnemyAI
{
    // How strongly it closes the gap to its stopping distance (1/s). Lower = it slows down earlier.
    private const float ApproachRate = 4f;
    // From this gap on it matches the target's speed.
    private const float CloseGap = 3f;
    // How fast it can change its speed there (m/s per second).
    private const float CloseAcceleration = 120f;

    private Transform _lastTarget;
    private Vector3 _lastTargetPosition;

    protected override void UpdateChase()
    {
        ForgetLostPlayers();

        Transform target = GetClosestPlayer();

        if (target == null)
        {
            _lastTarget = null;
            EnterWander();
            return;
        }

        _agent.isStopped = false;

        // Before SetDestination: right after it, the agent's path data is not ready until its next update.
        KeepUpWith(target);

        _agent.SetDestination(target.position);

        if (Vector3.Distance(transform.position, target.position) <= _enemyData.attackRange)
        {
            FacePlayer(target);

            // Checks range and cooldown itself.
            _iAttacker.TryAttack(target);
        }
    }

    // The agent brakes before a moving target and would never catch a player who walks away.
    // Close to the target, its speed follows the target's speed instead.
    private void KeepUpWith(Transform target)
    {
        Vector3 toTarget = target.position - transform.position;
        toTarget.y = 0f;

        float gap = toTarget.magnitude - _agent.stoppingDistance;
        Vector3 direction = toTarget.normalized;

        float targetSpeed = 0f;

        if (target == _lastTarget && Time.deltaTime > 0f)
        {
            // Only the part that leads away from the Runner.
            targetSpeed = Vector3.Dot(target.position - _lastTargetPosition, direction) / Time.deltaTime;
        }

        _lastTarget = target;
        _lastTargetPosition = target.position;

        // Far away, or behind a corner: the normal chase.
        if (gap > CloseGap || _agent.pathPending || _agent.remainingDistance > toTarget.magnitude + 0.5f) return;

        float wantedSpeed = Mathf.Clamp(targetSpeed + gap * ApproachRate, 0f, _agent.speed);
        float speed = Mathf.MoveTowards(_agent.velocity.magnitude, wantedSpeed, CloseAcceleration * Time.deltaTime);

        // Around other Runners and corners it follows the agent's own direction.
        if (_agent.desiredVelocity.sqrMagnitude > 0.01f)
        {
            direction = _agent.desiredVelocity.normalized;
        }

        _agent.velocity = direction * speed;
    }
}
