using System;
using UnityEngine;

// GDD 5.4 Screamer: when it notices a player it stops, winds up and screams, which calls other enemies
// through the noise system. Then it runs away. Killing it during the windup prevents the scream.
public class ScreamerAI : EnemyAI
{
    // The Animator uses these numbers (ScreamerAnimator), so keep the order.
    public enum ScreamPhase
    {
        None,
        Windup,
        Screaming
    }

    public event Action<ScreamPhase> OnPhaseChanged;

    private ScreamerData _screamerData;
    private ScreamPhase _phase = ScreamPhase.None;
    private float _phaseTimer;
    private bool _hasScreamed;

    protected override void Awake()
    {
        base.Awake();
        _screamerData = (ScreamerData)_enemyData;
    }

    protected override void EnterChase()
    {
        // A second player coming into range must not restart the windup.
        if (_state == State.Chase) return;

        base.EnterChase();

        _hasScreamed = false;
        _agent.isStopped = true;
        SetPhase(ScreamPhase.Windup);
    }

    protected override void UpdateChase()
    {
        // The scream always finishes, even when the player is already gone.
        if (_phase == ScreamPhase.Screaming)
        {
            UpdateScreaming();
            return;
        }

        ForgetLostPlayers();

        Transform target = GetClosestPlayer();

        if (target == null)
        {
            EnterWander();
            return;
        }

        if (_hasScreamed)
        {
            MoveAwayFrom(target, _screamerData.fleeDistance);
            return;
        }

        FacePlayer(target);

        _phaseTimer += Time.deltaTime;

        if (_phaseTimer >= _screamerData.screamWindup)
        {
            Scream();
        }
    }

    protected override void EnterWander()
    {
        base.EnterWander();

        SetPhase(ScreamPhase.None);
    }

    // The noise goes out right at the start, so killing it later does not stop the call.
    private void Scream()
    {
        _hasScreamed = true;
        SetPhase(ScreamPhase.Screaming);

        NoiseSystem.EmitSound(transform.position, _screamerData.screamLoudness);
    }

    private void UpdateScreaming()
    {
        _phaseTimer += Time.deltaTime;

        if (_phaseTimer >= _screamerData.screamDuration)
        {
            SetPhase(ScreamPhase.None);
        }
    }

    private void SetPhase(ScreamPhase phase)
    {
        _phase = phase;
        _phaseTimer = 0f;

        OnPhaseChanged?.Invoke(phase);
    }
}
