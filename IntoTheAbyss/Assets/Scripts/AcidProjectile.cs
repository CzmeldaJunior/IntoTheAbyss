using UnityEngine;

// GDD 5.4: the Spitter's acid. Flies straight and slowly, so players can sidestep it.
// Damages and poisons the first player it hits, passes through enemies and ends on anything else solid.
public class AcidProjectile : MonoBehaviour
{
    [SerializeField]
    private float _radius = 0.25f;
    [SerializeField]
    private float _lifetime = 4f;

    private Vector3 _direction;
    private RangeEnemyData _data;
    private RaycastHit[] _hits = new RaycastHit[16];

    public void Launch(Vector3 direction, RangeEnemyData data)
    {
        _direction = direction;
        _data = data;

        Destroy(gameObject, _lifetime);
    }

    private void Update()
    {
        float step = _data.projectileSpeed * Time.deltaTime;

        if (TryGetNearestHit(step, out Collider hitCollider))
        {
            PlayerInput player = hitCollider.GetComponentInParent<PlayerInput>();

            if (player != null)
            {
                HitPlayer(player);
            }

            Destroy(gameObject);
            return;
        }

        transform.position += _direction * step;
    }

    private void HitPlayer(PlayerInput player)
    {
        player.TakeDamage(_data.attackDamage);

        if (player.TryGetComponent<PlayerPoison>(out var poison))
        {
            poison.Apply(_data.poisonEffect, _data.poisonDamagePerSecond, _data.poisonDuration);
        }
    }

    private bool TryGetNearestHit(float step, out Collider nearest)
    {
        int count = Physics.SphereCastNonAlloc(transform.position, _radius, _direction, _hits, step, ~0, QueryTriggerInteraction.Ignore);

        nearest = null;
        float nearestDistance = float.MaxValue;

        for (int i = 0; i < count; i++)
        {
            if (_hits[i].distance >= nearestDistance) continue;
            if (_hits[i].collider.GetComponentInParent<EnemyBase>() != null) continue;

            nearest = _hits[i].collider;
            nearestDistance = _hits[i].distance;
        }

        return nearest != null;
    }
}
