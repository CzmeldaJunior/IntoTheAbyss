using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// GDD 6.6: one player's half of the character creator: join, choose a character, name it,
// set its look, ready.
public class CharacterMenuSlot : MonoBehaviour
{
    // Part of the screen height the mouse has to move before it selects in a list that just opened.
    private const float MouseWakeDistance = 0.03f;

    private enum State
    {
        Empty,
        Choosing,
        Naming,
        Look,
        Ready
    }

    private const int HoodiePart = 0;
    private const int TrousersPart = 1;
    private const int SkinPart = 2;

    [SerializeField]
    private Color _playerColor = Color.white;
    [SerializeField]
    private Color _defaultHoodieColor = Color.white;

    [Header("--CHARACTER MODEL--")]

    [SerializeField]
    private PlayerAppearance _model;

    [Header("--JOIN--")]

    [SerializeField]
    private GameObject _joinPanel;

    [Header("--CHOOSE--")]

    [SerializeField]
    private GameObject _choosePanel;
    // As many as characters can be saved. "New character" takes the first one that is free.
    [SerializeField]
    private CharacterMenuRow[] _characterRows;
    // Fills while the delete button is held.
    [SerializeField]
    private Image _deleteLine;

    [Header("--NAME--")]

    [SerializeField]
    private GameObject _namePanel;
    [SerializeField]
    private TMP_Text _nameText;
    [SerializeField]
    private TMP_Text _messageText;
    [SerializeField]
    private Color _messageColor = Color.gray;
    [SerializeField]
    private Color _errorColor = Color.red;
    [SerializeField]
    private LetterGrid _letters;

    [Header("--LOOK--")]

    [SerializeField]
    private GameObject _lookPanel;
    // Hoodie, trousers, skin.
    [SerializeField]
    private CharacterMenuRow[] _partRows;
    [SerializeField]
    private ColorWheel _wheel;
    [SerializeField]
    private GameObject _skinPanel;
    [SerializeField]
    private CharacterMenuRow[] _skinRows;

    [Header("--READY--")]

    [SerializeField]
    private GameObject _readyPanel;

    [SerializeField]
    private TMP_Text _hintText;

    private CharacterMenu _menu;
    private CharacterOptionsData _options;
    private CharacterMenuInput _input;

    private State _state = State.Empty;

    private int _selectedRow;
    // Null on "New character". Keeps the selection on the same character when the list changes.
    private string _selectedId;
    private Vector2 _mouseStart;
    private bool _isMouseAwake;
    private int _selectedPart;
    private float _deleteTime;
    private bool _isDeleteBlocked;

    // The character being edited (a copy) or played.
    private CharacterData _character;
    private string _writtenName = string.Empty;
    private Keyboard _typingKeyboard;

    public bool IsJoined
    {
        get { return _state != State.Empty; }
    }

    public bool IsReady
    {
        get { return _state == State.Ready; }
    }

    public InputDevice Device
    {
        get
        {
            if (_input == null) return null;

            return _input.Device;
        }
    }

    // Null while the player is only looking through the list.
    public CharacterData UsedCharacter
    {
        get { return _character; }
    }

    private List<CharacterData> Characters
    {
        get { return _menu.Characters; }
    }

    public void Setup(CharacterMenu menu, CharacterOptionsData options)
    {
        _menu = menu;
        _options = options;

        for (int i = 0; i < _skinRows.Length; i++)
        {
            _skinRows[i].SetColor(_options.GetSkinTone(i));
        }

        SetState(State.Empty);
    }

    private void OnEnable()
    {
        _wheel.OnColorChanged += OnWheelChanged;

        foreach (CharacterMenuRow row in _characterRows)
        {
            row.OnPointed += OnCharacterPointed;
            row.OnClicked += OnCharacterClicked;
        }

        foreach (CharacterMenuRow row in _partRows)
        {
            row.OnClicked += OnPartClicked;
        }

        foreach (CharacterMenuRow row in _skinRows)
        {
            row.OnClicked += OnSkinClicked;
        }
    }

    private void OnDisable()
    {
        _wheel.OnColorChanged -= OnWheelChanged;

        foreach (CharacterMenuRow row in _characterRows)
        {
            row.OnPointed -= OnCharacterPointed;
            row.OnClicked -= OnCharacterClicked;
        }

        foreach (CharacterMenuRow row in _partRows)
        {
            row.OnClicked -= OnPartClicked;
        }

        foreach (CharacterMenuRow row in _skinRows)
        {
            row.OnClicked -= OnSkinClicked;
        }

        StopTyping();
    }

    public void Join(InputDevice device)
    {
        _input = new CharacterMenuInput(device);
        _wheel.AcceptsMouse = _input.IsKeyboard;
        _selectedRow = 0;
        _selectedId = null;

        // The last used character is first.
        if (Characters.Count > 0)
        {
            _selectedId = Characters[0].id;
        }

        SetState(State.Choosing);
    }

    // Called by CharacterMenu every frame.
    public void Tick()
    {
        if (!IsJoined) return;

        // The gamepad was unplugged.
        if (!_input.Device.added)
        {
            Leave();

            return;
        }

        switch (_state)
        {
            case State.Choosing:
                TickChoosing();
                break;
            case State.Naming:
                TickNaming();
                break;
            case State.Look:
                TickLook();
                break;
            case State.Ready:
                if (_input.Back)
                {
                    SetState(State.Choosing);
                }
                break;
        }
    }

    private void Leave()
    {
        SetState(State.Empty);
        _input = null;
    }

    private void SetState(State state)
    {
        StopTyping();

        _state = state;
        _deleteTime = 0f;
        _deleteLine.fillAmount = 0f;

        // The button that opened the list may still be held.
        _isDeleteBlocked = true;

        if (state == State.Empty || state == State.Choosing)
        {
            _character = null;
        }

        _joinPanel.SetActive(state == State.Empty);
        _choosePanel.SetActive(state == State.Choosing);
        _namePanel.SetActive(state == State.Naming || state == State.Look || state == State.Ready);
        _lookPanel.SetActive(state == State.Look);
        _readyPanel.SetActive(state == State.Ready);
        _letters.gameObject.SetActive(state == State.Naming && !_input.IsKeyboard);
        _model.gameObject.SetActive(state != State.Empty);

        ShowMessage(string.Empty, false);

        if (state == State.Choosing)
        {
            LetMouseSleep();
            RefreshCharacters();
        }
        else if (state == State.Naming)
        {
            StartNaming();
        }
        else if (state == State.Look)
        {
            SelectPart(_selectedPart);
        }

        if (state == State.Look || state == State.Ready)
        {
            _nameText.text = _character.name;
        }

        if (_character != null)
        {
            ShowOnModel(_character);
        }

        RefreshHints();
    }

    private void ShowOnModel(CharacterData character)
    {
        _model.SetHoodieColor(character.HoodieColor);
        _model.SetTrousersColor(character.TrousersColor);
        _model.SetSkinColor(_options.GetSkinTone(character.skinTone));
    }

    private void ShowMessage(string message, bool isError)
    {
        _messageText.text = message;

        if (isError)
        {
            _messageText.color = _errorColor;
        }
        else
        {
            _messageText.color = _messageColor;
        }
    }

    /*---Choosing a character---*/

    private bool IsNewRow(int row)
    {
        return row == Characters.Count;
    }

    // Without "New character" once the most characters are saved.
    private int GetRowCount()
    {
        return Mathf.Min(Characters.Count + 1, _options.maxCharacters);
    }

    // Also called after either player saves or deletes a character.
    public void RefreshCharacters()
    {
        if (_state != State.Choosing) return;

        int row = Characters.FindIndex(character => character.id == _selectedId);

        if (_selectedId == null)
        {
            row = Characters.Count;
        }
        else if (row < 0)
        {
            // The character was deleted, so the next one takes its place.
            row = _selectedRow;
        }

        SelectCharacter(Mathf.Clamp(row, 0, GetRowCount() - 1));
    }

    private void SelectCharacter(int selected)
    {
        if (selected != _selectedRow)
        {
            _deleteTime = 0f;
            _deleteLine.fillAmount = 0f;
            _isDeleteBlocked = true;
        }

        _selectedRow = selected;
        _selectedId = null;

        if (!IsNewRow(selected))
        {
            _selectedId = Characters[selected].id;
        }

        for (int i = 0; i < _characterRows.Length; i++)
        {
            _characterRows[i].gameObject.SetActive(i < GetRowCount());

            if (i >= GetRowCount()) continue;

            if (IsNewRow(i))
            {
                _characterRows[i].SetText("New character");
                _characterRows[i].SetState(i == _selectedRow, false);
            }
            else
            {
                _characterRows[i].SetText(Characters[i].name);
                _characterRows[i].SetState(i == _selectedRow, _menu.IsTaken(Characters[i], this));
            }
        }

        if (IsNewRow(_selectedRow))
        {
            ShowOnModel(CharacterData.CreateNew(_defaultHoodieColor, _options));
        }
        else
        {
            ShowOnModel(Characters[_selectedRow]);
        }

        RefreshHints();
    }

    private void TickChoosing()
    {
        int step = _input.GetStep(true).y;

        if (step != 0)
        {
            SelectCharacter((_selectedRow + step + GetRowCount()) % GetRowCount());
        }
        else
        {
            // The other player may have taken or freed a character.
            RefreshTakenRows();
        }

        if (_input.Back)
        {
            Leave();
        }
        else if (_input.Confirm)
        {
            ConfirmCharacter();
        }
        else if (!IsNewRow(_selectedRow) && !_menu.IsTaken(Characters[_selectedRow], this))
        {
            if (_input.Edit)
            {
                _character = Characters[_selectedRow].Copy();
                _selectedPart = HoodiePart;

                SetState(State.Look);
            }
            else
            {
                TickDelete();
            }
        }
    }

    private void RefreshTakenRows()
    {
        for (int i = 0; i < GetRowCount(); i++)
        {
            if (IsNewRow(i)) continue;

            _characterRows[i].SetState(i == _selectedRow, _menu.IsTaken(Characters[i], this));
        }
    }

    private void ConfirmCharacter()
    {
        if (IsNewRow(_selectedRow))
        {
            _character = CharacterData.CreateNew(_defaultHoodieColor, _options);
            _selectedPart = HoodiePart;

            SetState(State.Naming);
        }
        else if (!_menu.IsTaken(Characters[_selectedRow], this))
        {
            _character = Characters[_selectedRow].Copy();

            SetState(State.Ready);
        }
    }

    private void TickDelete()
    {
        if (!_input.DeleteHeld)
        {
            _isDeleteBlocked = false;
            _deleteTime = 0f;
        }
        else if (!_isDeleteBlocked)
        {
            _deleteTime += Time.unscaledDeltaTime;
        }

        _deleteLine.fillAmount = _deleteTime / _options.deleteHoldTime;

        if (_deleteTime < _options.deleteHoldTime) return;

        // The button has to be released before the next character can be deleted.
        _isDeleteBlocked = true;
        _deleteTime = 0f;
        _deleteLine.fillAmount = 0f;

        _menu.DeleteCharacter(Characters[_selectedRow]);
    }

    private void OnCharacterPointed(CharacterMenuRow row)
    {
        if (!IsMouseUsable(State.Choosing) || !IsMouseAwake()) return;

        int pointed = System.Array.IndexOf(_characterRows, row);

        if (pointed != _selectedRow)
        {
            SelectCharacter(pointed);
        }
    }

    // When the list opens, the mouse is still where the colour wheel was. It must not take the
    // selection away from the character that was just saved.
    private void LetMouseSleep()
    {
        _isMouseAwake = false;

        if (Mouse.current != null)
        {
            _mouseStart = Mouse.current.position.ReadValue();
        }
    }

    private bool IsMouseAwake()
    {
        if (!_isMouseAwake && Mouse.current != null)
        {
            float distance = (Mouse.current.position.ReadValue() - _mouseStart).magnitude;
            _isMouseAwake = distance > Screen.height * MouseWakeDistance;
        }

        return _isMouseAwake;
    }

    private void OnCharacterClicked(CharacterMenuRow row)
    {
        if (!IsMouseUsable(State.Choosing)) return;

        SelectCharacter(System.Array.IndexOf(_characterRows, row));
        ConfirmCharacter();
    }

    // The mouse belongs to the keyboard player and does nothing on the other half.
    private bool IsMouseUsable(State state)
    {
        return _state == state && _input.IsKeyboard;
    }

    /*---Name---*/

    private void StartNaming()
    {
        _writtenName = _character.name;

        if (_input.IsKeyboard)
        {
            _typingKeyboard = (Keyboard)_input.Device;
            _typingKeyboard.onTextInput += AddLetter;
        }
        else
        {
            _letters.ResetGrid();
            _letters.SetCapitals(_writtenName.Length == 0);
        }

        RefreshName();
    }

    private void StopTyping()
    {
        if (_typingKeyboard == null) return;

        _typingKeyboard.onTextInput -= AddLetter;
        _typingKeyboard = null;
    }

    private void TickNaming()
    {
        if (_input.Back)
        {
            CancelNaming();
        }
        else if (_input.NameDone)
        {
            FinishName();
        }
        else if (_input.Erase)
        {
            if (_writtenName.Length > 0)
            {
                _writtenName = _writtenName.Substring(0, _writtenName.Length - 1);
                RefreshName();
            }
        }
        else if (!_input.IsKeyboard)
        {
            TickLetters();
        }
    }

    private void TickLetters()
    {
        Vector2Int step = _input.GetStep(true);

        if (step != Vector2Int.zero)
        {
            _letters.Move(step);
        }

        if (_input.Capitals)
        {
            _letters.ToggleCapitals();
        }
        else if (_input.OtherLetters)
        {
            _letters.NextPage();
        }
        else if (_input.TypeSpace)
        {
            AddLetter(' ');
            _letters.SetCapitals(true);
        }
        else if (_input.Confirm)
        {
            AddLetter(_letters.Letter);
            _letters.SetCapitals(false);
        }
    }

    // Letters, digits, spaces and hyphens that the game's font has.
    private void AddLetter(char letter)
    {
        if (_writtenName.Length >= _options.maxNameLength) return;
        if (!char.IsLetterOrDigit(letter) && letter != ' ' && letter != '-') return;
        if (letter == ' ' && (_writtenName.Length == 0 || _writtenName.EndsWith(" "))) return;
        if (!_nameText.font.HasCharacter(letter)) return;

        _writtenName += letter;
        RefreshName();
    }

    private void RefreshName()
    {
        _nameText.text = _writtenName + "<color=#" + ColorUtility.ToHtmlStringRGB(_playerColor) + ">|</color>";

        ShowMessage("Name, " + _writtenName.Length + " of " + _options.maxNameLength + " letters", false);
    }

    private void FinishName()
    {
        string finishedName = _writtenName.Trim();

        if (finishedName.Length == 0)
        {
            ShowMessage("Write a name first", true);
        }
        else if (!_menu.IsNameFree(finishedName, _character.id, this))
        {
            ShowMessage("This name is already used", true);
        }
        else
        {
            _character.name = finishedName;

            SetState(State.Look);
        }
    }

    // A new character has no name to go back to.
    private void CancelNaming()
    {
        if (_character.name.Length == 0)
        {
            SetState(State.Choosing);
        }
        else
        {
            SetState(State.Look);
        }
    }

    /*---Look---*/

    private void TickLook()
    {
        // The left stick moves the marker on the wheel, so only the D-pad goes through the parts.
        Vector2Int step = _input.GetStep(_selectedPart == SkinPart);

        if (step.y != 0)
        {
            SelectPart((_selectedPart + step.y + _partRows.Length) % _partRows.Length);
        }
        else if (_selectedPart == SkinPart)
        {
            if (step.x != 0)
            {
                SelectSkin((_character.skinTone + step.x + _skinRows.Length) % _skinRows.Length);
            }
        }
        else
        {
            TickWheel();
        }

        if (_input.Back)
        {
            SetState(State.Choosing);
        }
        else if (_input.Rename)
        {
            SetState(State.Naming);
        }
        else if (_input.Confirm)
        {
            SaveCharacter();
        }
    }

    private void TickWheel()
    {
        Vector2 move = _input.WheelMove;
        float brightness = _input.BrightnessMove;

        if (move != Vector2.zero)
        {
            _wheel.MoveMarker(move * _options.wheelSpeed * Time.unscaledDeltaTime);
        }

        if (brightness != 0f)
        {
            _wheel.ChangeBrightness(brightness * _options.brightnessSpeed * Time.unscaledDeltaTime);
        }
    }

    private void SelectPart(int part)
    {
        _selectedPart = part;

        for (int i = 0; i < _partRows.Length; i++)
        {
            _partRows[i].SetState(i == part, false);
        }

        _wheel.gameObject.SetActive(part != SkinPart);
        _skinPanel.SetActive(part == SkinPart);

        if (part == HoodiePart)
        {
            _wheel.SetColor(_character.HoodieColor);
        }
        else if (part == TrousersPart)
        {
            _wheel.SetColor(_character.TrousersColor);
        }

        RefreshLook();
        RefreshHints();
    }

    private void SelectSkin(int tone)
    {
        _character.skinTone = tone;

        RefreshLook();
    }

    private void OnWheelChanged(Color color)
    {
        if (_state != State.Look) return;

        if (_selectedPart == HoodiePart)
        {
            _character.HoodieColor = color;
        }
        else if (_selectedPart == TrousersPart)
        {
            _character.TrousersColor = color;
        }

        RefreshLook();
    }

    private void RefreshLook()
    {
        _partRows[HoodiePart].SetColor(_character.HoodieColor);
        _partRows[TrousersPart].SetColor(_character.TrousersColor);
        _partRows[SkinPart].SetColor(_options.GetSkinTone(_character.skinTone));

        for (int i = 0; i < _skinRows.Length; i++)
        {
            _skinRows[i].SetState(i == _character.skinTone, false);
        }

        ShowOnModel(_character);
    }

    private void SaveCharacter()
    {
        if (!_menu.HasRoomFor(_character))
        {
            ShowMessage("There is no room for another character", true);

            return;
        }

        if (!_menu.SaveCharacter(_character))
        {
            ShowMessage("The character could not be saved", true);

            return;
        }

        _selectedId = _character.id;

        SetState(State.Choosing);
    }

    private void OnPartClicked(CharacterMenuRow row)
    {
        if (!IsMouseUsable(State.Look)) return;

        SelectPart(System.Array.IndexOf(_partRows, row));
    }

    private void OnSkinClicked(CharacterMenuRow row)
    {
        if (!IsMouseUsable(State.Look)) return;

        SelectSkin(System.Array.IndexOf(_skinRows, row));
    }

    /*---Hints---*/

    // The controls for the player's own device, as key and meaning in turn.
    private void RefreshHints()
    {
        if (_state == State.Empty)
        {
            _hintText.text = string.Empty;
        }
        else if (_state == State.Choosing)
        {
            RefreshChoosingHints();
        }
        else if (_state == State.Naming)
        {
            if (_input.IsKeyboard)
            {
                ShowHints("Enter", "Done", "Esc", "Back");
            }
            else
            {
                ShowHints("A", "Type", "X", "Erase", "Y", "Capitals", "LB", "Č Ř", "RB", "Space", "Start", "Done", "B", "Back");
            }
        }
        else if (_state == State.Look)
        {
            RefreshLookHints();
        }
        else
        {
            if (_input.IsKeyboard)
            {
                ShowHints("Esc", "Not ready");
            }
            else
            {
                ShowHints("B", "Not ready");
            }
        }
    }

    private void RefreshChoosingHints()
    {
        if (IsNewRow(_selectedRow))
        {
            if (_input.IsKeyboard)
            {
                ShowHints("W S", "Choose", "Space", "Create", "Esc", "Leave");
            }
            else
            {
                ShowHints("Left stick", "Choose", "A", "Create", "B", "Leave");
            }
        }
        else
        {
            if (_input.IsKeyboard)
            {
                ShowHints("W S", "Choose", "Space", "Ready", "F", "Edit", "Hold X", "Delete", "Esc", "Leave");
            }
            else
            {
                ShowHints("Left stick", "Choose", "A", "Ready", "X", "Edit", "Hold Y", "Delete", "B", "Leave");
            }
        }
    }

    private void RefreshLookHints()
    {
        if (_selectedPart == SkinPart)
        {
            if (_input.IsKeyboard)
            {
                ShowHints("A D", "Tone", "W S", "Part", "R", "Name", "Space", "Save", "Esc", "Back");
            }
            else
            {
                ShowHints("Left stick", "Tone and part", "Y", "Name", "A", "Save", "B", "Back");
            }
        }
        else
        {
            if (_input.IsKeyboard)
            {
                ShowHints("Mouse", "Colour", "W S", "Part", "R", "Name", "Space", "Save", "Esc", "Back");
            }
            else
            {
                ShowHints("Left stick", "Colour", "LT RT", "Brightness", "D-pad", "Part", "Y", "Name", "A", "Save", "B", "Back");
            }
        }
    }

    private void ShowHints(params string[] keysAndMeanings)
    {
        StringBuilder text = new StringBuilder();

        for (int i = 0; i < keysAndMeanings.Length; i += 2)
        {
            if (i > 0)
            {
                text.Append("    ");
            }

            text.Append("<color=#ECE9E2>").Append(keysAndMeanings[i]).Append("</color> ").Append(keysAndMeanings[i + 1]);
        }

        _hintText.text = text.ToString();
    }
}
