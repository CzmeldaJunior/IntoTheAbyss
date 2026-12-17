using UnityEngine;
using UnityEngine.InputSystem;

// GDD 4.8: input for the quick-use slots (swap throwable, throw, swap consumable, use consumable).
// Wired through the PlayerInput component's Unity Events, like WeaponInput.
public class QuickUseInput : MonoBehaviour
{
    [SerializeField]
    private QuickUseSlots _quickUseSlots;
    [SerializeField]
    private ConsumableUser _consumableUser;
    [SerializeField]
    private ThrowController _throwController;

    public void OnSwapThrowable(InputAction.CallbackContext context)
    {
        if (context.performed)
        {
            _quickUseSlots.CycleThrowable();
        }
    }

    public void OnSwapConsumable(InputAction.CallbackContext context)
    {
        if (context.performed)
        {
            _quickUseSlots.CycleConsumable();
        }
    }

    // GDD 4.5: use the selected consumable.
    public void OnUseConsumable(InputAction.CallbackContext context)
    {
        if (context.performed)
        {
            // GDD 4.5: no using while aiming a throwable.
            if (_throwController != null && _throwController.IsAiming) return;

            _consumableUser.TryUse();
        }
    }

    // GDD 4.7: hold to aim (longer = farther), release to throw.
    public void OnThrow(InputAction.CallbackContext context)
    {
        if (context.started)
        {
            _throwController.StartAim();
        }

        if (context.canceled)
        {
            _throwController.ReleaseThrow();
        }
    }
}
