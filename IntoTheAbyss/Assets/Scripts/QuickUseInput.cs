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
    [SerializeField]
    private ContainerSearcher _containerSearcher;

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

            // GDD 4.12: or while searching a container.
            if (IsSearching()) return;

            _consumableUser.TryUse();
        }
    }

    // GDD 4.7: Throw button toggles aiming.
    public void OnThrow(InputAction.CallbackContext context)
    {
        // Press to start aiming, press again to cancel. Fire throws (WeaponInput).
        if (context.performed)
        {
            if (IsSearching()) return;

            _throwController.ToggleAim();
        }
    }

    private bool IsSearching()
    {
        if (_containerSearcher == null) return false;

        return _containerSearcher.IsSearching;
    }
}
