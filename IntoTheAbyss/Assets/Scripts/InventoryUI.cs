using System;
using System.Collections.Generic;
using System.ComponentModel.Design.Serialization;
using UnityEditor.Experimental.GraphView;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

public class InventoryUI : MonoBehaviour
{
    [SerializeField]
    private MultiplayerEventSystem _eventSystem;

    [SerializeField]
    private GameObject _Backpack;

    [SerializeField]
    private InventoryUISlot _UIslot;
    [SerializeField]
    private GameObject _firstSlot;
    [SerializeField]
    private InventoryUISlot _UIWeaponSlot;

    [SerializeField]
    private GameObject _UISlotContainer;

    [SerializeField]
    private GameObject _UIweaponSlotContainer;

    [SerializeField]
    private InventoryManager _inventoryManager;

    [SerializeField]
    private List<InventoryUISlot> _inventoryUIslots = new List<InventoryUISlot>();

    [SerializeField]
    private List<InventoryUISlot> _weaponUIslots = new List<InventoryUISlot>();

    // GDD 3.7: one container per weapon slot, filled with one small slot per attachment slot.
    [SerializeField]
    private InventoryUISlot _UIAttachmentSlot;
    [SerializeField]
    private List<GameObject> _UIattachmentSlotContainers = new List<GameObject>();

    private List<InventoryUISlot> _attachmentUIslots = new List<InventoryUISlot>();

    private void Awake()
    {
        InitializateSlots();
    }

    private void OnEnable()
    {
        UpdateUI();

        _inventoryManager.OnInventoryChange += UpdateUI;

        _eventSystem.SetSelectedGameObject(_firstSlot);
    }

    private void OnDisable()
    {
        _inventoryManager.OnInventoryChange -= UpdateUI;

        _inventoryManager.CancelPick();
    }

    private void InitializateSlots()
    {
        _inventoryUIslots.Clear();
        _weaponUIslots.Clear();
        _attachmentUIslots.Clear();

        for (int i = 0; i < _inventoryManager.inventorySize; i++)
        {
            InventoryUISlot createdSlot = Instantiate(_UIslot, _UISlotContainer.transform);
            createdSlot.slotIndex = i;
            createdSlot.slotType = InventorySlotType.Normal;
            _inventoryUIslots.Add(createdSlot);

            if (i == 0)
            {
                _firstSlot = createdSlot.gameObject;
            }
        }

        for (int i = 0; i < _inventoryManager.weaponSlotsSize; i++)
        {
            InventoryUISlot createdSlot = Instantiate(_UIWeaponSlot, _UIweaponSlotContainer.transform);
            createdSlot.slotIndex = i;
            createdSlot.slotType = InventorySlotType.Weapon;
            _weaponUIslots.Add(createdSlot);

            CreateAttachmentSlots(i);
        }
    }

    private void CreateAttachmentSlots(int weaponIndex)
    {
        if (weaponIndex >= _UIattachmentSlotContainers.Count) return;

        foreach (AttachmentSlot attachmentSlot in Enum.GetValues(typeof(AttachmentSlot)))
        {
            InventoryUISlot createdSlot = Instantiate(_UIAttachmentSlot, _UIattachmentSlotContainers[weaponIndex].transform);
            createdSlot.slotIndex = weaponIndex;
            createdSlot.slotType = InventorySlotType.Attachment;
            createdSlot.attachmentSlot = attachmentSlot;
            createdSlot.SetEmptyLabel(GetAttachmentSlotLabel(attachmentSlot));
            _attachmentUIslots.Add(createdSlot);
        }
    }

    private string GetAttachmentSlotLabel(AttachmentSlot attachmentSlot)
    {
        switch (attachmentSlot)
        {
            case AttachmentSlot.Magazine:
                return "MAG";
            case AttachmentSlot.Barrel:
                return "BARREL";
            case AttachmentSlot.Optic:
                return "OPTIC";
            default:
                return "GRIP";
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
                _weaponUIslots[i].SetSlot(_inventoryManager.weaponSlots[i]);
            }
            else
            {
                _weaponUIslots[i].ClearSlot();
            }

        }

        UpdateAttachmentSlots();
    }

    public void ToggleInventory(bool isOpened)
    {
        this.gameObject.SetActive(isOpened);
    }
}
