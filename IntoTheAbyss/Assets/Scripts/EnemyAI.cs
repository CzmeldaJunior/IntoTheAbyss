using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;
using UnityEngine.AI;

public class EnemyAI : MonoBehaviour
{
    protected enum State
    {
        Wander,
        Chase,
        Investigate
    }

    [SerializeField]
    private List<PlayerInput> _detectedPlayers = new List<PlayerInput>();

    protected State _state = State.Wander;
    protected NavMeshAgent _agent;
    private EnemyBase _enemy;
    protected EnemyData _enemyData;

    protected IAttacker _iAttacker;

    private float _waitTimer = 0f;
    private SphereCollider _detectionZone;

    private void OnEnable()
    {
        NoiseSystem.OnNoise += OnNoiseHeard;
    }

    private void OnDisable()
    {
        NoiseSystem.OnNoise -= OnNoiseHeard;
    }

    protected virtual void Awake()
    {
        _agent = GetComponent<NavMeshAgent>();
        _enemy = GetComponent<EnemyBase>();
        _detectionZone = GetComponent<SphereCollider>();
        _enemyData = _enemy.EnemyData;
        _iAttacker = GetComponent<IAttacker>();
    }

    private void Start()
    {
        // The object's scale also scales the zone. Without this, a scaled-up enemy would notice players
        // beyond its loseRange and forget them at once.
        _detectionZone.radius = _enemyData.detectionRange / transform.lossyScale.x;

        PickNewDestination();
    }

    private void Update()
    {
        switch(_state)
        {
            case State.Wander: UpdateWander(); break;
            case State.Chase: UpdateChase(); break;
            case State.Investigate: UpdateInvestigate(); break;
        }
    }

    // GDD 5.2: enemy types that do not fight like the Walker override this (SpitterAI, ScreamerAI).
    protected virtual void UpdateChase()
    {
        ForgetLostPlayers();

        if (_detectedPlayers.Count == 0)
        {
            EnterWander();
            return;
        }

        Transform target = GetClosestPlayer();

        if (target == null) return;

        float attackDistance = Vector3.Distance(transform.position, target.position);

        if (attackDistance <= _enemyData.attackRange)
        {
            _agent.isStopped = true;
            FacePlayer(target);

            _iAttacker.TryAttack(target);
            return;
        }

        _agent.isStopped = false;
        _agent.SetDestination(target.position);
    }

    // GDD 5.2: players are noticed within detectionRange, but only lost beyond loseRange.
    protected void ForgetLostPlayers()
    {
        _detectedPlayers.RemoveAll(p => p == null || Vector3.Distance(transform.position, p.transform.position) > _enemyData.loseRange);
    }

    // Walks away from the target, to the nearest point on the NavMesh. Used by the Spitter and the Screamer.
    protected void MoveAwayFrom(Transform target, float distance)
    {
        Vector3 away = transform.position - target.position;
        away.y = 0f;

        Vector3 destination = transform.position + away.normalized * distance;

        if (NavMesh.SamplePosition(destination, out NavMeshHit hit, distance, NavMesh.AllAreas))
        {
            _agent.isStopped = false;
            _agent.SetDestination(hit.position);
        }
    }

    private void UpdateWander()
    {
        if (_agent.remainingDistance > _agent.stoppingDistance) return;

        _waitTimer += Time.deltaTime;

        if (_waitTimer > _enemyData.wanderCooldown)
        {
            _waitTimer = 0f;
            PickNewDestination();
        }
    }

    private void UpdateInvestigate()
    {
        if (_agent.pathPending) return;
        if (_agent.remainingDistance > _agent.stoppingDistance) return;

        _waitTimer += Time.deltaTime;

        if (_waitTimer > _enemyData.wanderCooldown)
        {
            EnterWander();
        }

    }

    private void EnterInvestigate(Vector3 position)
    {
        //Translate position parameter to Navmesh valid point
        if (NavMesh.SamplePosition(position, out NavMeshHit hit, 3f, NavMesh.AllAreas))
        {
            _agent.speed = _enemyData.movementSpeed * _enemyData.wanderMovementSpeedMultiplier;

            _state = State.Investigate;

            _agent.isStopped = false;

            _agent.SetDestination(hit.position);
        }
    }

    protected virtual void EnterChase()
    {
        _agent.speed = _enemyData.movementSpeed;

        _state = State.Chase;
    }

    protected virtual void EnterWander()
    {
        _agent.speed = _enemyData.movementSpeed * _enemyData.wanderMovementSpeedMultiplier;

        _state = State.Wander;

        _waitTimer = 0f;

        // GDD 5.2: it stood still to attack, and must walk again when that player is gone.
        _agent.isStopped = false;
    }

    private void OnNoiseHeard(Vector3 noisePosition, float loudness)
    {
        if (_state == State.Chase) return;

        float distance = Vector3.Distance(transform.position, noisePosition);

        // GDD 5.3: louder noises (explosions) are heard from farther away.
        if (distance > _enemyData.investigateRange * loudness) return;

        EnterInvestigate(noisePosition);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.TryGetComponent<PlayerInput>(out var playerInput))
        {
            // GDD 5.2: a player who left the detection radius may still be chased (loseRange), so do not add them twice.
            if (!_detectedPlayers.Contains(playerInput))
            {
                _detectedPlayers.Add(playerInput);
            }

            EnterChase();
        } 
    }

    private void PickNewDestination()
    {
        Vector3 randomPoint = transform.position + Random.insideUnitSphere * _enemyData.wanderRadius;

        if (NavMesh.SamplePosition(randomPoint, out NavMeshHit hit, _enemyData.wanderRadius, NavMesh.AllAreas))
        {
            _agent.SetDestination(hit.position);
        }
    }

    protected Transform GetClosestPlayer()
    {
        Transform best = null;

        // GDD 5.2: players between detectionRange and loseRange are still chased.
        float bestDistance = _enemyData.loseRange;

        foreach (var player in _detectedPlayers)
        {
            float distance = Vector3.Distance(transform.position, player.transform.position);

            if (distance < bestDistance)
            {
                bestDistance = distance;

                best = player.transform;
            }
        }
        return best;
    }

    protected void FacePlayer(Transform target)
    {
        Vector3 direction = target.position - transform.position;

        // Taller enemies (Brute, Screamer) must not lean towards the player.
        direction.y = 0f;

        if (direction == Vector3.zero) return;

        Quaternion look = Quaternion.LookRotation(direction);

        transform.rotation = Quaternion.Slerp(transform.rotation, look, _enemyData.rotationSpeed * Time.deltaTime);
    }

    private void OnDrawGizmosSelected()
    {
        if (_agent == null || !_agent.hasPath) return;

        Vector3[] corners = _agent.path.corners;

        Gizmos.color = Color.cyan;
        for (int i = 0; i < corners.Length - 1; i++)
        {
            Gizmos.DrawLine(corners[i], corners[i + 1]);
        }

        // mark the final destination
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(_agent.destination, 0.3f);
    }
}
