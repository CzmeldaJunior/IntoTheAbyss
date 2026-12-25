using UnityEngine.InputSystem;

// GDD 2.1: one player of the current game.
public class SessionPlayer
{
    public readonly CharacterData character;
    public readonly InputDevice device;

    public SessionPlayer(CharacterData character, InputDevice device)
    {
        this.character = character;
        this.device = device;
    }

    // Name of the control scheme in MultiplayerInput.inputactions.
    public string ControlScheme
    {
        get
        {
            if (device is Gamepad) return "Gamepad";

            return "WASD";
        }
    }
}
