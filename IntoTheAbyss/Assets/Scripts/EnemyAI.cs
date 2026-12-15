using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;

public class EnemyAI : MonoBehaviour
{
    private enum State
    {
        Wander,
        Chase
    }

    [SerializeField]
    private List<PlayerInput> _detectedPlayers = new List<PlayerInput>();

    private State _state = State.Wander;
    private NavMeshAgent _agent;
    private EnemyBase _enemy;
    private EnemyData _enemyData;

    private float _waitTimer = 0f;
    private SphereCollider _detectionZone;


    private void Awake()
    {
        _agent = GetComponent<NavMeshAgent>();
        _enemy = GetComponent<EnemyBase>();
        _detectionZone = GetComponent<SphereCollider>();
        _enemyData = _enemy.EnemyData;
    }

    private void Start()
    {
        _detectionZone.radius = _enemyData.detectionRange;

        PickNewDestination();
    }

    private void Update()
    {
        switch(_state)
        {
            case State.Wander: UpdateWander(); break;
            case State.Chase: UpdateChase(); break;
        }
    }

    private void UpdateChase()
    {
        _detectedPlayers.RemoveAll(p => p == null);

        if (_detectedPlayers.Count == 0)
        {
            EnterWander();
            return;
        }
    }

    private void UpdateWander()
    {
        _waitTimer += Time.deltaTime;

        if (_waitTimer > _enemyData.wanderCooldown)
        {
            _waitTimer = 0f;
            PickNewDestination();
        }


    }

    private void EnterChase()
    {
        _agent.speed = _enemyData.movementSpeed;

        _state = State.Chase;
    }

    private void EnterWander()
    {
        _agent.speed = _enemyData.movementSpeed * _enemyData.wanderMovementSpeedMultiplier;

        _state = State.Wander;

        _waitTimer = 0f;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.TryGetComponent<PlayerInput>(out var playerInput))
        {
            _detectedPlayers.Add(playerInput);
            EnterChase();
        } 
    }
    private void OnTriggerExit(Collider other)
    {
        if (other.TryGetComponent<PlayerInput>(out var playerInput))
        {
            _detectedPlayers.RemoveAll(p => p == null);
            _detectedPlayers.Remove(playerInput);

            if (_detectedPlayers.Count == 0)
            {
                EnterWander();
            }
            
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

    private Transform GetClosestPlayer()
    {
        Transform best = null;

        float bestDistance = _enemyData.detectionRange;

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

    private void FacePlayer(Transform target)
    {
        Vector3 direction = target.position - transform.position;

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
