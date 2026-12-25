using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

// GDD 6.7: one player's half of the stash screen, with the loadout and the character's stash.
public class StashUI : MonoBehaviour, IInventoryScreen
{
    [SerializeField]
    private InventoryManager _inventoryManager;
    // Turned off in the scene. Turned on once it has the player's own device.
    [SerializeField]
    private MultiplayerEventSystem _eventSystem;
    [SerializeField]
    private InputSystemUIInputModule _inputModule;
    [SerializeField]
    private InputActionAsset _actions;

    [Header("--SLOTS--")]

    [SerializeField]
    private InventoryUISlot _slotPrefab;
    [SerializeField]
    private InventoryUISlot _weaponSlotPrefab;
    [SerializeField]
    private InventoryUISlot _attachmentSlotPrefab;

    [SerializeField]
    private Transform _backpackContainer;
    [SerializeField]
    private Transform _weaponContainer;
    // One per weapon slot.
    [SerializeField]
    private List<Transform> _attachmentContainers = new List<Transform>();
    [SerializeField]
    private RectTransform _stashContainer;
    [SerializeField]
    private RectTransform _stashViewport;

    // In the order of the AttachmentSlot enum.
    [SerializeField]
    private List<Sprite> _attachmentSymbols = new List<Sprite>();

    [SerializeField]
    private StashFilterTab[] _filterTabs;

    [Header("--TEXTS--")]

    [SerializeField]
    private TMP_Text _nameText;
    [SerializeField]
    private TMP_Text _loadoutCount;
    [SerializeField]
    private TMP_Text _stashCount;
    [SerializeField]
    private TMP_Text _detailName;
    // For the rarity after the item name.
    [SerializeField]
    private RarityColors _rarityColors;
    [SerializeField]
    private TMP_Text _detailStack;
    [SerializeField]
    private TMP_Text _detailDescription;
    [SerializeField]
    private TMP_Text _controlsText;
    [SerializeField]
    private TMP_Text _messageText;

    [Header("--READY--")]

    // Dimmed and locked while the player is ready.
    [SerializeField]
    private CanvasGroup _content;
    [SerializeField]
    private float _readyAlpha = 0.35f;
    [SerializeField]
    private GameObject _readyText;
    // Fills while Ready is held.
    [SerializeField]
    private RectTransform _readyLine;
    [SerializeField]
    private GameObject _readyTrack;
    [SerializeField]
    private float _readyHoldTime = 0.5f;

    // GDD 6.7: Equip, Repair, Give and Recycle.
    [SerializeField]
    private StashItemMenu _itemMenu;

    [Header("--BACK--")]

    // Takes the place of the whole half while the player waits for the other one to go back too.
    [SerializeField]
    private GameObject _backArrow;
    [SerializeField]
    private TMP_Text _backControlsText;

    [Header("--COLORS--")]

    [SerializeField]
    private Color _playerColor = Color.white;
    [SerializeField]
    private Color _textColor = Color.white;
    [SerializeField]
    private Color _dimColor = Color.gray;
    [SerializeField]
    private Color _dangerColor = Color.red;

    [SerializeField]
    private float _messageTime = 2f;

    private readonly List<InventoryUISlot> _backpackSlots = new List<InventoryUISlot>();
    private readonly List<InventoryUISlot> _weaponSlots = new List<InventoryUISlot>();
    private readonly List<InventoryUISlot> _attachmentSlots = new List<InventoryUISlot>();
    private readonly List<InventoryUISlot> _stashSlots = new List<InventoryUISlot>();

    // Saved items this version of the game does not know. Kept, so they are not lost.
    private readonly List<SavedItem> _unknownItems = new List<SavedItem>();

    private StashMenu _menu;
    private SessionPlayer _player;
    private StashInput _input;
    private InputActionAsset _ownActions;
    private string _partnerName;

    private StashFilter _filter = StashFilter.All;
    private InventoryUISlot _selectedSlot;

    private bool _isDirty;
    private float _readyHeldTime;
    // Ready has to be let go before it counts again.
    private bool _isReadyBlocked = true;
    private float _messageEnd;

    public bool IsUsed
    {
        get { return _player != null; }
    }

    public bool IsReady { get; private set; }

    // The player asked to go back to the character creator. StashMenu waits until everyone does.
    public bool WantsBack { get; private set; }

    // Ready, going back or choosing in the item menu: items cannot be moved.
    private bool IsLocked
    {
        get { return IsReady || WantsBack || _itemMenu.IsOpen; }
    }

    public bool HasUnsavedChanges { get; private set; }

    public Transform DragLayer
    {
        get { return transform; }
    }

    public void Setup(StashMenu menu, SessionPlayer player, string partnerName, ItemDatabase database)
    {
        _menu = menu;
        _player = player;
        _partnerName = partnerName;
        _input = new StashInput(player.device);

        _nameText.text = player.character.name;
        _messageText.text = string.Empty;

        LoadItems(database);
        CreateSlots();

        foreach (StashFilterTab tab in _filterTabs)
        {
            tab.OnClicked += SetFilter;
        }

        _itemMenu.OnChosen += ChooseAction;
        _itemMenu.OnClickedOutside += CloseItemMenu;

        _inventoryManager.OnInventoryChange += OnItemsChanged;
        _inventoryManager.OnHeldItemChange += UpdateBlockedSlots;

        SetFilter(StashFilter.All);
        SetReady(false);
        StartInput();

        _eventSystem.SetSelectedGameObject(_stashSlots[0].gameObject);
    }

    private void OnDestroy()
    {
        _inventoryManager.OnInventoryChange -= OnItemsChanged;
        _inventoryManager.OnHeldItemChange -= UpdateBlockedSlots;

        if (_ownActions != null)
        {
            Destroy(_ownActions);
        }
    }

    // The player's own copy of the actions listens only to their own device.
    private void StartInput()
    {
        List<InputDevice> devices = new List<InputDevice>();
        devices.Add(_player.device);

        if (_input.IsKeyboard && Mouse.current != null)
        {
            devices.Add(Mouse.current);
        }

        _ownActions = Instantiate(_actions);
        _ownActions.devices = devices.ToArray();

        _inputModule.actionsAsset = _ownActions;
        _eventSystem.playerRoot = gameObject;
        _eventSystem.gameObject.SetActive(true);
    }

    /*---Saved items---*/

    private void LoadItems(ItemDatabase database)
    {
        CharacterData character = _player.character;

        LoadList(character.loadoutWeapons, _inventoryManager.weaponSlots, database);
        LoadList(character.loadoutBackpack, _inventoryManager.inventory, database);
        LoadList(character.stash, _inventoryManager.stash, database);
    }

    private void LoadList(List<SavedItem> savedItems, List<InventoryItem> items, ItemDatabase database)
    {
        items.Clear();

        foreach (SavedItem savedItem in savedItems)
        {
            InventoryItem item = savedItem.ToItem(database);

            if (item != null)
            {
                items.Add(item);
            }
            else
            {
                Debug.LogWarning("Unknown item in the save of " + _player.character.name + ": " + savedItem.itemId);

                _unknownItems.Add(savedItem);
            }
        }
    }

    public void Save()
    {
        CharacterData character = _player.character;

        character.loadoutWeapons = ToSaved(_inventoryManager.weaponSlots);
        character.loadoutBackpack = ToSaved(_inventoryManager.inventory);
        character.stash = ToSaved(_inventoryManager.stash);
        character.stash.AddRange(_unknownItems);

        HasUnsavedChanges = false;

        if (!CharacterStorage.Save(character))
        {
            ShowMessage("Could not be saved");
        }
    }

    private static List<SavedItem> ToSaved(List<InventoryItem> items)
    {
        List<SavedItem> savedItems = new List<SavedItem>();

        foreach (InventoryItem item in items)
        {
            savedItems.Add(SavedItem.FromItem(item));
        }

        return savedItems;
    }

    /*---Input---*/

    public void Tick()
    {
        UpdateMessage();

        if (_itemMenu.IsOpen)
        {
            if (_input.Back || _input.ItemMenu)
            {
                CloseItemMenu();
            }

            return;
        }

        if (_input.Back)
        {
            if (IsReady)
            {
                SetReady(false);
            }
            else if (_inventoryManager.IsPicking)
            {
                _inventoryManager.CancelPick();
            }
            else
            {
                SetWantsBack(!WantsBack);
            }

            return;
        }

        if (IsLocked) return;

        UpdateReadyHold();

        if (IsReady) return;

        if (_input.StoreAll)
        {
            StoreAll();
        }

        if (_input.ItemMenu && HasSelectedSlot())
        {
            OpenItemMenu(_selectedSlot);

            return;
        }

        // An item in hand is placed or put back first.
        if (_input.MoveToOtherSide && HasSelectedSlot() && !_inventoryManager.IsPicking)
        {
            MoveToOtherSide(_selectedSlot);
        }

        int filterStep = _input.FilterStep;

        if (filterStep != 0)
        {
            int filterCount = Enum.GetValues(typeof(StashFilter)).Length;

            SetFilter((StashFilter)(((int)_filter + filterStep + filterCount) % filterCount));
        }
    }

    private void UpdateReadyHold()
    {
        if (!_input.ReadyHeld)
        {
            _isReadyBlocked = false;
            _readyHeldTime = 0f;
        }
        else if (!_isReadyBlocked)
        {
            _readyHeldTime += Time.unscaledDeltaTime;
        }

        ShowReadyLine(_readyHeldTime / _readyHoldTime);

        if (_readyHeldTime >= _readyHoldTime)
        {
            SetReady(true);
        }
    }

    private void SetReady(bool isReady)
    {
        IsReady = isReady;

        ShowState();
    }

    private void SetWantsBack(bool wantsBack)
    {
        WantsBack = wantsBack;

        ShowState();
    }

    // Normal, ready (dimmed) or going back (only the arrow is left).
    private void ShowState()
    {
        _isReadyBlocked = true;
        _readyHeldTime = 0f;

        _inventoryManager.CancelPick();

        _content.interactable = !IsLocked;
        _content.blocksRaycasts = !IsLocked;
        _readyText.SetActive(IsReady);

        // A player who is alone leaves at once.
        bool isArrowShown = WantsBack && _partnerName != string.Empty;

        _backArrow.SetActive(isArrowShown);
        _controlsText.gameObject.SetActive(!isArrowShown);
        _readyTrack.SetActive(!isArrowShown);

        if (isArrowShown)
        {
            _content.alpha = 0f;
        }
        else if (IsReady)
        {
            _content.alpha = _readyAlpha;
        }
        else
        {
            _content.alpha = 1f;
        }

        if (IsReady)
        {
            ShowReadyLine(1f);
        }
        else
        {
            ShowReadyLine(0f);
        }

        UpdateControls();

        if (_eventSystem.gameObject.activeSelf)
        {
            SelectAgain();
        }
    }

    private void ShowReadyLine(float progress)
    {
        _readyLine.anchorMax = new Vector2(Mathf.Clamp01(progress), 1f);
    }

    /*---Moving items---*/

    public void MoveBetweenSlots(InventoryUISlot from, InventoryUISlot to)
    {
        if (IsLocked) return;

        _inventoryManager.CancelPick();
        _inventoryManager.MoveBetweenSlots(from, to);
    }

    public void HoldItem(InventoryItem item)
    {
        _inventoryManager.HoldItem(item);
    }

    public void ClickSlot(InventoryUISlot slot)
    {
        MoveToOtherSide(slot);
    }

    // The first press grabs the item, the second one places it.
    public void SubmitSlot(InventoryUISlot slot)
    {
        if (IsLocked) return;

        _inventoryManager.PickSlot(slot);
    }

    // Stash to loadout, or loadout to stash.
    private void MoveToOtherSide(InventoryUISlot slot)
    {
        if (IsLocked || slot.Item == null) return;

        _inventoryManager.CancelPick();

        if (slot.slotType == InventorySlotType.Stash)
        {
            if (!_inventoryManager.TakeFromStash(slot.slotIndex))
            {
                ShowMessage("No room in your loadout");
            }

            return;
        }

        if (!_inventoryManager.StoreInStash(slot))
        {
            ShowMessage("No room");
        }
    }

    private void StoreAll()
    {
        _inventoryManager.CancelPick();

        if (!_inventoryManager.StoreAllInStash())
        {
            ShowMessage("No room in your stash");
        }
    }

    /*---Item menu---*/

    public void OpenItemMenu(InventoryUISlot slot)
    {
        if (IsLocked || slot.Item == null) return;

        SelectSlot(slot);

        _itemMenu.Open(slot);

        ShowState();

        bool isInStash = slot.slotType == InventorySlotType.Stash;

        if (isInStash)
        {
            _itemMenu.ShowOption(StashItemAction.Equip, "Equip", _inventoryManager.CanEquip(slot.slotIndex));
        }
        else
        {
            _itemMenu.ShowOption(StashItemAction.Equip, "Unequip", _inventoryManager.HasRoomInStash(slot.Item.itemData));
        }

        // Not in the game yet, see GDD 3.8.
        if (slot.Item.itemData is WeaponData)
        {
            _itemMenu.ShowOption(StashItemAction.Repair, "Repair", false);
        }

        if (_partnerName != string.Empty)
        {
            // A fitted attachment goes with its weapon.
            _itemMenu.ShowOption(StashItemAction.Give, "Give to " + _partnerName, slot.slotType != InventorySlotType.Attachment);
        }

        // Not in the game yet.
        _itemMenu.ShowOption(StashItemAction.Recycle, "Recycle", false);

        _itemMenu.Finish(_eventSystem);

        // The item the menu belongs to stays marked.
        slot.SetSelected(true);
    }

    private void CloseItemMenu()
    {
        if (!_itemMenu.IsOpen) return;

        _itemMenu.Slot.SetSelected(false);
        _itemMenu.Close();

        ShowState();
    }

    private void ChooseAction(StashItemAction action)
    {
        InventoryUISlot slot = _itemMenu.Slot;

        CloseItemMenu();

        if (slot == null || slot.Item == null) return;

        switch (action)
        {
            case StashItemAction.Equip:
                Equip(slot);
                break;
            case StashItemAction.Give:
                _menu.Give(this, slot);
                break;
        }
    }

    private void Equip(InventoryUISlot slot)
    {
        if (slot.slotType != InventorySlotType.Stash)
        {
            MoveToOtherSide(slot);

            return;
        }

        if (!_inventoryManager.Equip(slot.slotIndex))
        {
            ShowMessage("No room in your loadout");
        }
    }

    // Called by StashMenu. False when nothing was given.
    public bool GiveItem(InventoryUISlot slot, StashUI receiver)
    {
        // A fitted attachment goes with its weapon.
        if (!HasSelectedSlot() || slot.Item == null || slot.slotType == InventorySlotType.Attachment) return false;

        string itemName = slot.Item.itemData.itemName;
        int amountBefore = slot.Item.amount;

        bool isWholeGiven = _inventoryManager.GiveTo(slot, receiver._inventoryManager);

        if (!isWholeGiven && slot.Item.amount == amountBefore)
        {
            ShowMessage("No room in the stash of " + _partnerName);

            return false;
        }

        receiver.ShowMessage(_player.character.name + " gave you: " + itemName);

        return true;
    }

    private void OnItemsChanged()
    {
        _isDirty = true;
        HasUnsavedChanges = true;
    }

    private void LateUpdate()
    {
        if (_isDirty)
        {
            UpdateUI();
        }
    }

    /*---Slots---*/

    private void CreateSlots()
    {
        for (int i = 0; i < _inventoryManager.inventorySize; i++)
        {
            CreateSlot(_slotPrefab, _backpackContainer, InventorySlotType.Normal, i, _backpackSlots);
        }

        for (int i = 0; i < _inventoryManager.weaponSlotsSize; i++)
        {
            CreateSlot(_weaponSlotPrefab, _weaponContainer, InventorySlotType.Weapon, i, _weaponSlots);

            foreach (AttachmentSlot attachmentSlot in Enum.GetValues(typeof(AttachmentSlot)))
            {
                InventoryUISlot slot = CreateSlot(_attachmentSlotPrefab, _attachmentContainers[i], InventorySlotType.Attachment, i, _attachmentSlots);
                slot.attachmentSlot = attachmentSlot;
                slot.SetEmptySymbol(_attachmentSymbols[(int)attachmentSlot]);
            }
        }

        for (int i = 0; i < _inventoryManager.stashSize; i++)
        {
            CreateSlot(_slotPrefab, _stashContainer, InventorySlotType.Stash, i, _stashSlots);
        }
    }

    private InventoryUISlot CreateSlot(InventoryUISlot prefab, Transform container, InventorySlotType type, int index, List<InventoryUISlot> list)
    {
        InventoryUISlot slot = Instantiate(prefab, container);
        slot.slotIndex = index;
        slot.slotType = type;
        slot.SetAccentColor(_playerColor);
        slot.OnSelected += SelectSlot;
        list.Add(slot);

        // Set only on the selected slot, see UpdateNavigation.
        ClearNavigation(slot);

        return slot;
    }

    private void UpdateUI()
    {
        _isDirty = false;

        for (int i = 0; i < _backpackSlots.Count; i++)
        {
            ShowItem(_backpackSlots[i], GetItem(_inventoryManager.inventory, i));
        }

        for (int i = 0; i < _weaponSlots.Count; i++)
        {
            InventoryItem weapon = GetItem(_inventoryManager.weaponSlots, i);

            _weaponSlots[i].SetSlot(weapon);

            if (weapon != null)
            {
                _weaponSlots[i].SetWeaponState(GetWeaponState(weapon), true);
            }
        }

        UpdateBlockedSlots();
        UpdateAttachmentSlots();
        UpdateStashSlots();

        _loadoutCount.text = _inventoryManager.inventory.Count + "/" + _inventoryManager.inventorySize;
        _stashCount.text = _inventoryManager.stash.Count + "/" + _inventoryManager.stashSize;

        // The new positions are needed to find the neighbours of the selected slot.
        LayoutRebuilder.ForceRebuildLayoutImmediate(_stashContainer);

        if (_eventSystem.gameObject.activeSelf && !IsLocked && _selectedSlot != null && !_selectedSlot.gameObject.activeSelf)
        {
            SelectAgain();
        }

        SelectSlot(_selectedSlot);
    }

    private static InventoryItem GetItem(List<InventoryItem> items, int index)
    {
        if (index >= items.Count) return null;

        return items[index];
    }

    private void ShowItem(InventoryUISlot slot, InventoryItem item)
    {
        slot.SetSlot(item);

        // A weapon shows its durability, the amount would always be 1.
        if (item != null && item.itemData is WeaponData)
        {
            slot.SetQuantityText(GetDurabilityText(item));
        }
    }

    // GDD 3.7: the attachment slots of a weapon that cannot take the grabbed attachment are red.
    private void UpdateBlockedSlots()
    {
        foreach (InventoryUISlot slot in _attachmentSlots)
        {
            slot.SetBlocked(_inventoryManager.IsBlockedForHeldItem(slot.slotIndex));
        }
    }

    // Only the slots the weapon really has are shown.
    private void UpdateAttachmentSlots()
    {
        foreach (InventoryUISlot slot in _attachmentSlots)
        {
            InventoryItem weapon = GetItem(_inventoryManager.weaponSlots, slot.slotIndex);

            bool hasSlot = weapon != null
                && weapon.itemData is WeaponData weaponData
                && weaponData.attachmentSlots.Contains(slot.attachmentSlot);

            slot.gameObject.SetActive(hasSlot);

            if (!hasSlot) continue;

            AttachmentData attachment = weapon.GetAttachment(slot.attachmentSlot);

            if (attachment == null)
            {
                slot.ClearSlot();
            }
            else
            {
                slot.SetSlot(new InventoryItem(attachment, 1));
            }
        }
    }

    // The items that match the filter, then the free slots.
    private void UpdateStashSlots()
    {
        List<InventoryItem> stash = _inventoryManager.stash;
        int used = 0;

        for (int i = 0; i < stash.Count && used < _stashSlots.Count; i++)
        {
            if (!StashFilterTab.Matches(_filter, stash[i].itemData)) continue;

            _stashSlots[used].gameObject.SetActive(true);
            _stashSlots[used].slotIndex = i;
            ShowItem(_stashSlots[used], stash[i]);
            used++;
        }

        int shown = used + Mathf.Max(0, _inventoryManager.stashSize - stash.Count);

        for (int i = used; i < _stashSlots.Count; i++)
        {
            _stashSlots[i].gameObject.SetActive(i < shown);
            _stashSlots[i].slotIndex = stash.Count;
            _stashSlots[i].ClearSlot();
        }
    }

    private void SetFilter(StashFilter filter)
    {
        if (IsLocked) return;

        _filter = filter;

        _inventoryManager.CancelPick();
        _stashContainer.anchoredPosition = Vector2.zero;

        foreach (StashFilterTab tab in _filterTabs)
        {
            tab.SetActiveFilter(tab.filter == filter, _textColor, _dimColor);
        }

        // The list starts from the top again, with its first slot selected.
        _selectedSlot = _stashSlots[0];

        UpdateUI();

        if (_eventSystem.gameObject.activeSelf)
        {
            SelectAgain();
        }
    }

    /*---Selected slot---*/

    private bool HasSelectedSlot()
    {
        return _selectedSlot != null && _selectedSlot.gameObject.activeInHierarchy;
    }

    private void SelectAgain()
    {
        InventoryUISlot slot = _selectedSlot;

        if (!HasSelectedSlot())
        {
            slot = _stashSlots[0];

            if (!slot.gameObject.activeSelf)
            {
                slot = _backpackSlots[0];
            }
        }

        if (IsLocked)
        {
            _eventSystem.SetSelectedGameObject(null);
        }
        else
        {
            _eventSystem.SetSelectedGameObject(slot.gameObject);
        }
    }

    private void SelectSlot(InventoryUISlot slot)
    {
        if (_selectedSlot != null && _selectedSlot != slot)
        {
            ClearNavigation(_selectedSlot);
        }

        _selectedSlot = slot;

        ShowDetails();

        if (slot == null) return;

        ScrollTo(slot);
        UpdateNavigation(slot);
    }

    private static void ClearNavigation(InventoryUISlot slot)
    {
        Navigation navigation = new Navigation();
        navigation.mode = Navigation.Mode.None;

        slot.GetComponent<Selectable>().navigation = navigation;
    }

    private void UpdateNavigation(InventoryUISlot slot)
    {
        Navigation navigation = new Navigation();
        navigation.mode = Navigation.Mode.Explicit;
        navigation.selectOnUp = FindNeighbour(slot, Vector2.up);
        navigation.selectOnDown = FindNeighbour(slot, Vector2.down);
        navigation.selectOnLeft = FindNeighbour(slot, Vector2.left);
        navigation.selectOnRight = FindNeighbour(slot, Vector2.right);

        slot.GetComponent<Selectable>().navigation = navigation;
    }

    // The closest slot of this player in a direction. Up and down stay in the stash or in the loadout.
    private Selectable FindNeighbour(InventoryUISlot from, Vector2 direction)
    {
        Vector2 start = GetPosition(from);
        InventoryUISlot best = null;
        float bestDistance = float.MaxValue;

        foreach (List<InventoryUISlot> list in new[] { _weaponSlots, _attachmentSlots, _backpackSlots, _stashSlots })
        {
            foreach (InventoryUISlot slot in list)
            {
                if (slot == from || !slot.gameObject.activeSelf) continue;

                bool isSameSide = (slot.slotType == InventorySlotType.Stash) == (from.slotType == InventorySlotType.Stash);

                if (direction.y != 0f && !isSameSide) continue;

                Vector2 way = GetPosition(slot) - start;
                float along = Vector2.Dot(way, direction);
                float across = Mathf.Abs(Vector2.Dot(way, new Vector2(direction.y, direction.x)));

                // The slots of one line differ a little in height.
                if (along < 15f) continue;
                if (direction.x != 0f && isSameSide && across > 60f) continue;

                float distance = along + across * 3f;

                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    best = slot;
                }
            }
        }

        if (best == null) return null;

        return best.GetComponent<Selectable>();
    }

    // Middle of the icon, in the units of this half.
    private Vector2 GetPosition(InventoryUISlot slot)
    {
        RectTransform rect = (RectTransform)slot.transform;
        Vector2 middle = new Vector2(Mathf.Min(rect.rect.width, 148f) * 0.5f, -rect.rect.height * 0.5f);

        return transform.InverseTransformPoint(rect.TransformPoint(middle));
    }

    // Keeps the selected slot in view. Not under the mouse, or the list would move away from it.
    private void ScrollTo(InventoryUISlot slot)
    {
        if (slot.slotType != InventorySlotType.Stash) return;

        RectTransform rect = (RectTransform)slot.transform;

        if (_input.IsKeyboard && Mouse.current != null
            && RectTransformUtility.RectangleContainsScreenPoint(rect, Mouse.current.position.ReadValue())) return;

        float top = -rect.anchoredPosition.y;
        float bottom = top + rect.rect.height;
        Vector2 position = _stashContainer.anchoredPosition;

        if (top < position.y)
        {
            position.y = top;
        }
        else if (bottom > position.y + _stashViewport.rect.height)
        {
            position.y = bottom - _stashViewport.rect.height;
        }

        _stashContainer.anchoredPosition = position;
    }

    /*---Texts---*/

    private void ShowDetails()
    {
        if (_selectedSlot == null || _selectedSlot.Item == null)
        {
            _detailName.text = string.Empty;
            _detailStack.text = string.Empty;
            _detailDescription.text = string.Empty;

            return;
        }

        InventoryItem item = _selectedSlot.Item;

        _detailName.text = _rarityColors.GetNameWithDetails(item.itemData, _dimColor);
        _detailDescription.text = item.itemData.description;

        if (item.itemData is WeaponData)
        {
            _detailStack.text = GetDurabilityText(item);
        }
        else if (item.itemData.stackSize > 1)
        {
            _detailStack.text = item.amount + "/" + item.itemData.stackSize;
        }
        else
        {
            _detailStack.text = string.Empty;
        }
    }

    // GDD 6.2: rounds as "28/35" and durability in percent.
    private string GetWeaponState(InventoryItem weapon)
    {
        int magazineSize = weapon.GetMagazineSize();
        string rounds = weapon.currentAmmo.ToString();

        if (PlayerHUD.IsLowMagazine(weapon.currentAmmo, magazineSize))
        {
            rounds = Colored(rounds, _dangerColor);
        }

        return rounds + Colored("/" + magazineSize, _dimColor) + "   " + GetDurabilityText(weapon);
    }

    private string GetDurabilityText(InventoryItem weapon)
    {
        string text = weapon.durability + "%";

        if (weapon.itemData is WeaponData weaponData && weaponData.IsWorn(weapon.durability))
        {
            return Colored(text, _dangerColor);
        }

        return text;
    }

    private static string Colored(string text, Color color)
    {
        return "<color=#" + ColorUtility.ToHtmlStringRGB(color) + ">" + text + "</color>";
    }

    private void UpdateControls()
    {
        _backControlsText.text = GetControl("Esc", "B", "Stay").TrimEnd();

        if (IsReady)
        {
            _controlsText.text = GetControl("Esc", "B", "Not ready");

            return;
        }

        string controls = GetControl("Click", "RS", "Move");

        if (_input.IsKeyboard)
        {
            controls += GetControl("Drag", string.Empty, "Place");
        }
        else
        {
            controls = GetControl(string.Empty, "A", "Grab") + controls;
        }

        controls += GetControl("R", "X", "Store all");

        // The keyboard player clicks the filters.
        if (!_input.IsKeyboard)
        {
            controls += GetControl(string.Empty, "LB/RB", "Filter");
        }

        controls += GetControl("Right click", "Y", "Options");

        controls += GetControl("Hold Space", "Hold Start", "Ready") + GetControl("Esc", "B", "Back");

        _controlsText.text = controls;
    }

    private string GetControl(string key, string button, string description)
    {
        string text = button;

        if (_input.IsKeyboard)
        {
            text = key;
        }

        return Colored(text, _textColor) + " " + description + "    ";
    }

    private void ShowMessage(string message)
    {
        _messageText.text = message;
        _messageEnd = Time.unscaledTime + _messageTime;
    }

    private void UpdateMessage()
    {
        if (_messageText.text != string.Empty && Time.unscaledTime >= _messageEnd)
        {
            _messageText.text = string.Empty;
        }
    }
}
