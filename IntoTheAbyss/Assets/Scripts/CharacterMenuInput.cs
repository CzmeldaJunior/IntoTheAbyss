using UnityEngine;
using UnityEngine.InputSystem;

// GDD 6.6: the buttons of one player in the character creator, read from that player's own device.
public class CharacterMenuInput
{
    private readonly Keyboard _keyboard;
    private readonly Gamepad _gamepad;

    public CharacterMenuInput(InputDevice device)
    {
        Device = device;
        _keyboard = device as Keyboard;
        _gamepad = device as Gamepad;
    }

    public InputDevice Device { get; }

    public bool IsKeyboard
    {
        get { return _keyboard != null; }
    }

    // One step in the menu: x right, y down. The stick is left out while it moves the colour wheel.
    public Vector2Int GetStep(bool withStick)
    {
        Vector2Int step = Vector2Int.zero;

        if (IsKeyboard)
        {
            if (_keyboard.aKey.wasPressedThisFrame || _keyboard.leftArrowKey.wasPressedThisFrame) step.x--;
            if (_keyboard.dKey.wasPressedThisFrame || _keyboard.rightArrowKey.wasPressedThisFrame) step.x++;
            if (_keyboard.wKey.wasPressedThisFrame || _keyboard.upArrowKey.wasPressedThisFrame) step.y--;
            if (_keyboard.sKey.wasPressedThisFrame || _keyboard.downArrowKey.wasPressedThisFrame) step.y++;

            return step;
        }

        if (_gamepad.dpad.left.wasPressedThisFrame) step.x--;
        if (_gamepad.dpad.right.wasPressedThisFrame) step.x++;
        if (_gamepad.dpad.up.wasPressedThisFrame) step.y--;
        if (_gamepad.dpad.down.wasPressedThisFrame) step.y++;

        if (withStick && step == Vector2Int.zero)
        {
            if (_gamepad.leftStick.left.wasPressedThisFrame) step.x--;
            if (_gamepad.leftStick.right.wasPressedThisFrame) step.x++;
            if (_gamepad.leftStick.up.wasPressedThisFrame) step.y--;
            if (_gamepad.leftStick.down.wasPressedThisFrame) step.y++;
        }

        return step;
    }

    // Space / A.
    public bool Confirm
    {
        get
        {
            if (IsKeyboard) return _keyboard.spaceKey.wasPressedThisFrame || Enter;

            return _gamepad.buttonSouth.wasPressedThisFrame;
        }
    }

    public bool Back
    {
        get
        {
            if (IsKeyboard) return _keyboard.escapeKey.wasPressedThisFrame;

            return _gamepad.buttonEast.wasPressedThisFrame;
        }
    }

    // F / X.
    public bool Edit
    {
        get
        {
            if (IsKeyboard) return _keyboard.fKey.wasPressedThisFrame;

            return _gamepad.buttonWest.wasPressedThisFrame;
        }
    }

    // R / Y.
    public bool Rename
    {
        get
        {
            if (IsKeyboard) return _keyboard.rKey.wasPressedThisFrame;

            return _gamepad.buttonNorth.wasPressedThisFrame;
        }
    }

    // X / Y, held.
    public bool DeleteHeld
    {
        get
        {
            if (IsKeyboard) return _keyboard.xKey.isPressed;

            return _gamepad.buttonNorth.isPressed;
        }
    }

    // Enter / Start. Space cannot finish a name, because a name can contain it.
    public bool NameDone
    {
        get
        {
            if (IsKeyboard) return Enter;

            return _gamepad.startButton.wasPressedThisFrame;
        }
    }

    // Backspace / X.
    public bool Erase
    {
        get
        {
            if (IsKeyboard) return _keyboard.backspaceKey.wasPressedThisFrame;

            return _gamepad.buttonWest.wasPressedThisFrame;
        }
    }

    // The next ones are for the letters on screen, so only a gamepad has them.
    public bool Capitals
    {
        get { return !IsKeyboard && _gamepad.buttonNorth.wasPressedThisFrame; }
    }

    public bool OtherLetters
    {
        get { return !IsKeyboard && _gamepad.leftShoulder.wasPressedThisFrame; }
    }

    public bool TypeSpace
    {
        get { return !IsKeyboard && _gamepad.rightShoulder.wasPressedThisFrame; }
    }

    // The keyboard player uses the mouse on the wheel instead.
    public Vector2 WheelMove
    {
        get
        {
            if (IsKeyboard) return Vector2.zero;

            return _gamepad.leftStick.ReadValue();
        }
    }

    public float BrightnessMove
    {
        get
        {
            if (IsKeyboard) return 0f;

            return _gamepad.rightTrigger.ReadValue() - _gamepad.leftTrigger.ReadValue();
        }
    }

    private bool Enter
    {
        get { return _keyboard.enterKey.wasPressedThisFrame || _keyboard.numpadEnterKey.wasPressedThisFrame; }
    }
}
