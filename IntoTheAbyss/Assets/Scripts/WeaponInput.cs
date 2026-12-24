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
    [SerializeField]
    private PlayerStamina _stamina;
    [SerializeField]
    private ContainerSearcher _containerSearcher;

    bool _isFiring;

    // GDD 4.7: after a throw the gun stays quiet until Fire is released.
    private bool _waitForFireRelease;

    public void OnFire(InputAction.CallbackContext context)
    {
        if (context.canceled)
        {
            _isFiring = false;
            _waitForFireRelease = false;
            return;
        }

        // GDD 4.7: while aiming a throwable, pressing Fire throws it instead of shooting.
        if (IsAimingThrowable())
        {
            // 'performed' = really pressed; 'started' already comes from lightly touching RT.
            if (context.performed)
            {
                _isFiring = false;
                _waitForFireRelease = true;
                _throwController.Throw();
            }
            return;
        }

        // An analog trigger (RT) sends 'started' again while being released after a throw.
        if (context.started && !_waitForFireRelease)
        {
            _isFiring = true;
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
        // GDD 4.5: no shooting while using a consumable. GDD 2.6: or while sprinting. GDD 4.12: or while searching.
        if (_isFiring && !IsUsingConsumable() && !IsAimingThrowable() && !IsSprinting() && !IsSearching())
        {
            _weaponController.Fire();
        }
    }

    private bool IsAimingThrowable()
    {
        if (_throwController == null) return false;

        return _throwController.IsAiming;
    }

    private bool IsSprinting()
    {
        if (_stamina == null) return false;

        return _stamina.IsSprinting;
    }

    private bool IsSearching()
    {
        if (_containerSearcher == null) return false;

        return _containerSearcher.IsSearching;
    }

    private bool IsUsingConsumable()
    {
        if (_consumableUser == null) return false;

        return _consumableUser.IsUsing;
    }
}
