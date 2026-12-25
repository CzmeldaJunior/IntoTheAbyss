using System.Collections.Generic;
using Unity.Collections;
using Unity.Jobs;
using UnityEngine;

// GDD 7.1: the sight of one player. Casts rays all around and remembers how far away the wall is in each direction.
// FogOfWarManager updates it and gives the distances to the shader.
public class PlayerVision : MonoBehaviour
{
    private const float NoWall = 10000f;

    // Every player in the game.
    private static readonly List<PlayerVision> _players = new List<PlayerVision>();

    private NativeArray<RaycastCommand> _commands;
    private NativeArray<RaycastHit> _hits;
    private float[] _wallDistances = new float[0];

    private Vector3 _position;
    private Vector3 _forward;
    private float _coneAngle;

    // GDD 3.7: a flashlight on the weapon in hand makes the cone wider.
    private WeaponController _weaponController;

    public static IReadOnlyList<PlayerVision> Players => _players;

    public Vector3 Position => _position;
    public Vector3 Forward => _forward;
    // Full angle of this player's cone in degrees.
    public float ConeAngle => _coneAngle;
    public float[] WallDistances => _wallDistances;

    private void Awake()
    {
        _weaponController = GetComponentInChildren<WeaponController>();
    }

    private void OnEnable()
    {
        _players.Add(this);
    }

    private void OnDisable()
    {
        _players.Remove(this);
        DisposeRays();
    }

    private void DisposeRays()
    {
        if (_commands.IsCreated) _commands.Dispose();
        if (_hits.IsCreated) _hits.Dispose();
    }

    private float GetConeAngle(FogOfWarData data)
    {
        if (_weaponController == null || _weaponController.currentWeapon == null) return data.coneAngle;

        // Never narrower than without a flashlight.
        return Mathf.Max(data.coneAngle, _weaponController.currentWeapon.FlashlightConeAngle);
    }

    public void UpdateSight(FogOfWarData data)
    {
        int count = data.rayCount;

        if (!_commands.IsCreated || _commands.Length != count)
        {
            DisposeRays();

            _commands = new NativeArray<RaycastCommand>(count, Allocator.Persistent);
            _hits = new NativeArray<RaycastHit>(count, Allocator.Persistent);
            _wallDistances = new float[count];
        }

        _position = transform.position;

        _forward = transform.forward;
        _forward.y = 0f;
        _forward.Normalize();

        _coneAngle = GetConeAngle(data);

        QueryParameters query = new QueryParameters(data.wallMask, false, QueryTriggerInteraction.Ignore, false);
        float farRange = data.coneRange;
        float nearRange = data.nearRange + data.nearRangeSoftness;

        // One degree more than the cone, so the rays right next to its edge are long enough too.
        float minConeDot = Mathf.Cos(Mathf.Min(_coneAngle * 0.5f + 1f, 180f) * Mathf.Deg2Rad);

        for (int i = 0; i < count; i++)
        {
            float angle = i * 2f * Mathf.PI / count;
            Vector3 direction = new Vector3(Mathf.Sin(angle), 0f, Mathf.Cos(angle));

            float range = nearRange;

            if (Vector3.Dot(direction, _forward) >= minConeDot)
            {
                range = Mathf.Max(nearRange, farRange);
            }

            _commands[i] = new RaycastCommand(_position, direction, query, range);
        }

        RaycastCommand.ScheduleBatch(_commands, _hits, 64, 1).Complete();

        for (int i = 0; i < count; i++)
        {
            RaycastHit hit = _hits[i];

            if (hit.collider == null)
            {
                _wallDistances[i] = NoWall;
            }
            else
            {
                _wallDistances[i] = hit.distance;
            }
        }
    }

    // Is this point inside the player's sight? The shape must match GetSight in FogOfWar.shader.
    public bool CanSee(Vector3 point, FogOfWarData data)
    {
        if (_wallDistances.Length == 0) return false;

        Vector3 offset = point - _position;
        offset.y = 0f;

        float distance = offset.magnitude;

        if (distance < 0.01f) return true;

        bool isNear = distance < data.nearRange + data.nearRangeSoftness;
        bool isInCone = distance < data.coneRange && Vector3.Angle(_forward, offset) < _coneAngle * 0.5f;

        if (!isNear && !isInCone) return false;

        float turn = Mathf.Repeat(Mathf.Atan2(offset.x, offset.z) / (2f * Mathf.PI), 1f);
        int ray = Mathf.RoundToInt(turn * _wallDistances.Length) % _wallDistances.Length;

        return distance <= _wallDistances[ray];
    }
}
