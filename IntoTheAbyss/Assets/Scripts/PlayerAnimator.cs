using UnityEngine;

// GDD 2.8: plays the player's animations. The legs follow the direction of movement relative to
// where the player looks. The left arm has its own layer for throwing and using items.
public class PlayerAnimator : MonoBehaviour
{
    private const float DirectionDampTime = 0.08f;
    private const float MinMoveSpeed = 0.3f;
    private const int LeftArmLayer = 1;

    private static readonly int IsMovingId = Animator.StringToHash("IsMoving");
    private static readonly int MoveXId = Animator.StringToHash("MoveX");
    private static readonly int MoveZId = Animator.StringToHash("MoveZ");
    private static readonly int PaceId = Animator.StringToHash("Pace");
    private static readonly int IsAimingThrowId = Animator.StringToHash("IsAimingThrow");
    private static readonly int IsUsingItemId = Animator.StringToHash("IsUsingItem");
    private static readonly int ThrowId = Animator.StringToHash("Throw");

    [SerializeField]
    private Animator _animator;

    // The speeds (metres per second) the run and sprint animations were made for, at model scale 1.
    [SerializeField]
    private float _runSpeed = 7f;
    [SerializeField]
    private float _sprintSpeed = 10.5f;

    [SerializeField]
    private float _throwTime = 0.5f;

    // Seconds the left arm needs to go from one job to another.
    [SerializeField]
    private float _armBlendTime = 0.12f;

    private CharacterController _characterController;
    private ThrowController _throwController;
    private ConsumableUser _consumableUser;

    private float _throwEnd;
    private float _armWeight;

    // True while the left arm throws or uses an item, so it cannot hold the weapon.
    public bool IsLeftArmBusy
    {
        get { return _throwController.IsAiming || _consumableUser.IsUsing || Time.time < _throwEnd; }
    }

    private void Awake()
    {
        _characterController = GetComponent<CharacterController>();
        _throwController = GetComponent<ThrowController>();
        _consumableUser = GetComponent<ConsumableUser>();
    }

    private void OnEnable()
    {
        _throwController.OnThrown += OnThrown;
    }

    private void OnDisable()
    {
        _throwController.OnThrown -= OnThrown;
    }

    private void Update()
    {
        UpdateMovement();
        UpdateLeftArm();
    }

    private void UpdateMovement()
    {
        Vector3 velocity = _characterController.velocity;
        velocity.y = 0f;

        float speed = velocity.magnitude;
        bool isMoving = speed > MinMoveSpeed;

        _animator.SetBool(IsMovingId, isMoving);

        if (!isMoving) return;

        // 1 is a run in that direction, forward goes up to the sprint.
        Vector3 local = transform.InverseTransformDirection(velocity);
        Vector3 direction = local / speed * Mathf.Max(1f, speed / _runSpeed);

        _animator.SetFloat(MoveXId, direction.x, DirectionDampTime, Time.deltaTime);
        _animator.SetFloat(MoveZId, direction.z, DirectionDampTime, Time.deltaTime);

        // The steps keep up with the real speed, so the feet do not slide.
        float sprintAmount = Mathf.InverseLerp(_runSpeed, _sprintSpeed, local.z);
        float animationSpeed = Mathf.Lerp(_runSpeed, _sprintSpeed, sprintAmount);

        // A bigger model takes longer steps, so it needs fewer of them.
        float modelScale = _animator.transform.lossyScale.y;

        _animator.SetFloat(PaceId, speed / (animationSpeed * modelScale));
    }

    private void UpdateLeftArm()
    {
        _animator.SetBool(IsAimingThrowId, _throwController.IsAiming);
        _animator.SetBool(IsUsingItemId, _consumableUser.IsUsing);

        float target = 0f;

        if (IsLeftArmBusy)
        {
            target = 1f;
        }

        _armWeight = Mathf.MoveTowards(_armWeight, target, Time.deltaTime / _armBlendTime);
        _animator.SetLayerWeight(LeftArmLayer, _armWeight);
    }

    private void OnThrown()
    {
        _throwEnd = Time.time + _throwTime;
        _animator.SetTrigger(ThrowId);
    }
}
