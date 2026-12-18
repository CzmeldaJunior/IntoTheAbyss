using System.Collections.Generic;
using UnityEngine;

// GDD 4.7 Throwables: press Throw to start aiming the throwable selected in the quick-use
// slot (GDD 4.8); the arc is shown. Hold Fire to charge (longer = farther), release Fire to throw.
// Press Throw again to cancel (nothing is used up).
// The throw goes where the player is facing (mouse or right stick).
public class ThrowController : MonoBehaviour
{
    private const float LaunchAngle = 45f;
    private const float ArcTimeStep = 0.05f;
    private const int ArcMaxPoints = 80;
    private const float PlaceholderSize = 0.25f;

    [SerializeField]
    private QuickUseSlots _quickUseSlots;
    [SerializeField]
    private ConsumableUser _consumableUser;

    // Optional. Where throwables leave the player; without it, a point in front of the chest.
    [SerializeField]
    private Transform _throwOrigin;
    [SerializeField]
    private Vector3 _fallbackOriginOffset = new Vector3(0f, 1.2f, 0.6f);

    // Optional. Without it a thin line is created at runtime.
    [SerializeField]
    private LineRenderer _arcLine;
    [SerializeField]
    private float _arcWidth = 0.05f;

    private bool _isAiming;
    private bool _isCharging;
    private float _chargeStartTime;
    private ThrowableData _aimedThrowable;

    private List<Vector3> _arcPoints = new List<Vector3>();

    public bool IsAiming
    {
        get { return _isAiming; }
    }

    private void Awake()
    {
        if (_arcLine == null)
        {
            CreateArcLine();
        }

        _arcLine.enabled = false;
    }

    private void OnDisable()
    {
        CancelAim();
    }

    // Throw button: start aiming, or cancel if already aiming.
    public void ToggleAim()
    {
        if (_isAiming)
        {
            CancelAim();
        }
        else
        {
            StartAim();
        }
    }

    public void StartAim()
    {
        if (_isAiming) return;

        if (_consumableUser != null && _consumableUser.IsUsing) return;

        ThrowableData throwable = _quickUseSlots.selectedThrowable as ThrowableData;

        if (throwable == null) return;

        _aimedThrowable = throwable;
        _isCharging = false;
        _isAiming = true;
        _arcLine.enabled = true;
    }

    // Fire pressed while aiming: start charging.
    public void StartCharge()
    {
        if (!_isAiming) return;

        // An analog trigger (RT) sends 'started' again while being released;
        // that must not restart a charge that is already running.
        if (_isCharging) return;

        _isCharging = true;
        _chargeStartTime = Time.time;
    }

    // Fire released while charging: throw.
    public void ReleaseThrow()
    {
        if (!_isAiming || !_isCharging) return;

        Vector3 velocity = GetLaunchVelocity();
        ThrowableData throwable = _aimedThrowable;

        CancelAim();

        if (!_quickUseSlots.ConsumeOne(throwable)) return;

        SpawnProjectile(throwable, velocity);
    }

    public void CancelAim()
    {
        _isAiming = false;
        _isCharging = false;
        _aimedThrowable = null;

        if (_arcLine != null)
        {
            _arcLine.enabled = false;
        }
    }

    private void Update()
    {
        if (!_isAiming) return;

        DrawArc(GetLaunchVelocity());
    }

    private Vector3 GetOrigin()
    {
        if (_throwOrigin != null)
        {
            return _throwOrigin.position;
        }

        return transform.TransformPoint(_fallbackOriginOffset);
    }

    private float GetThrowDistance()
    {
        // Not charging yet: the arc shows the shortest throw.
        float charge = 0f;

        if (_isCharging)
        {
            if (_aimedThrowable.chargeTime > 0f)
            {
                charge = Mathf.Clamp01((Time.time - _chargeStartTime) / _aimedThrowable.chargeTime);
            }
            else
            {
                charge = 1f;
            }
        }

        return Mathf.Lerp(_aimedThrowable.minThrowDistance, _aimedThrowable.maxThrowDistance, charge);
    }

    // Speed for a 45 degree throw to land roughly 'distance' away on flat ground.
    private Vector3 GetLaunchVelocity()
    {
        float distance = GetThrowDistance();
        float speed = Mathf.Sqrt(distance * Mathf.Abs(Physics.gravity.y));

        Vector3 forward = transform.forward;
        forward.y = 0f;
        forward.Normalize();

        Vector3 direction = Quaternion.AngleAxis(-LaunchAngle, transform.right) * forward;

        return direction.normalized * speed;
    }

    private void DrawArc(Vector3 velocity)
    {
        _arcPoints.Clear();

        Vector3 position = GetOrigin();
        _arcPoints.Add(position);

        for (int i = 0; i < ArcMaxPoints; i++)
        {
            Vector3 next = position + velocity * ArcTimeStep;
            velocity += Physics.gravity * ArcTimeStep;

            // Stop the arc where it hits the ground or a wall.
            if (Physics.Linecast(position, next, out RaycastHit hit, ~0, QueryTriggerInteraction.Ignore))
            {
                _arcPoints.Add(hit.point);
                break;
            }

            _arcPoints.Add(next);
            position = next;
        }

        _arcLine.positionCount = _arcPoints.Count;
        _arcLine.SetPositions(_arcPoints.ToArray());
    }

    private void SpawnProjectile(ThrowableData throwable, Vector3 velocity)
    {
        GameObject projectile;

        if (throwable.projectilePrefab != null)
        {
            projectile = Instantiate(throwable.projectilePrefab, GetOrigin(), Quaternion.identity);
        }
        else
        {
            projectile = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            projectile.transform.position = GetOrigin();
            projectile.transform.localScale = Vector3.one * PlaceholderSize;
        }

        projectile.name = throwable.itemName;

        if (projectile.GetComponent<Rigidbody>() == null)
        {
            projectile.AddComponent<Rigidbody>();
        }

        IgnoreThrowerCollision(projectile);

        Throwable thrown = projectile.GetComponent<Throwable>();

        if (thrown == null)
        {
            thrown = projectile.AddComponent<Throwable>();
        }

        // Tumble end over end in the throw direction (axis = player's right).
        thrown.Launch(throwable, velocity, transform.right);
    }

    // The projectile must not bounce off the player who threw it.
    private void IgnoreThrowerCollision(GameObject projectile)
    {
        Collider[] projectileColliders = projectile.GetComponentsInChildren<Collider>();
        Collider[] throwerColliders = transform.root.GetComponentsInChildren<Collider>();

        foreach (Collider projectileCollider in projectileColliders)
        {
            foreach (Collider throwerCollider in throwerColliders)
            {
                Physics.IgnoreCollision(projectileCollider, throwerCollider);
            }
        }
    }

    private void CreateArcLine()
    {
        GameObject arcObject = new GameObject("ThrowArc");
        arcObject.transform.SetParent(transform, false);

        _arcLine = arcObject.AddComponent<LineRenderer>();
        _arcLine.useWorldSpace = true;
        _arcLine.startWidth = _arcWidth;
        _arcLine.endWidth = _arcWidth;
        _arcLine.material = new Material(Shader.Find("Sprites/Default"));
        _arcLine.startColor = Color.white;
        _arcLine.endColor = Color.white;
    }
}
