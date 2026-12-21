using UnityEngine;

// GDD 5.4 Bloater: walks up to the closest player, swells and bursts. Once it swells it always bursts.
[RequireComponent(typeof(EnemyBloater))]
public class BloaterAI : EnemyAI
{
    // Placeholder warning: this part grows while it swells.
    [SerializeField]
    private Transform _swellVisual;
    [SerializeField]
    private float _swellVisualScale = 1.4f;

    private EnemyBloater _bloater;
    private BloaterData _bloaterData;
    private Vector3 _visualStartScale;
    private bool _isSwelling;
    private float _swellTimer;

    protected override void Awake()
    {
        base.Awake();
        _bloater = GetComponent<EnemyBloater>();
        _bloaterData = (BloaterData)_enemyData;
        _visualStartScale = _swellVisual.localScale;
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
            return;
        }

        _agent.isStopped = false;
        _agent.SetDestination(target.position);
    }

    private void UpdateSwelling()
    {
        _swellTimer += Time.deltaTime;

        float progress = Mathf.Clamp01(_swellTimer / _bloaterData.swellTime);
        _swellVisual.localScale = _visualStartScale * Mathf.Lerp(1f, _swellVisualScale, progress);

        if (_swellTimer >= _bloaterData.swellTime)
        {
            _bloater.Burst();
        }
    }
}
