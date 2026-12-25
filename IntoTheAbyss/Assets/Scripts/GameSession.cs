using UnityEngine;
using UnityEngine.InputSystem;

// GDD 2.1, 6.6: who plays, with which character and device. Carried from the character creator
// through the stash into the level.
public static class GameSession
{
    public const int MaxPlayers = 2;

    // One place per player, 0 = player 1, 1 = player 2. Null when nobody plays there.
    private static readonly SessionPlayer[] _players = new SessionPlayer[MaxPlayers];

    // Also runs when the Editor keeps static values between plays.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    public static void Clear()
    {
        for (int i = 0; i < MaxPlayers; i++)
        {
            _players[i] = null;
        }
    }

    public static void SetPlayer(int index, CharacterData character, InputDevice device)
    {
        _players[index] = new SessionPlayer(character, device);
    }

    public static SessionPlayer GetPlayer(int index)
    {
        return _players[index];
    }
}
