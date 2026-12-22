using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

// GDD 5.4 Brute: walks up and punches (EnemyMelee), or winds up and charges in a straight line.
// Running into a wall during the charge stuns it.
public class BruteAI : EnemyAI
{
    // The Animator uses these numbers (BruteAnimator), so keep the order.
    public enum ChargePhase
    {
        None,
        Windup,
        Charging,
        Stunned
    }

    // It stops this far before the edge of the NavMesh, so its body does not end up inside the wall.
    private const float WallCheckDistance = 0.5f;

    public event Action<ChargePhase> OnPhaseChanged;

    private BruteData _bruteData;
    private EnemyBrute _brute;

    private ChargePhase _phase = ChargePhase.None;
    private float _phaseTimer;
    private float _nextChargeTime;
    private Vector3 _chargeDirection;
    private float _chargedDistance;

    // Each player is hit only once per charge.
    private HashSet<PlayerInput> _chargeVictims = new HashSet<PlayerInput>();

    protected override void Awake()
    {
        base.Awake();
        _bruteData = (BruteData)_enemyData;
        _brute = GetComponent<EnemyBrute>();
    }

    protected override void UpdateChase()
    {
        switch (_phase)
        {
            case ChargePhase.Windup: UpdateWindup(); break;
            case ChargePhase.Charging: UpdateCharging(); break;
            case ChargePhase.Stunned: UpdateStunned(); break;
            default: UpdateApproach(); break;
        }
    }

    // Walks and punches like the Walker, unless it can charge.
    private void UpdateApproach()
    {
        // It stands still until the fist lands.
        if (_brute.IsPunching) return;

        ForgetLostPlayers();

        Transform target = GetClosestPlayer();

        if (target != null && CanCharge(target))
        {
            StartWindup();
            return;
        }

        base.UpdateChase();
    }

    private bool CanCharge(Transform target)
    {
        if (Time.time < _nextChargeTime) return false;

        float distance = Vector3.Distance(transform.position, target.position);

        if (distance < _bruteData.chargeMinRange || distance > _bruteData.chargeMaxRange) return false;

        // Only with a straight walkable path to the player.
        return !_agent.Raycast(target.position, out NavMeshHit hit);
    }

    private void StartWindup()
    {
        SetPhase(ChargePhase.Windup);

        _agent.isStopped = true;
        _agent.velocity = Vector3.zero;
    }

    private void UpdateWindup()
    {
        // It keeps turning to the player. The direction is fixed when the charge starts.
        Transform target = GetClosestPlayer();

        if (target != null)
        {
            FacePlayer(target);
        }

        _phaseTimer += Time.deltaTime;

        if (_phaseTimer >= _bruteData.chargeWindup)
        {
            StartCharge(target);
        }
    }

    private void StartCharge(Transform target)
    {
        _chargeDirection = transform.forward;

        if (target != null)
        {
            _chargeDirection = target.position - transform.position;
        }

        _chargeDirection.y = 0f;
        _chargeDirection.Normalize();

        transform.rotation = Quaternion.LookRotation(_chargeDirection);

        SetPhase(ChargePhase.Charging);
        _chargedDistance = 0f;
        _chargeVictims.Clear();
    }

    private void UpdateCharging()
    {
        float step = _bruteData.chargeSpeed * Time.deltaTime;

        // Walls are where the NavMesh ends.
        Vector3 ahead = transform.position + _chargeDirection * (step + WallCheckDistance);

        if (_agent.Raycast(ahead, out NavMeshHit hit))
        {
            SetPhase(ChargePhase.Stunned);
            return;
        }

        _agent.Move(_chargeDirection * step);
        _chargedDistance += step;

        HitPlayers();

        if (_chargedDistance >= _bruteData.chargeDistance)
        {
            EndCharge();
        }
    }

    private void HitPlayers()
    {
        Collider[] hits = Physics.OverlapSphere(transform.position, _bruteData.chargeHitRadius, ~0, QueryTriggerInteraction.Ignore);

        foreach (Collider hit in hits)
        {
            PlayerInput player = hit.GetComponentInParent<PlayerInput>();

            if (player == null) continue;

            // Add returns false for a player this charge already hit.
            if (_chargeVictims.Add(player))
            {
                player.TakeDamage(_bruteData.chargeDamage);
            }
        }
    }

    private void UpdateStunned()
    {
        _phaseTimer += Time.deltaTime;

        if (_phaseTimer >= _bruteData.stunTime)
        {
            EndCharge();
        }
    }

    private void EndCharge()
    {
        SetPhase(ChargePhase.None);
        _nextChargeTime = Time.time + _bruteData.chargeCooldown;
    }

    private void SetPhase(ChargePhase phase)
    {
        _phase = phase;
        _phaseTimer = 0f;

        OnPhaseChanged?.Invoke(phase);
    }
}
