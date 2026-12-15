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
        _waitTimer += Time.deltaTime;

        if (_waitTimer > _enemyData.wanderCooldown)
        {
            _waitTimer = 0f;
            PickNewDestination();
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        Debug.Log(other.gameObject.name);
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
