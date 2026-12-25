using UnityEngine.InputSystem;

// GDD 6.7: the buttons of one player in the stash, read from that player's own device.
// Moving between slots and confirming go through the player's own event system instead.
public class StashInput
{
    private readonly Keyboard _keyboard;
    private readonly Gamepad _gamepad;

    public StashInput(InputDevice device)
    {
        _keyboard = device as Keyboard;
        _gamepad = device as Gamepad;
    }

    public bool IsKeyboard
    {
        get { return _keyboard != null; }
    }

    // R / X.
    public bool StoreAll
    {
        get
        {
            if (IsKeyboard) return _keyboard.rKey.wasPressedThisFrame;

            return _gamepad.buttonWest.wasPressedThisFrame;
        }
    }

    // G / Y.
    public bool Give
    {
        get
        {
            if (IsKeyboard) return _keyboard.gKey.wasPressedThisFrame;

            return _gamepad.buttonNorth.wasPressedThisFrame;
        }
    }

    // Space / Start, held.
    public bool ReadyHeld
    {
        get
        {
            if (IsKeyboard) return _keyboard.spaceKey.isPressed;

            return _gamepad.startButton.isPressed;
        }
    }

    // Esc / B.
    public bool Back
    {
        get
        {
            if (IsKeyboard) return _keyboard.escapeKey.wasPressedThisFrame;

            return _gamepad.buttonEast.wasPressedThisFrame;
        }
    }

    // Right stick pressed. The keyboard player clicks with the mouse instead.
    public bool MoveToOtherSide
    {
        get { return !IsKeyboard && _gamepad.rightStickButton.wasPressedThisFrame; }
    }

    // LB / RB: -1 or 1. The keyboard player clicks the filters.
    public int FilterStep
    {
        get
        {
            if (IsKeyboard) return 0;

            int step = 0;

            if (_gamepad.leftShoulder.wasPressedThisFrame) step--;
            if (_gamepad.rightShoulder.wasPressedThisFrame) step++;

            return step;
        }
    }
}
