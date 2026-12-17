using UnityEngine;
using UnityEngine.InputSystem;

// GDD 4.8: input for the quick-use slots (swap throwable, swap consumable, use consumable).
// Wired through the PlayerInput component's Unity Events, like WeaponInput.
public class QuickUseInput : MonoBehaviour
{
    [SerializeField]
    private QuickUseSlots _quickUseSlots;
    [SerializeField]
    private ConsumableUser _consumableUser;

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
            _consumableUser.TryUse();
        }
    }
}
