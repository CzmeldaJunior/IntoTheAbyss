using UnityEngine;
using UnityEngine.InputSystem;

public class WeaponInput : MonoBehaviour
{
    [SerializeField]
    private WeaponController _weaponController;
    [SerializeField]
    private ConsumableUser _consumableUser;

    bool _isFiring;

    public void OnFire(InputAction.CallbackContext context)
    {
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
        if (_isFiring && !IsUsingConsumable())
        {
            _weaponController.Fire();
        }
    }

    private bool IsUsingConsumable()
    {
        if (_consumableUser == null) return false;

        return _consumableUser.IsUsing;
    }
}
