using System;
using System.Collections.Generic;
using UnityEngine;

// GDD 4.7 Throwables: press Throw to start aiming the throwable selected in the quick-use
// slot (GDD 4.8). The mouse or right stick moves the landing point (PlayerInput), the arc and
// the impact marker show where it lands. Press Fire to throw.
// Press Throw again to cancel (nothing is used up).
public class ThrowController : MonoBehaviour
{
    private const float ArcTimeStep = 0.05f;
    private const int ArcMaxPoints = 80;
    private const float PlaceholderSize = 0.25f;

    // Marker size for throwables without an effect radius (noise-maker).
    private const float DefaultMarkerRadius = 0.5f;

    // How far above and below a point the ground is searched.
    private const float GroundSearchUp = 2f;
    private const float GroundSearchDown = 10f;

    private static readonly Color ArcColor = new Color(0.4f, 1f, 0.3f);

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

    // Gamepad: how fast the right stick moves the landing point (metres per second).
    [SerializeField]
    private float _stickAimSpeed = 12f;

    private bool _isAiming;
    private ThrowableData _aimedThrowable;

    // Where the throwable should land (world position on the ground).
    private Vector3 _landingPoint;

    private ImpactMarker _impactMarker;
    private CharacterController _characterController;
    private int _groundMask;
    private RaycastHit[] _arcHits = new RaycastHit[16];

    private List<Vector3> _arcPoints = new List<Vector3>();

    // GDD 2.8: a throwable has just left the hand.
    public event Action OnThrown;

    public bool IsAiming
    {
        get { return _isAiming; }
    }

    public Vector3 LandingPoint
    {
        get { return _landingPoint; }
    }

    private void Awake()
    {
        _characterController = GetComponent<CharacterController>();
        _groundMask = LayerMask.GetMask("Ground");
        _impactMarker = ImpactMarker.Create();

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

    private void OnDestroy()
    {
        if (_impactMarker != null)
        {
            Destroy(_impactMarker.gameObject);
        }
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
        _isAiming = true;
        _arcLine.enabled = true;

        // Start in front of the player, halfway between the shortest and longest throw.
        float startDistance = (throwable.minThrowDistance + throwable.maxThrowDistance) * 0.5f;
        _landingPoint = GetFeetPosition() + GetFlatForward() * startDistance;
        KeepLandingPointValid();
    }

    // Mouse: the landing point follows the cursor.
    public void SetLandingPoint(Vector3 point)
    {
        if (!_isAiming) return;

        _landingPoint = point;
        KeepLandingPointValid();
    }

    // Gamepad: the right stick moves the landing point; it stays where it is when released.
    public void MoveLandingPoint(Vector2 stick)
    {
        if (!_isAiming) return;

        _landingPoint += new Vector3(stick.x, 0f, stick.y) * _stickAimSpeed * Time.deltaTime;
        KeepLandingPointValid();
    }

    // Fire pressed while aiming: throw.
    public void Throw()
    {
        if (!_isAiming) return;

        Vector3 velocity = GetLaunchVelocity();
        ThrowableData throwable = _aimedThrowable;

        CancelAim();

        if (!_quickUseSlots.ConsumeOne(throwable)) return;

        SpawnProjectile(throwable, velocity);

        OnThrown?.Invoke();
    }

    public void CancelAim()
    {
        _isAiming = false;
        _aimedThrowable = null;

        if (_arcLine != null)
        {
            _arcLine.enabled = false;
        }

        if (_impactMarker != null)
        {
            _impactMarker.Hide();
        }
    }

    // After PlayerInput has moved the player and the landing point.
    private void LateUpdate()
    {
        if (!_isAiming) return;

        KeepLandingPointValid();

        DrawArc(GetLaunchVelocity());
    }

    // Keeps the landing point within throwing range of the player and on the ground.
    private void KeepLandingPointValid()
    {
        Vector3 feet = GetFeetPosition();
        Vector3 offset = _landingPoint - feet;
        offset.y = 0f;

        float distance = offset.magnitude;
        Vector3 direction;

        if (distance > 0.01f)
        {
            direction = offset / distance;
        }
        else
        {
            direction = GetFlatForward();
        }

        distance = Mathf.Clamp(distance, _aimedThrowable.minThrowDistance, _aimedThrowable.maxThrowDistance);

        Vector3 point = feet + direction * distance;
        point.y = Mathf.Max(_landingPoint.y, feet.y);

        if (TryFindGround(point, out Vector3 ground))
        {
            _landingPoint = ground;
        }
        else
        {
            point.y = feet.y;
            _landingPoint = point;
        }
    }

    private bool TryFindGround(Vector3 point, out Vector3 ground)
    {
        Vector3 start = point + Vector3.up * GroundSearchUp;

        if (Physics.Raycast(start, Vector3.down, out RaycastHit hit, GroundSearchUp + GroundSearchDown, _groundMask, QueryTriggerInteraction.Ignore))
        {
            ground = hit.point;
            return true;
        }

        ground = point;
        return false;
    }

    private Vector3 GetFeetPosition()
    {
        Vector3 feet = transform.position;
        feet.y = _characterController.bounds.min.y;

        return feet;
    }

    private Vector3 GetFlatForward()
    {
        Vector3 forward = transform.forward;
        forward.y = 0f;

        return forward.normalized;
    }

    private Vector3 GetOrigin()
    {
        if (_throwOrigin != null)
        {
            return _throwOrigin.position;
        }

        return transform.TransformPoint(_fallbackOriginOffset);
    }

    // Velocity that lands exactly on the landing point: a 45 degree throw,
    // steeper if the landing point is higher than the origin.
    private Vector3 GetLaunchVelocity()
    {
        Vector3 toTarget = _landingPoint - GetOrigin();
        float rise = toTarget.y;
        toTarget.y = 0f;

        float distance = Mathf.Max(toTarget.magnitude, 0.1f);
        Vector3 direction = toTarget.normalized;

        // Tangent of the launch angle (1 = 45 degrees).
        float slope = 1f + Mathf.Max(0f, rise) / distance;

        float gravity = Mathf.Abs(Physics.gravity.y);
        float horizontalSpeed = distance * Mathf.Sqrt(gravity / (2f * (distance * slope - rise)));

        return direction * horizontalSpeed + Vector3.up * horizontalSpeed * slope;
    }

    private void DrawArc(Vector3 velocity)
    {
        _arcPoints.Clear();

        Vector3 origin = GetOrigin();
        Vector3 position = origin;
        Vector3 impactPoint = _landingPoint;
        _arcPoints.Add(position);

        for (int i = 1; i <= ArcMaxPoints; i++)
        {
            float time = i * ArcTimeStep;
            Vector3 next = origin + velocity * time + Physics.gravity * (0.5f * time * time);

            // Stop the arc where it hits the ground, a wall or somebody.
            if (TryHitArc(position, next, out RaycastHit hit))
            {
                _arcPoints.Add(hit.point);
                impactPoint = GetMarkerPoint(hit);
                break;
            }

            _arcPoints.Add(next);
            position = next;
        }

        _arcLine.positionCount = _arcPoints.Count;
        _arcLine.SetPositions(_arcPoints.ToArray());

        float markerRadius = _aimedThrowable.radius;

        if (markerRadius <= 0f)
        {
            markerRadius = DefaultMarkerRadius;
        }

        _impactMarker.Show(impactPoint, markerRadius);
    }

    // The nearest hit between two arc points, ignoring the player who is throwing
    // (the arc can cross them while they are still turning).
    private bool TryHitArc(Vector3 from, Vector3 to, out RaycastHit nearest)
    {
        Vector3 step = to - from;
        int count = Physics.RaycastNonAlloc(from, step.normalized, _arcHits, step.magnitude, ~0, QueryTriggerInteraction.Ignore);

        nearest = new RaycastHit();
        bool found = false;

        for (int i = 0; i < count; i++)
        {
            if (_arcHits[i].transform.root == transform.root) continue;
            if (found && _arcHits[i].distance >= nearest.distance) continue;

            nearest = _arcHits[i];
            found = true;
        }

        return found;
    }

    // Against a wall or an enemy the marker is shown on the ground below the hit.
    private Vector3 GetMarkerPoint(RaycastHit hit)
    {
        if (hit.normal.y > 0.5f) return hit.point;

        Vector3 start = hit.point + hit.normal * 0.05f;

        if (Physics.Raycast(start, Vector3.down, out RaycastHit ground, GroundSearchDown, _groundMask, QueryTriggerInteraction.Ignore))
        {
            return ground.point;
        }

        return hit.point;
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

        // Physics adds a whole step of gravity before the first move; half a step of it
        // is given back so the throwable follows the drawn arc.
        Vector3 launchVelocity = velocity - Physics.gravity * Time.fixedDeltaTime * 0.5f;

        // Tumble end over end in the throw direction.
        Vector3 spinAxis = Vector3.Cross(Vector3.up, velocity);
        thrown.Launch(throwable, launchVelocity, spinAxis);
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
        _arcLine.startColor = ArcColor;
        _arcLine.endColor = ArcColor;
    }
}
