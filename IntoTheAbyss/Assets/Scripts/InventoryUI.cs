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
    }

    public void ToggleInventory(bool isOpened)
    {
        this.gameObject.SetActive(isOpened);
    }
}
