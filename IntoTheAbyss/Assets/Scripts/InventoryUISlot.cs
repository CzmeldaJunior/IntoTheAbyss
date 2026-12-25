using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public enum InventorySlotType
{
    Normal,
    Weapon,
    Attachment,
    Container,
    Stash
}

// GDD 6.2: one slot of the inventory screen (backpack, weapon, attachment or loot container) or of the stash (GDD 6.7).
public class InventoryUISlot : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IDropHandler, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler, ISubmitHandler
{

    public string itemName;
    public int quantity;
    public Sprite icon;

    [SerializeField]
    private TMP_Text quantityText;
    [SerializeField]
    private Image itemIcon;
    [SerializeField]
    private Vector2 _iconSize = new Vector2(84f, 64f);

    // GDD 3.7: symbol of an attachment slot, shown while it is empty. Other slots have none.
    [SerializeField]
    private Image _emptySymbol;

    // Shown while the slot has an item in it. Only attachment slots have it.
    [SerializeField]
    private GameObject _filledLine;

    // Line in the player's colour.
    public GameObject selectedPanel;

    [Header("--RARITY--")]

    // GDD 6.2: triangle in the bottom right corner in the colour of the item's rarity.
    [SerializeField]
    private Image _rarityCorner;
    [SerializeField]
    private RarityColors _rarityColors;

    [Header("--SEARCHING (GDD 4.12)--")]

    // Only used in loot containers: a mark on a slot that is not searched yet and the circle on the one being searched.
    [SerializeField]
    private GameObject _hiddenMark;
    [SerializeField]
    private Image _searchCircle;

    // White line under the slot a dragged item would go to.
    [SerializeField]
    private GameObject _dropTargetLine;

    [Header("--ONLY IN WEAPON SLOTS--")]

    [SerializeField]
    private TMP_Text _nameText;
    [SerializeField]
    private TMP_Text _ammoText;

    [Header("--ONLY IN ATTACHMENT SLOTS--")]

    // GDD 3.7: red, when the weapon cannot take the grabbed attachment.
    [SerializeField]
    private GameObject _blockedLayer;

    [Header("--DIMMING--")]

    // An item that is being moved.
    [SerializeField]
    private float _pickedAlpha = 0.3f;
    // A weapon that is not in hand.
    [SerializeField]
    private float _notInHandAlpha = 0.5f;

    // The screen this slot belongs to.
    private IInventoryScreen _screen;
    private bool _isDragged;

    public CanvasGroup canvasGroup;
    public RectTransform visualRoot;

    private Vector2 _visualPosition;
    private bool _isInHand = true;
    private bool _isPicked;

    public int slotIndex;

    public InventorySlotType slotType;

    // Only for attachment slots; their slotIndex is the index of the weapon slot they belong to.
    public AttachmentSlot attachmentSlot;

    // Item in the slot, null when it is empty.
    public InventoryItem Item { get; private set; }

    public event Action<InventoryUISlot> OnSelected;

    private void Awake()
    {
        _screen = GetComponentInParent<IInventoryScreen>();
        _visualPosition = visualRoot.anchoredPosition;
    }

    // Closing the inventory in the middle of a drag leaves the icon where it was.
    private void OnEnable()
    {
        ReturnVisual();
    }

    private void OnDisable()
    {
        SetSelected(false);
        _dropTargetLine.SetActive(false);
        EndDrag();
    }

    public void SetAccentColor(Color color)
    {
        selectedPanel.GetComponent<Image>().color = color;
    }

    public void SetSlot(InventoryItem item)
    {
        if (item == null || item.itemData == null || item.amount <= 0)
        {
            ClearSlot();
            return;
        }

        Item = item;

        ShowSearch(false, false, 0f);

        itemName = item.itemData.itemName;

        quantity = item.amount;

        icon = item.itemData.icon;

        IconFitter.Fit(itemIcon, icon, _iconSize);

        ShowEmpty(false);

        SetRarity(item.itemData.rarity);

        if (quantityText != null)
        {
            quantityText.text = quantity.ToString();
        }

        if (_nameText != null)
        {
            _nameText.text = itemName;
        }
    }

    public void ClearSlot()
    {
        Item = null;

        ShowSearch(false, false, 0f);

        itemName = string.Empty;

        quantity = 0;

        icon = null;

        IconFitter.Fit(itemIcon, null, _iconSize);

        ShowEmpty(true);

        SetRarity(ItemRarity.None);

        if (quantityText != null)
        {
            quantityText.text = string.Empty;
        }

        if (_nameText != null)
        {
            _nameText.text = string.Empty;
        }

        if (_ammoText != null)
        {
            _ammoText.text = string.Empty;
        }
    }

    // GDD 4.12: a container slot with something in it that has not been found yet.
    public void SetHidden(bool isSearching, float progress)
    {
        if (Item != null)
        {
            ClearSlot();
        }

        ShowSearch(!isSearching, isSearching, progress);
    }

    private void ShowSearch(bool showMark, bool showCircle, float progress)
    {
        if (_hiddenMark != null && _hiddenMark.activeSelf != showMark)
        {
            _hiddenMark.SetActive(showMark);
        }

        if (_searchCircle != null)
        {
            _searchCircle.enabled = showCircle;
            _searchCircle.fillAmount = progress;
        }
    }

    private void ShowEmpty(bool isEmpty)
    {
        if (_emptySymbol != null)
        {
            _emptySymbol.enabled = isEmpty;
        }

        if (_filledLine != null)
        {
            _filledLine.SetActive(!isEmpty);
        }
    }

    // GDD 6.2: a triangle in the rarity colour in the bottom right corner. Hidden for an empty slot or no rarity.
    private void SetRarity(ItemRarity rarity)
    {
        if (_rarityCorner == null) return;

        Color color;

        if (_rarityColors != null && _rarityColors.TryGetColor(rarity, out color))
        {
            _rarityCorner.color = color;
            _rarityCorner.enabled = true;
        }
        else
        {
            _rarityCorner.enabled = false;
        }
    }

    public void SetEmptySymbol(Sprite symbol)
    {
        _emptySymbol.sprite = symbol;
    }

    // GDD 6.7: shown instead of the amount.
    public void SetQuantityText(string text)
    {
        quantityText.text = text;
    }

    // GDD 6.2: rounds as "28/35", the weapon that is not in hand is dimmed.
    public void SetWeaponState(string ammo, bool isInHand)
    {
        _ammoText.text = ammo;
        _isInHand = isInHand;

        if (_isInHand)
        {
            _nameText.alpha = 1f;
            _ammoText.alpha = 1f;
        }
        else
        {
            _nameText.alpha = _notInHandAlpha;
            _ammoText.alpha = _notInHandAlpha;
        }

        UpdateDimming();
    }

    private void UpdateDimming()
    {
        if (_isPicked)
        {
            canvasGroup.alpha = _pickedAlpha;
        }
        else if (!_isInHand)
        {
            canvasGroup.alpha = _notInHandAlpha;
        }
        else
        {
            canvasGroup.alpha = 1f;
        }
    }

    public void SetPicked(bool picked)
    {
        _isPicked = picked;

        UpdateDimming();
    }

    public void SetBlocked(bool isBlocked)
    {
        _blockedLayer.SetActive(isBlocked);
    }

    public void SetSelected(bool selected)
    {
        selectedPanel.SetActive(selected);
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (Item == null)
        {
            // Nothing to drag.
            eventData.pointerDrag = null;
            return;
        }

        visualRoot.SetParent(_screen.DragLayer);
        canvasGroup.blocksRaycasts = false;

        _isDragged = true;
        _screen.HoldItem(Item);
    }

    public void OnDrag(PointerEventData eventData)
    {
        visualRoot.position = eventData.position;
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        ReturnVisual();
        EndDrag();
    }

    private void EndDrag()
    {
        if (!_isDragged) return;

        _isDragged = false;
        _screen.HoldItem(null);
    }

    private void ReturnVisual()
    {
        if (visualRoot.parent == transform) return;

        visualRoot.SetParent(this.transform);

        visualRoot.anchoredPosition = _visualPosition;
        visualRoot.SetAsFirstSibling();

        canvasGroup.blocksRaycasts = true;
    }

    public void OnDrop(PointerEventData eventData)
    {
        _dropTargetLine.SetActive(false);

        if (eventData.pointerDrag == null) return;

        InventoryUISlot otherSlot = eventData.pointerDrag.GetComponent<InventoryUISlot>();
        if (otherSlot == null || otherSlot == this || this == null) return;

        // A slot of the other player.
        if (otherSlot._screen != _screen) return;

        _screen.MoveBetweenSlots(otherSlot, this);
    }

    // GDD 6.2: pointing at a slot selects it; while dragging it only marks where the item would go.
    public void OnPointerEnter(PointerEventData eventData)
    {
        // Set from the press, so a fast first move does not select the slot it lands on.
        if (eventData.pointerDrag != null)
        {
            _dropTargetLine.SetActive(true);
            return;
        }

        // Dragging from an empty slot.
        if (eventData.dragging) return;

        eventData.currentInputModule.GetComponent<EventSystem>().SetSelectedGameObject(gameObject);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        _dropTargetLine.SetActive(false);
    }

    public void OnSelect(BaseEventData eventData)
    {
        SetSelected(true);

        OnSelected?.Invoke(this);
    }

    public void OnDeselect(BaseEventData eventData)
    {
        SetSelected(false);
    }

    // GDD 4.12, 6.7: a click takes the item out of a loot container or moves it in the stash.
    // A right click opens the item menu of the stash.
    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.dragging) return;

        if (eventData.button == PointerEventData.InputButton.Left)
        {
            _screen.ClickSlot(this);
        }
        else if (eventData.button == PointerEventData.InputButton.Right)
        {
            _screen.OpenItemMenu(this);
        }
    }

    public void OnSubmit(BaseEventData eventData)
    {
        _screen.SubmitSlot(this);
    }
}
