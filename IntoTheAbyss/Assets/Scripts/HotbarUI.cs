using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class HotbarUI : MonoBehaviour
{
    [SerializeField]
    private HotbarUISlot _consumableSlot;
    [SerializeField]
    private HotbarUISlot _trowableSlot;

    [SerializeField]
    private InventoryManager _inventoryManager;

    [SerializeField] private List<InventoryItem> _consumables = new List<InventoryItem>();

    [SerializeField] private List<InventoryItem> _trowable = new List<InventoryItem>();

    private void OnEnable()
    {
        _inventoryManager.OnInventoryChange += FillLists;
        _inventoryManager.OnInventoryChange += UpdateUI;
    }
    private void OnDisable()
    {
        _inventoryManager.OnInventoryChange -= FillLists;
        _inventoryManager.OnInventoryChange -= UpdateUI;
    }

    private void FillLists()
    {
        _consumables.Clear();
        _trowable.Clear();

        foreach (var slot in _inventoryManager.inventory)
        {
            if (slot == null || slot.itemData == null || slot.amount <= 0) continue;

            if (slot.itemData.itemType == ItemType.Consumable)
            {
                AddExisting(_consumables, slot);
            }
            else if (slot.itemData.itemType == ItemType.Trowable)
            {
                AddExisting(_trowable, slot);
            }
        }
    }
    private void AddExisting(List<InventoryItem> targetList, InventoryItem slot)
    {
        InventoryItem existing = targetList.Find(item => item != null && item.itemData == slot.itemData);

        if (existing != null)
        {
            existing.amount += slot.amount;
        }
        else
        {
            targetList.Add(new InventoryItem(slot.itemData, slot.amount));
        }
    }

    public void UpdateUI()
    {
        if(_consumables.Any())
        {
            _consumableSlot.SetSlot(_consumables[0]);
        }
        

        //_trowableSlot.SetSlot(_trowable[1]);
    }
}
