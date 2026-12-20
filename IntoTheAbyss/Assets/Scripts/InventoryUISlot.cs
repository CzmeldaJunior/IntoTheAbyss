using NUnit;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public enum InventorySlotType
{
    Normal,
    Weapon,
    Attachment
}

public class InventoryUISlot : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IDropHandler, IPointerClickHandler, ISelectHandler, IDeselectHandler, ISubmitHandler
{

    public string itemName;
    public int quantity;
    public Sprite icon;

    [SerializeField]
    private TMP_Text quantityText;
    [SerializeField]
    private Image itemIcon;

    // GDD 3.7: name of an attachment slot, shown while it is empty. Other slots have none.
    [SerializeField]
    private TMP_Text _emptyLabel;

    public GameObject selectedPanel;

    public GameObject pickedPanel;

    [SerializeField]
    private InventoryManager _inventoryManager;

    private Canvas _canvas;

    public CanvasGroup canvasGroup;
    public RectTransform visualRoot;

    private Transform originalParent;

    private InventoryUISlot _fromSlot;
    private InventoryUISlot _toSlot;


    public int slotIndex;

    public InventorySlotType slotType;

    // Only for attachment slots; their slotIndex is the index of the weapon slot they belong to.
    public AttachmentSlot attachmentSlot;

    private void Awake()
    {
        _canvas = GetComponentInParent<Canvas>();
        _inventoryManager = GetComponentInParent<InventoryManager>();
    }

    public void SetSlot(InventoryItem item)
    {
        if (item == null || item.itemData == null || item.amount <= 0)
        {
            ClearSlot();
            return;
        }

        ShowEmptyLabel(false);

        itemName = item.itemData.itemName;

        quantity = item.amount;

        icon = item.itemData.icon;

        itemIcon.sprite = icon;

        if (itemIcon.sprite != null)
        {
            itemIcon.enabled = true;
        }

        if (quantity == 1)
        {
            quantityText.text = string.Empty;
        }
        else
        {
            quantityText.text = quantity.ToString();
        }
        quantityText.enabled = true;
    }

    public void SetEmptyLabel(string label)
    {
        _emptyLabel.text = label;
    }

    private void ShowEmptyLabel(bool isShown)
    {
        if (_emptyLabel != null)
        {
            _emptyLabel.enabled = isShown;
        }
    }

    public void ClearSlot()
    {
        ShowEmptyLabel(true);

        quantity = 0;

        icon = null;

        if (itemIcon != null)
        {
            itemIcon.sprite = null;
            itemIcon.enabled = false;
        }

        if (quantityText != null)
        {
            quantityText.text = string.Empty;
            quantityText.enabled = false;
        }
    }

    public void SetPicked(bool picked)
    {
        pickedPanel.SetActive(picked);
    }

    public void SetSelected(bool selected)
    {
        selectedPanel.SetActive(selected);
    }

    public void OnBeginDrag(PointerEventData eventData)
    {

        originalParent = visualRoot.parent;

        visualRoot.SetParent(_canvas.transform);
        canvasGroup.blocksRaycasts = false;
    }

    public void OnDrag(PointerEventData eventData)
    {
        visualRoot.position = eventData.position;
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        visualRoot.SetParent(this.transform);

        visualRoot.localPosition = Vector3.zero;
        visualRoot.SetAsFirstSibling();

        canvasGroup.blocksRaycasts = true;
    }

    public void OnDrop(PointerEventData eventData)
    {
        InventoryUISlot otherSlot = eventData.pointerDrag.GetComponent<InventoryUISlot>();
        if (otherSlot == null || otherSlot == this || this == null) return;

        _inventoryManager.MoveBetweenSlots(otherSlot, this);
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        switch (eventData.button)
        {
            case PointerEventData.InputButton.Left:

                break;
        }
    }

    public void OnSelect(BaseEventData eventData)
    {
        SetSelected(true);
    }

    public void OnDeselect(BaseEventData eventData)
    {
        SetSelected(false);
    }

    public void OnSubmit(BaseEventData eventData)
    {
        _inventoryManager.PickSlot(this);
    }
}
