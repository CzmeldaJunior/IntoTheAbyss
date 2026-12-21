using UnityEngine;

// GDD 5.4 Screamer: when it notices a player it stops, winds up and screams, which calls other enemies
// through the noise system. Then it runs away. Killing it during the windup prevents the scream.
public class ScreamerAI : EnemyAI
{
    // Placeholder warning: this part grows during the windup.
    [SerializeField]
    private Transform _windupVisual;
    [SerializeField]
    private float _windupVisualScale = 2f;

    private ScreamerData _screamerData;
    private Vector3 _visualStartScale;
    private float _windupTimer;
    private bool _hasScreamed;

    protected override void Awake()
    {
        base.Awake();
        _screamerData = (ScreamerData)_enemyData;
        _visualStartScale = _windupVisual.localScale;
    }

    protected override void EnterChase()
    {
        // A second player coming into range must not restart the windup.
        if (_state == State.Chase) return;

        base.EnterChase();

        _windupTimer = 0f;
        _hasScreamed = false;
        _agent.isStopped = true;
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

        if (_hasScreamed)
        {
            MoveAwayFrom(target, _screamerData.fleeDistance);
            return;
        }

        FacePlayer(target);

        _windupTimer += Time.deltaTime;

        float progress = Mathf.Clamp01(_windupTimer / _screamerData.screamWindup);
        _windupVisual.localScale = _visualStartScale * Mathf.Lerp(1f, _windupVisualScale, progress);

        if (_windupTimer >= _screamerData.screamWindup)
        {
            Scream();
        }
    }

    protected override void EnterWander()
    {
        base.EnterWander();

        _windupVisual.localScale = _visualStartScale;
        _agent.isStopped = false;
    }

    private void Scream()
    {
        _hasScreamed = true;
        _windupVisual.localScale = _visualStartScale;

        NoiseSystem.EmitSound(transform.position, _screamerData.screamLoudness);
    }
}
