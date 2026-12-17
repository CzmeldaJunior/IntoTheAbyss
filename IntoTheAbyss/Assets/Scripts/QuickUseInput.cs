using UnityEngine;
using UnityEngine.InputSystem;

// GDD 4.8: input for the quick-use slots (swap throwable, swap consumable).
// Wired through the PlayerInput component's Unity Events, like WeaponInput.
public class QuickUseInput : MonoBehaviour
{
    [SerializeField]
    private QuickUseSlots _quickUseSlots;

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
}
