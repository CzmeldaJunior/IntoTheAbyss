using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

// GDD 6.2: the inventory screen of one player, with the Backpack and Status tabs.
public class InventoryUI : MonoBehaviour, IInventoryScreen
{
    [SerializeField]
    private MultiplayerEventSystem _eventSystem;
    [SerializeField]
    private InventoryManager _inventoryManager;
    [SerializeField]
    private WeaponController _weaponController;
    [SerializeField]
    private PlayerInput _player;
    [SerializeField]
    private ContainerSearcher _containerSearcher;

    // Only to read the player's own key bindings.
    [SerializeField]
    private UnityEngine.InputSystem.PlayerInput _input;

    [Header("--TABS--")]

    [SerializeField]
    private GameObject _backpackTab;
    [SerializeField]
    private GameObject _statusTab;
    [SerializeField]
    private TMP_Text _backpackTitle;
    [SerializeField]
    private TMP_Text _statusTitle;
    [SerializeField]
    private GameObject _backpackTitleLine;
    [SerializeField]
    private GameObject _statusTitleLine;
    [SerializeField]
    private TMP_Text _previousTabKey;
    [SerializeField]
    private TMP_Text _nextTabKey;

    [Header("--SLOTS--")]

    [SerializeField]
    private InventoryUISlot _UIslot;
    [SerializeField]
    private InventoryUISlot _UIWeaponSlot;
    // GDD 3.7: one container per weapon slot, filled with one small slot per attachment slot.
    [SerializeField]
    private InventoryUISlot _UIAttachmentSlot;

    [SerializeField]
    private GameObject _UISlotContainer;
    [SerializeField]
    private GameObject _UIweaponSlotContainer;
    [SerializeField]
    private List<GameObject> _UIattachmentSlotContainers = new List<GameObject>();

    // In the order of the AttachmentSlot enum.
    [SerializeField]
    private List<Sprite> _attachmentSymbols = new List<Sprite>();

    [Header("--LOOT CONTAINER (GDD 4.12)--")]

    // Above the weapons, shown only while a loot container is open.
    [SerializeField]
    private GameObject _containerRoot;
    [SerializeField]
    private TMP_Text _containerName;
    [SerializeField]
    private GameObject _UIcontainerSlotContainer;
    // Everything below the container row, moved down to make room for it.
    [SerializeField]
    private List<RectTransform> _movedByContainer = new List<RectTransform>();
    [SerializeField]
    private float _containerRowHeight = 140f;

    [Header("--SELECTED ITEM--")]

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

    [Header("--STATUS TAB--")]

    [SerializeField]
    private TMP_Text _healthText;
    [SerializeField]
    private TMP_Text _maxHealthText;
    [SerializeField]
    private RectTransform _healthLine;

    [Header("--COLORS--")]

    [SerializeField]
    private Color _playerColor = Color.white;
    [SerializeField]
    private Color _textColor = Color.white;
    [SerializeField]
    private Color _dimColor = Color.gray;
    [SerializeField]
    private Color _dangerColor = Color.red;

    private List<InventoryUISlot> _inventoryUIslots = new List<InventoryUISlot>();
    private List<InventoryUISlot> _weaponUIslots = new List<InventoryUISlot>();
    private List<InventoryUISlot> _attachmentUIslots = new List<InventoryUISlot>();
    private List<InventoryUISlot> _containerUIslots = new List<InventoryUISlot>();

    private bool _isMovedByContainer;

    private InventoryUISlot _selectedSlot;

    // Refreshed in LateUpdate, after the weapon scripts have handled the same event.
    private bool _isDirty;

    private void Awake()
    {
        InitializateSlots();
    }

    private void OnEnable()
    {
        _inventoryManager.OnInventoryChange += SetDirty;
        _inventoryManager.OnHeldItemChange += UpdateBlockedSlots;
        _player.OnHealthChanged += SetDirty;
        _containerSearcher.OnSlotRevealed += SetDirty;

        ShowContainerRow();
        UpdateKeys();
        ShowTab(false);
        UpdateUI();
    }

    private void OnDisable()
    {
        _inventoryManager.OnInventoryChange -= SetDirty;
        _inventoryManager.OnHeldItemChange -= UpdateBlockedSlots;
        _player.OnHealthChanged -= SetDirty;
        _containerSearcher.OnSlotRevealed -= SetDirty;

        _inventoryManager.CancelPick();
    }

    public Transform DragLayer
    {
        get { return transform; }
    }

    public void MoveBetweenSlots(InventoryUISlot from, InventoryUISlot to)
    {
        _inventoryManager.MoveBetweenSlots(from, to);
    }

    public void HoldItem(InventoryItem item)
    {
        _inventoryManager.HoldItem(item);
    }

    // GDD 4.12: a click takes the item out of a loot container.
    public void ClickSlot(InventoryUISlot slot)
    {
        if (slot.slotType != InventorySlotType.Container) return;

        _inventoryManager.TakeFromContainer(slot.slotIndex);
    }

    // GDD 6.7: only the stash has an item menu.
    public void OpenItemMenu(InventoryUISlot slot)
    {
    }

    public void SubmitSlot(InventoryUISlot slot)
    {
        _inventoryManager.PickSlot(slot);
    }

    private void SetDirty()
    {
        _isDirty = true;
    }

    private void LateUpdate()
    {
        if (_isDirty)
        {
            UpdateUI();
        }

        UpdateHiddenSlots();
    }

    private void InitializateSlots()
    {
        for (int i = 0; i < _inventoryManager.inventorySize; i++)
        {
            CreateSlot(_UIslot, _UISlotContainer, InventorySlotType.Normal, i, _inventoryUIslots);
        }

        for (int i = 0; i < _inventoryManager.weaponSlotsSize; i++)
        {
            CreateSlot(_UIWeaponSlot, _UIweaponSlotContainer, InventorySlotType.Weapon, i, _weaponUIslots);

            CreateAttachmentSlots(i);
        }

        for (int i = 0; i < LootContainer.SlotCount; i++)
        {
            CreateSlot(_UIslot, _UIcontainerSlotContainer, InventorySlotType.Container, i, _containerUIslots);
        }
    }

    // GDD 4.12: call before the inventory opens. Null = no container.
    public void OpenContainer(LootContainer container)
    {
        _inventoryManager.SetOpenContainer(container);
    }

    private void ShowContainerRow()
    {
        LootContainer container = _inventoryManager.OpenContainer;
        bool hasContainer = container != null;

        _containerRoot.SetActive(hasContainer);

        if (hasContainer)
        {
            _containerName.text = container.Data.containerName;
        }

        if (hasContainer == _isMovedByContainer) return;

        _isMovedByContainer = hasContainer;

        Vector2 move = new Vector2(0f, _containerRowHeight);

        if (hasContainer)
        {
            move = -move;
        }

        foreach (RectTransform rect in _movedByContainer)
        {
            rect.anchoredPosition += move;
        }
    }

    private void UpdateContainerSlots()
    {
        LootContainer container = _inventoryManager.OpenContainer;

        for (int i = 0; i < _containerUIslots.Count; i++)
        {
            if (container != null && !container.IsHidden(i))
            {
                _containerUIslots[i].SetSlot(container.GetItem(i));
            }
            else
            {
                _containerUIslots[i].ClearSlot();
            }
        }

        UpdateHiddenSlots();
    }

    // GDD 4.12: the circle fills on the slot that is being searched, the ones after it only have a mark.
    private void UpdateHiddenSlots()
    {
        LootContainer container = _inventoryManager.OpenContainer;

        if (container == null) return;

        for (int i = 0; i < _containerUIslots.Count; i++)
        {
            if (container.IsHidden(i))
            {
                _containerUIslots[i].SetHidden(i == _containerSearcher.SearchedSlot, _containerSearcher.SearchProgress);
            }
        }
    }

    private InventoryUISlot CreateSlot(InventoryUISlot prefab, GameObject container, InventorySlotType type, int index, List<InventoryUISlot> list)
    {
        InventoryUISlot createdSlot = Instantiate(prefab, container.transform);
        createdSlot.slotIndex = index;
        createdSlot.slotType = type;
        createdSlot.SetAccentColor(_playerColor);
        createdSlot.OnSelected += ShowDetails;
        list.Add(createdSlot);

        return createdSlot;
    }

    private void CreateAttachmentSlots(int weaponIndex)
    {
        if (weaponIndex >= _UIattachmentSlotContainers.Count) return;

        foreach (AttachmentSlot attachmentSlot in Enum.GetValues(typeof(AttachmentSlot)))
        {
            InventoryUISlot createdSlot = CreateSlot(_UIAttachmentSlot, _UIattachmentSlotContainers[weaponIndex], InventorySlotType.Attachment, weaponIndex, _attachmentUIslots);
            createdSlot.attachmentSlot = attachmentSlot;
            createdSlot.SetEmptySymbol(_attachmentSymbols[(int)attachmentSlot]);
        }
    }

    // Only the slots the weapon really has are shown.
    private void UpdateAttachmentSlots()
    {
        foreach (InventoryUISlot slot in _attachmentUIslots)
        {
            InventoryItem weapon = null;

            if (slot.slotIndex < _inventoryManager.weaponSlots.Count)
            {
                weapon = _inventoryManager.weaponSlots[slot.slotIndex];
            }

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

    private void UpdateUI()
    {
        _isDirty = false;

        for (int i = 0; i < _inventoryUIslots.Count; i++)
        {
            if (i < _inventoryManager.inventory.Count)
            {
                _inventoryUIslots[i].SetSlot(_inventoryManager.inventory[i]);
            }
            else
            {
                _inventoryUIslots[i].ClearSlot();
            }
            
        }

        for (int i = 0; i < _weaponUIslots.Count; i++)
        {
            if (i < _inventoryManager.weaponSlots.Count)
            {
                ShowWeapon(_weaponUIslots[i], _inventoryManager.weaponSlots[i]);
            }
            else
            {
                _weaponUIslots[i].ClearSlot();
            }

        }

        UpdateBlockedSlots();
        UpdateContainerSlots();
        UpdateAttachmentSlots();
        UpdateNavigation();
        UpdateHealth();
        ShowDetails(_selectedSlot);
    }

    // GDD 3.7: the attachment slots of a weapon that cannot take the grabbed attachment are red.
    private void UpdateBlockedSlots()
    {
        foreach (InventoryUISlot slot in _attachmentUIslots)
        {
            slot.SetBlocked(_inventoryManager.IsBlockedForHeldItem(slot.slotIndex));
        }
    }

    // Moving with the stick or the keys: a weapon is left of its attachment slots, the backpack is below.
    // An open loot container is above the weapons.
    private void UpdateNavigation()
    {
        int columns = _UISlotContainer.GetComponent<GridLayoutGroup>().constraintCount;

        for (int i = 0; i < _inventoryUIslots.Count; i++)
        {
            int column = i % columns;

            Selectable up = GetBackpackSlot(i - columns);

            if (up == null)
            {
                up = GetWeaponLineSlot(_weaponUIslots.Count - 1, column);
            }

            Selectable left = null;
            Selectable right = null;

            if (column > 0)
            {
                left = GetBackpackSlot(i - 1);
            }

            if (column < columns - 1)
            {
                right = GetBackpackSlot(i + 1);
            }

            SetNavigation(GetBackpackSlot(i), up, GetBackpackSlot(i + columns), left, right);
        }

        for (int i = 0; i < _weaponUIslots.Count; i++)
        {
            int slotCount = GetVisibleAttachmentSlots(i).Count + 1;

            for (int k = 0; k < slotCount; k++)
            {
                Selectable down = GetWeaponLineSlot(i + 1, k);

                if (down == null)
                {
                    down = GetBackpackSlot(Mathf.Min(k, columns - 1));
                }

                Selectable left = null;
                Selectable right = null;

                if (k > 0)
                {
                    left = GetWeaponLineSlot(i, k - 1);
                }

                if (k < slotCount - 1)
                {
                    right = GetWeaponLineSlot(i, k + 1);
                }

                Selectable up = GetWeaponLineSlot(i - 1, k);

                if (up == null)
                {
                    up = GetContainerSlot(Mathf.Min(k, _containerUIslots.Count - 1));
                }

                SetNavigation(GetWeaponLineSlot(i, k), up, down, left, right);
            }
        }

        for (int i = 0; i < _containerUIslots.Count; i++)
        {
            SetNavigation(_containerUIslots[i].GetComponent<Selectable>(), null, GetWeaponLineSlot(0, i), GetContainerSlot(i - 1), GetContainerSlot(i + 1));
        }
    }

    // Null while no loot container is open.
    private Selectable GetContainerSlot(int index)
    {
        if (_inventoryManager.OpenContainer == null) return null;
        if (index < 0 || index >= _containerUIslots.Count) return null;

        return _containerUIslots[index].GetComponent<Selectable>();
    }

    private void SetNavigation(Selectable slot, Selectable up, Selectable down, Selectable left, Selectable right)
    {
        Navigation navigation = new Navigation();
        navigation.mode = Navigation.Mode.Explicit;
        navigation.selectOnUp = up;
        navigation.selectOnDown = down;
        navigation.selectOnLeft = left;
        navigation.selectOnRight = right;

        slot.navigation = navigation;
    }

    private Selectable GetBackpackSlot(int index)
    {
        if (index < 0 || index >= _inventoryUIslots.Count) return null;

        return _inventoryUIslots[index].GetComponent<Selectable>();
    }

    // Position 0 is the weapon, the next ones are its attachment slots. A line with fewer slots gives its last one.
    private Selectable GetWeaponLineSlot(int weaponIndex, int position)
    {
        if (weaponIndex < 0 || weaponIndex >= _weaponUIslots.Count) return null;

        List<InventoryUISlot> attachmentSlots = GetVisibleAttachmentSlots(weaponIndex);
        position = Mathf.Min(position, attachmentSlots.Count);

        if (position == 0) return _weaponUIslots[weaponIndex].GetComponent<Selectable>();

        return attachmentSlots[position - 1].GetComponent<Selectable>();
    }

    private List<InventoryUISlot> GetVisibleAttachmentSlots(int weaponIndex)
    {
        List<InventoryUISlot> visibleSlots = new List<InventoryUISlot>();

        foreach (InventoryUISlot slot in _attachmentUIslots)
        {
            if (slot.slotIndex == weaponIndex && slot.gameObject.activeSelf)
            {
                visibleSlots.Add(slot);
            }
        }

        return visibleSlots;
    }

    private void ShowWeapon(InventoryUISlot slot, InventoryItem weapon)
    {
        slot.SetSlot(weapon);

        Weapon inHand = _weaponController.currentWeapon;
        int magazineSize = weapon.GetMagazineSize();
        string rounds = weapon.currentAmmo.ToString();

        if (PlayerHUD.IsLowMagazine(weapon.currentAmmo, magazineSize))
        {
            rounds = Colored(rounds, _dangerColor);
        }

        string state = rounds + Colored("/" + magazineSize, _dimColor) + "   " + GetDurabilityText(weapon);

        slot.SetWeaponState(state, inHand != null && inHand.Item == weapon);
    }

    // GDD 3.8: durability in percent, red when the weapon is worn.
    private string GetDurabilityText(InventoryItem weapon)
    {
        string text = weapon.durability + "%";

        if (weapon.itemData is WeaponData weaponData && weaponData.IsWorn(weapon.durability))
        {
            return Colored(text, _dangerColor);
        }

        return text;
    }

    private string Colored(string text, Color color)
    {
        return "<color=#" + ColorUtility.ToHtmlStringRGB(color) + ">" + text + "</color>";
    }

    // GDD 6.2: name, stack and description of the selected slot's item.
    private void ShowDetails(InventoryUISlot slot)
    {
        _selectedSlot = slot;

        if (slot == null || slot.Item == null)
        {
            _detailName.text = string.Empty;
            _detailStack.text = string.Empty;
            _detailDescription.text = string.Empty;
            return;
        }

        ItemData itemData = slot.Item.itemData;

        _detailName.text = _rarityColors.GetNameWithDetails(itemData, _dimColor);
        _detailDescription.text = itemData.description;

        if (itemData is WeaponData)
        {
            _detailStack.text = GetDurabilityText(slot.Item);
        }
        else if (itemData.stackSize > 1)
        {
            _detailStack.text = slot.Item.amount + "/" + itemData.stackSize;
        }
        else
        {
            _detailStack.text = string.Empty;
        }
    }

    private void UpdateHealth()
    {
        _healthText.text = Mathf.CeilToInt(_player.CurrentHp).ToString();
        _maxHealthText.text = "/ " + Mathf.CeilToInt(_player.maxHp) + " HP";

        _healthLine.anchorMax = new Vector2(Mathf.Clamp01(_player.CurrentHp / _player.maxHp), 1f);

        Image line = _healthLine.GetComponent<Image>();

        if (PlayerHUD.IsLowHealth(_player))
        {
            _healthText.color = _dangerColor;
            line.color = _dangerColor;
        }
        else
        {
            _healthText.color = _textColor;
            line.color = _playerColor;
        }
    }

    private void UpdateKeys()
    {
        string previousTab = KeyNames.Get(_input, "UI/PreviousTab");
        string nextTab = KeyNames.Get(_input, "UI/NextTab");
        string moveItem = Colored("Drag", _textColor) + " Move item";

        _previousTabKey.text = previousTab;
        _nextTabKey.text = nextTab;

        if (_input.currentControlScheme == "Gamepad")
        {
            moveItem = Colored(KeyNames.Get(_input, "UI/Submit"), _textColor) + " Pick up, place";
        }

        // GDD 4.12
        if (_inventoryManager.OpenContainer != null)
        {
            string takeKey = "Click";

            if (_input.currentControlScheme == "Gamepad")
            {
                takeKey = KeyNames.Get(_input, "UI/Submit");
            }

            moveItem = Colored(takeKey, _textColor) + " Take     " + Colored(KeyNames.Get(_input, "UI/TakeAll"), _textColor) + " Take all";
        }

        _controlsText.text = moveItem + "     " + Colored(KeyNames.Get(_input, "UI/ToggleInventory"), _textColor) + " Close";
    }

    public void OnPreviousTab(InputAction.CallbackContext context)
    {
        if (context.performed)
        {
            ShowTab(false);
        }
    }

    public void OnNextTab(InputAction.CallbackContext context)
    {
        if (context.performed)
        {
            ShowTab(true);
        }
    }

    // GDD 4.12: takes everything out of the open loot container (R / X).
    public void OnTakeAll(InputAction.CallbackContext context)
    {
        if (context.performed && _backpackTab.activeSelf)
        {
            _inventoryManager.TakeAllFromContainer();
        }
    }

    private void ShowTab(bool isStatus)
    {
        _inventoryManager.CancelPick();

        _backpackTab.SetActive(!isStatus);
        _statusTab.SetActive(isStatus);
        _backpackTitleLine.SetActive(!isStatus);
        _statusTitleLine.SetActive(isStatus);

        if (isStatus)
        {
            _backpackTitle.color = _dimColor;
            _statusTitle.color = _textColor;

            _eventSystem.SetSelectedGameObject(null);
        }
        else
        {
            _backpackTitle.color = _textColor;
            _statusTitle.color = _dimColor;

            InventoryUISlot firstSlot = _inventoryUIslots[0];

            if (_inventoryManager.OpenContainer != null)
            {
                firstSlot = _containerUIslots[0];
            }

            _eventSystem.SetSelectedGameObject(firstSlot.gameObject);
        }
    }

    public void ToggleInventory(bool isOpened)
    {
        this.gameObject.SetActive(isOpened);
    }
}
