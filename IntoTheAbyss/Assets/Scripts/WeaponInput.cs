using UnityEngine;
using UnityEngine.InputSystem;

public class WeaponInput : MonoBehaviour
{
    [SerializeField]
    private WeaponController _weaponController;
    [SerializeField]
    private ConsumableUser _consumableUser;
    [SerializeField]
    private ThrowController _throwController;

    bool _isFiring;

    public void OnFire(InputAction.CallbackContext context)
    {
        // GDD 4.7: while aiming a throwable, Fire charges (hold) and throws (release) instead of shooting.
        if (IsAimingThrowable())
        {
            if (context.started)
            {
                _throwController.StartCharge();
            }
            if (context.canceled)
            {
                _isFiring = false;
                _throwController.ReleaseThrow();
            }
            return;
        }

        if (context.started)
        {
            _isFiring = true;
        }
        if (context.canceled)
        {
            _isFiring = false;
        }
    }

    public void OnReload(InputAction.CallbackContext context)
    {
        if (context.performed)
        {
            _weaponController.Reload();
        }

    }

    public void OnSwitch(InputAction.CallbackContext context)
    {
        if (context.performed)
        {
            _weaponController.SwitchWeapon();
        }
    }

    private void Update()
    {
        // GDD 4.5: no shooting while using a consumable.
        if (_isFiring && !IsUsingConsumable() && !IsAimingThrowable())
        {
            _weaponController.Fire();
        }
    }

    private bool IsAimingThrowable()
    {
        if (_throwController == null) return false;

        return _throwController.IsAiming;
    }

    private bool IsUsingConsumable()
    {
        if (_consumableUser == null) return false;

        return _consumableUser.IsUsing;
    }
}
