using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// GDD 6.6: the character creator. Players join here, each on their own half of the screen, and leave
// for the stash together once everyone is ready.
public class CharacterMenu : MonoBehaviour
{
    [SerializeField]
    private CharacterOptionsData _options;

    // Player 1 (left), player 2 (right).
    [SerializeField]
    private CharacterMenuSlot[] _slots;

    [SerializeField]
    private TMP_Text _countdownText;

    [SerializeField]
    private string _mainMenuScene = "MainMenu";
    [SerializeField]
    private string _stashScene = "Stash";

    [Header("--CAMERA--")]

    [SerializeField]
    private Camera _camera;
    // On screens narrower than this the camera shows more height, so both characters stay beside their menus.
    [SerializeField]
    private float _designAspect = 16f / 9f;

    private float _fieldOfView;
    private float _countdown;
    private bool _isLeaving;

    public List<CharacterData> Characters { get; private set; }

    private void Awake()
    {
        GameSession.Clear();

        Characters = CharacterStorage.LoadAll();
        _fieldOfView = _camera.fieldOfView;

        foreach (CharacterMenuSlot slot in _slots)
        {
            slot.Setup(this, _options);
        }
    }

    private void Update()
    {
        if (_isLeaving) return;

        FitCamera();

        bool wasEmpty = GetJoinedCount() == 0;

        foreach (CharacterMenuSlot slot in _slots)
        {
            slot.Tick();
        }

        if (wasEmpty && IsBackPressed())
        {
            _isLeaving = true;
            SceneManager.LoadScene(_mainMenuScene);

            return;
        }

        // After Tick, so the press that joins does not also choose a character.
        JoinNewPlayers();
        UpdateCountdown();
    }

    // The other player is using this character right now.
    public bool IsTaken(CharacterData character, CharacterMenuSlot asking)
    {
        foreach (CharacterMenuSlot slot in _slots)
        {
            if (slot != asking && slot.UsedCharacter != null && slot.UsedCharacter.id == character.id) return true;
        }

        return false;
    }

    // Names are compared without upper and lower case. Also counts a name the other player is just creating.
    public bool IsNameFree(string characterName, string id, CharacterMenuSlot asking)
    {
        foreach (CharacterData character in Characters)
        {
            if (character.id != id && IsSameName(character.name, characterName)) return false;
        }

        foreach (CharacterMenuSlot slot in _slots)
        {
            if (slot != asking && slot.UsedCharacter != null && IsSameName(slot.UsedCharacter.name, characterName)) return false;
        }

        return true;
    }

    public bool HasRoomFor(CharacterData character)
    {
        if (Characters.Exists(saved => saved.id == character.id)) return true;

        return Characters.Count < _options.maxCharacters;
    }

    public bool SaveCharacter(CharacterData character)
    {
        if (!CharacterStorage.Save(character)) return false;

        ReloadCharacters();

        return true;
    }

    public void DeleteCharacter(CharacterData character)
    {
        CharacterStorage.Delete(character);

        ReloadCharacters();
    }

    private void ReloadCharacters()
    {
        Characters = CharacterStorage.LoadAll();

        foreach (CharacterMenuSlot slot in _slots)
        {
            slot.RefreshCharacters();
        }
    }

    private static bool IsSameName(string a, string b)
    {
        return string.Equals(a, b, StringComparison.InvariantCultureIgnoreCase);
    }

    /*---Joining---*/

    private int GetJoinedCount()
    {
        int count = 0;

        foreach (CharacterMenuSlot slot in _slots)
        {
            if (slot.IsJoined)
            {
                count++;
            }
        }

        return count;
    }

    private void JoinNewPlayers()
    {
        if (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame)
        {
            TryJoin(Keyboard.current);
        }

        foreach (Gamepad gamepad in Gamepad.all)
        {
            if (gamepad.buttonSouth.wasPressedThisFrame)
            {
                TryJoin(gamepad);
            }
        }
    }

    private void TryJoin(InputDevice device)
    {
        foreach (CharacterMenuSlot slot in _slots)
        {
            if (slot.IsJoined && slot.Device == device) return;
        }

        foreach (CharacterMenuSlot slot in _slots)
        {
            if (!slot.IsJoined)
            {
                slot.Join(device);

                return;
            }
        }
    }

    private static bool IsBackPressed()
    {
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) return true;

        foreach (Gamepad gamepad in Gamepad.all)
        {
            if (gamepad.buttonEast.wasPressedThisFrame) return true;
        }

        return false;
    }

    /*---Leaving for the stash---*/

    private void UpdateCountdown()
    {
        if (!IsEveryoneReady())
        {
            _countdown = _options.readyCountdown;
            _countdownText.gameObject.SetActive(false);

            return;
        }

        _countdown -= Time.unscaledDeltaTime;
        _countdownText.gameObject.SetActive(true);
        _countdownText.text = "To the stash in " + Mathf.Max(1, Mathf.CeilToInt(_countdown));

        if (_countdown <= 0f)
        {
            GoToStash();
        }
    }

    // Everyone who joined. One player can go alone.
    private bool IsEveryoneReady()
    {
        if (GetJoinedCount() == 0) return false;

        foreach (CharacterMenuSlot slot in _slots)
        {
            if (slot.IsJoined && !slot.IsReady) return false;
        }

        return true;
    }

    private void GoToStash()
    {
        _isLeaving = true;

        for (int i = 0; i < _slots.Length; i++)
        {
            if (!_slots[i].IsJoined) continue;

            CharacterData character = _slots[i].UsedCharacter;
            character.MarkUsed();
            CharacterStorage.Save(character);

            GameSession.SetPlayer(i, character, _slots[i].Device);
        }

        SceneManager.LoadScene(_stashScene);
    }

    private void FitCamera()
    {
        float halfHeight = Mathf.Tan(_fieldOfView * 0.5f * Mathf.Deg2Rad);

        if (_camera.aspect < _designAspect)
        {
            halfHeight *= _designAspect / _camera.aspect;
        }

        _camera.fieldOfView = Mathf.Atan(halfHeight) * 2f * Mathf.Rad2Deg;
    }
}
