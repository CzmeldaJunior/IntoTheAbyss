using UnityEngine;

// GDD 2.8: keeps both hands on the weapon, whichever one is equipped. Runs after the animations:
// turns the chest, then bends the arms so the hands reach the points in the weapon's WeaponGrip.
public class PlayerHands : MonoBehaviour
{
    [System.Serializable]
    private class Arm
    {
        public Transform upperArm;
        public Transform lowerArm;
        public Transform hand;

        // Child of the hand, in the middle of the grip: forward = fingers, up = thumb.
        public Transform grip;
    }

    // Parts of a reload (0..1): the hand reaches the magazine, takes it to the pouch,
    // brings a new one and goes back to the handguard.
    private const float ReachMagazine = 0.15f;
    private const float LeaveMagazine = 0.25f;
    private const float ReachPouch = 0.45f;
    private const float LeavePouch = 0.5f;
    private const float InsertMagazine = 0.7f;
    private const float LeaveNewMagazine = 0.82f;

    [SerializeField]
    private Arm _leftArm;
    [SerializeField]
    private Arm _rightArm;

    [SerializeField]
    private Transform _spine;
    [SerializeField]
    private Transform _chest;
    [SerializeField]
    private Transform _neck;
    [SerializeField]
    private Transform _head;

    // On the left hip, where new magazines come from.
    [SerializeField]
    private Transform _pouch;

    // Where the right elbow points, relative to the player.
    [SerializeField]
    private Vector3 _rightElbowDirection = new Vector3(0.9f, -0.5f, -0.6f);

    // The body leans forward in a sprint, so the weapon moves forward with it (metres).
    [SerializeField]
    private float _sprintForward = 0.1f;

    // Seconds to take the hands on or off the weapon.
    [SerializeField]
    private float _blendTime = 0.12f;

    private WeaponController _weaponController;
    private PlayerStamina _stamina;
    private PlayerAnimator _playerAnimator;

    private Vector3 _holderPosition;
    private Weapon _weapon;
    private WeaponGrip _grip;

    private float _leftWeight;
    private float _chestTurn;
    private float _sprintAmount;

    private void Awake()
    {
        _weaponController = GetComponentInChildren<WeaponController>();
        _stamina = GetComponent<PlayerStamina>();
        _playerAnimator = GetComponent<PlayerAnimator>();

        _holderPosition = _weaponController.transform.localPosition;
    }

    private void LateUpdate()
    {
        UpdateWeapon();
        MoveWeapon();
        TurnChest();

        if (_grip == null)
        {
            _leftWeight = 0f;
            return;
        }

        Reach(_rightArm, _grip.rightHand.position, _grip.rightHand.rotation, _rightElbowDirection, 1f);
        ReachWithLeftHand();
    }

    private void UpdateWeapon()
    {
        if (_weapon == _weaponController.currentWeapon) return;

        _weapon = _weaponController.currentWeapon;
        _grip = null;

        if (_weapon != null)
        {
            _grip = _weapon.GetComponent<WeaponGrip>();
        }
    }

    private void MoveWeapon()
    {
        float target = 0f;

        if (_stamina.IsSprinting)
        {
            target = 1f;
        }

        _sprintAmount = Mathf.MoveTowards(_sprintAmount, target, Time.deltaTime / _blendTime);

        _weaponController.transform.localPosition = _holderPosition + Vector3.forward * (_sprintForward * _sprintAmount);
    }

    // Brings the left shoulder forward so the left hand reaches the handguard. The head keeps looking ahead.
    private void TurnChest()
    {
        float target = 0f;

        if (_grip != null)
        {
            target = _grip.chestTurn;
        }

        _chestTurn = Mathf.Lerp(_chestTurn, target, 1f - Mathf.Exp(-Time.deltaTime / _blendTime * 3f));

        Turn(_spine, _chestTurn * 0.45f);
        Turn(_chest, _chestTurn * 0.55f);
        Turn(_neck, -_chestTurn * 0.6f);
        Turn(_head, -_chestTurn * 0.4f);
    }

    private void Turn(Transform bone, float angle)
    {
        bone.rotation = Quaternion.AngleAxis(angle, transform.up) * bone.rotation;
    }

    private void ReachWithLeftHand()
    {
        float target = 1f;

        if (_playerAnimator.IsLeftArmBusy)
        {
            target = 0f;
        }

        _leftWeight = Mathf.MoveTowards(_leftWeight, target, Time.deltaTime / _blendTime);

        if (_leftWeight <= 0f) return;

        GetLeftHandTarget(out Vector3 position, out Quaternion rotation);

        Reach(_leftArm, position, rotation, _grip.leftElbowDirection, Mathf.SmoothStep(0f, 1f, _leftWeight));
    }

    private void GetLeftHandTarget(out Vector3 position, out Quaternion rotation)
    {
        float progress = 0f;

        if (_weapon.IsReloading)
        {
            progress = _weapon.ReloadProgress;
        }
        else if (_weapon.IsClearingJam)
        {
            progress = _weapon.ClearJamProgress;
        }

        if (progress < LeaveMagazine)
        {
            Blend(_grip.leftHand, _grip.magazine, 0f, ReachMagazine, progress, out position, out rotation);
        }
        else if (progress < LeavePouch)
        {
            Blend(_grip.magazine, _pouch, LeaveMagazine, ReachPouch, progress, out position, out rotation);
        }
        else if (progress < LeaveNewMagazine)
        {
            Blend(_pouch, _grip.magazine, LeavePouch, InsertMagazine, progress, out position, out rotation);
        }
        else
        {
            Blend(_grip.magazine, _grip.leftHand, LeaveNewMagazine, 1f, progress, out position, out rotation);
        }
    }

    private void Blend(Transform from, Transform to, float start, float end, float progress, out Vector3 position, out Quaternion rotation)
    {
        float amount = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(start, end, progress));

        position = Vector3.Lerp(from.position, to.position, amount);
        rotation = Quaternion.Slerp(from.rotation, to.rotation, amount);
    }

    // Two-bone IK: bends the elbow so the grip of the hand gets to the target.
    // Weight 0 leaves the arm as animated.
    private void Reach(Arm arm, Vector3 gripPosition, Quaternion gripRotation, Vector3 elbowDirection, float weight)
    {
        Quaternion handRotation = gripRotation * Quaternion.Inverse(arm.grip.localRotation);
        Vector3 gripOffset = Vector3.Scale(arm.grip.localPosition, arm.hand.lossyScale);
        Vector3 wrist = gripPosition - handRotation * gripOffset;

        handRotation = Quaternion.Slerp(arm.hand.rotation, handRotation, weight);
        wrist = Vector3.Lerp(arm.hand.position, wrist, weight);

        Vector3 shoulder = arm.upperArm.position;
        Vector3 elbow = arm.lowerArm.position;

        float upperLength = Vector3.Distance(shoulder, elbow);
        float lowerLength = Vector3.Distance(elbow, arm.hand.position);

        Vector3 toWrist = wrist - shoulder;
        float distance = Mathf.Clamp(toWrist.magnitude, Mathf.Abs(upperLength - lowerLength) + 0.001f, upperLength + lowerLength - 0.001f);
        Vector3 direction = toWrist.normalized;

        Vector3 animatedBend = Vector3.ProjectOnPlane(elbow - shoulder, direction).normalized;
        Vector3 wantedBend = Vector3.ProjectOnPlane(transform.TransformDirection(elbowDirection), direction).normalized;
        Vector3 bend = Vector3.Slerp(animatedBend, wantedBend, weight).normalized;

        // Law of cosines: how far along the way to the wrist the elbow is, and how far to the side.
        float along = (upperLength * upperLength + distance * distance - lowerLength * lowerLength) / (2f * distance);
        float side = Mathf.Sqrt(Mathf.Max(0f, upperLength * upperLength - along * along));

        Vector3 newElbow = shoulder + direction * along + bend * side;
        Vector3 newWrist = shoulder + direction * distance;

        arm.upperArm.rotation = Quaternion.FromToRotation(elbow - shoulder, newElbow - shoulder) * arm.upperArm.rotation;

        Vector3 lowerDirection = arm.hand.position - arm.lowerArm.position;
        arm.lowerArm.rotation = Quaternion.FromToRotation(lowerDirection, newWrist - arm.lowerArm.position) * arm.lowerArm.rotation;

        arm.hand.rotation = handRotation;
    }
}
