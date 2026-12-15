using System.Collections.Generic;
using Unity.XR.Oculus.Input;
using UnityEngine;
using UnityEngine.AI;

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
        _agent.speed = _enemyData.movementSpeed * _enemyData.wanderMovementSpeedMultiplier;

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

    private void OnTriggerEnter(Collider other)
    {
        Debug.Log(other.gameObject.name + "Enter detection");

        if (other.TryGetComponent<PlayerInput>(out var playerInput))
        {
            _detectedPlayers.Add(playerInput);
            PlayerDetected();
        } 
    }
    private void OnTriggerExit(Collider other)
    {
        Debug.Log(other.gameObject.name + "Lost detection");

        if (other.TryGetComponent<PlayerInput>(out var playerInput))
        {
            _detectedPlayers.Remove(playerInput);
            PlayerLost();
        }
    }

    private void PlayerDetected()
    {
        _state = State.Chase;
    }

    private void PlayerLost()
    {
        _state = State.Wander;
    }

    private void PickNewDestination()
    {
        Vector3 randomPoint = transform.position + Random.insideUnitSphere * _enemyData.wanderRadius;

        if (NavMesh.SamplePosition(randomPoint, out NavMeshHit hit, _enemyData.wanderRadius, NavMesh.AllAreas))
        {
            _agent.SetDestination(hit.position);
        }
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
