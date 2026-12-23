using UnityEngine;

// GDD 5.5: blood that sprays from an enemy when it is hit, and leaves stains on the floor. Looks only.
public class BloodSpatter : MonoBehaviour
{
    private const float FloorSearchDistance = 5f;

    // Floors and gentle slopes only, no stains on steep surfaces.
    private const float MinFloorNormal = 0.7f;

    [SerializeField]
    private ParticleSystem _drops;
    [SerializeField]
    private BloodStain[] _stainPrefabs;

    [Header("Bullets")]
    // A stronger bullet draws more blood.
    [SerializeField]
    private float _dropsPerDamage = 0.15f;
    [SerializeField]
    private int _minBulletDrops = 6;
    [SerializeField]
    private int _maxBulletDrops = 24;
    [SerializeField]
    private float _damagePerStain = 30f;
    [SerializeField]
    private int _maxBulletStains = 4;

    // This part of the drops flies back towards the shooter.
    [SerializeField]
    private float _backShare = 0.25f;

    [Header("Explosions")]
    [SerializeField]
    private int _explosionDrops = 36;
    [SerializeField]
    private int _explosionStains = 6;
    [SerializeField]
    private float _explosionStainRadius = 1.3f;

    // The drops shrink to nothing before this.
    [SerializeField]
    private float _lifetime = 2f;

    private readonly RaycastHit[] _hits = new RaycastHit[16];

    // This object stands on the spot that was hit.
    public void SprayBullet(Vector3 direction, float damage)
    {
        // Emit with a velocity does nothing on a particle system that is not playing.
        _drops.Play();

        Vector3 forward = Vector3.ProjectOnPlane(direction, Vector3.up).normalized;
        Vector3 side = Vector3.Cross(Vector3.up, forward);

        int drops = Mathf.Clamp(_minBulletDrops + Mathf.RoundToInt(damage * _dropsPerDamage), _minBulletDrops, _maxBulletDrops);

        for (int i = 0; i < drops; i++)
        {
            Vector3 velocity;

            if (Random.value < _backShare)
            {
                velocity = -forward * Random.Range(1.2f, 3f);
            }
            else
            {
                velocity = forward * Random.Range(2.2f, 6.2f);
            }

            velocity += side * Random.Range(-1.8f, 1.8f) + Vector3.up * Random.Range(-0.5f, 2.2f);

            EmitDrop(velocity);
        }

        int stains = Mathf.Clamp(Mathf.CeilToInt(damage / _damagePerStain), 1, _maxBulletStains);

        for (int i = 0; i < stains; i++)
        {
            SpawnStain(forward * Random.Range(0.2f, 1.8f) + side * Random.Range(-0.5f, 0.5f));
        }

        Destroy(gameObject, _lifetime);
    }

    // This object stands in the middle of the enemy's body.
    public void SprayExplosion()
    {
        _drops.Play();

        for (int i = 0; i < _explosionDrops; i++)
        {
            Vector2 circle = Random.insideUnitCircle * 5f;

            EmitDrop(new Vector3(circle.x, Random.Range(0.5f, 4f), circle.y));
        }

        for (int i = 0; i < _explosionStains; i++)
        {
            Vector2 circle = Random.insideUnitCircle * _explosionStainRadius;

            SpawnStain(new Vector3(circle.x, 0f, circle.y));
        }

        Destroy(gameObject, _lifetime);
    }

    // Size and lifetime of the drops are set in the particle system.
    private void EmitDrop(Vector3 velocity)
    {
        ParticleSystem.EmitParams emitParams = new ParticleSystem.EmitParams();
        emitParams.velocity = velocity;

        _drops.Emit(emitParams, 1);
    }

    private void SpawnStain(Vector3 offset)
    {
        Vector3 start = transform.position;
        float distance = offset.magnitude;

        // Blood does not land behind a wall.
        if (TryGetSolidHit(start, offset.normalized, distance, out RaycastHit wall))
        {
            distance = wall.distance * 0.8f;
        }

        Vector3 above = start + offset.normalized * distance;

        if (!TryGetSolidHit(above, Vector3.down, FloorSearchDistance, out RaycastHit floor)) return;
        if (floor.normal.y < MinFloorNormal) return;

        BloodStain prefab = _stainPrefabs[Random.Range(0, _stainPrefabs.Length)];
        Quaternion rotation = Quaternion.FromToRotation(Vector3.up, floor.normal) * Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);

        // Slightly different heights, so overlapping stains do not flicker.
        Instantiate(prefab, floor.point + floor.normal * Random.Range(0.005f, 0.02f), rotation);
    }

    // The nearest thing that is not an enemy or a player.
    private bool TryGetSolidHit(Vector3 origin, Vector3 direction, float distance, out RaycastHit nearest)
    {
        int count = Physics.RaycastNonAlloc(origin, direction, _hits, distance, ~0, QueryTriggerInteraction.Ignore);

        nearest = default;
        bool found = false;

        for (int i = 0; i < count; i++)
        {
            if (found && _hits[i].distance >= nearest.distance) continue;
            if (_hits[i].collider.GetComponentInParent<IDamageable>() != null) continue;

            nearest = _hits[i];
            found = true;
        }

        return found;
    }
}
