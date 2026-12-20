using UnityEngine.InputSystem;

// GDD 6.1, 6.2: name of the key or button an action has on the player's own device, e.g. "G" or "RB".
public static class KeyNames
{
    public static string Get(UnityEngine.InputSystem.PlayerInput input, string actionName)
    {
        InputAction action = input.actions.FindAction(actionName);

        if (action == null) return string.Empty;

        return action.GetBindingDisplayString(InputBinding.MaskByGroup(input.currentControlScheme));
    }
}
