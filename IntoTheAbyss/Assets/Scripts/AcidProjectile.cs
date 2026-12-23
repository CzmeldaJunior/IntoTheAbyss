using UnityEngine;

// GDD 5.4: the Spitter's acid. Flies straight and slowly, so players can sidestep it.
// Damages and poisons the first player it hits, passes through enemies and ends on anything else solid.
public class AcidProjectile : MonoBehaviour
{
    [SerializeField]
    private float _radius = 0.25f;
    [SerializeField]
    private float _lifetime = 4f;

    // Looks only: the model spins around its flight direction and sheds droplets.
    [SerializeField]
    private Transform _model;
    [SerializeField]
    private ParticleSystem _droplets;

    // Degrees per second.
    [SerializeField]
    private float _spinSpeed = 900f;

    // The tail grows this long after the launch, so it does not stick through the Spitter's head.
    [SerializeField]
    private float _tailGrowTime = 0.1f;

    private Vector3 _direction;
    private RangeEnemyData _data;
    private RaycastHit[] _hits = new RaycastHit[16];
    private float _flightTime;

    public void Launch(Vector3 direction, RangeEnemyData data)
    {
        _direction = direction;
        _data = data;

        AnimateModel();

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

            ReleaseDroplets();
            Destroy(gameObject);
            return;
        }

        transform.position += _direction * step;

        _flightTime += Time.deltaTime;
        AnimateModel();
    }

    private void AnimateModel()
    {
        _model.localRotation = Quaternion.Euler(0f, 0f, _flightTime * _spinSpeed);
        _model.localScale = new Vector3(1f, 1f, Mathf.Clamp(_flightTime / _tailGrowTime, 0.1f, 1f));
    }

    // The acid is gone, but the droplets that are already in the air still fall.
    private void ReleaseDroplets()
    {
        ParticleSystem.MainModule main = _droplets.main;
        main.stopAction = ParticleSystemStopAction.Destroy;

        _droplets.transform.SetParent(null, true);
        _droplets.Stop(false, ParticleSystemStopBehavior.StopEmitting);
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
