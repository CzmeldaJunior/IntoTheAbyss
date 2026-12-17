using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Serialization;

public class HotbarUI : MonoBehaviour
{
    [SerializeField]
    private HotbarUISlot _consumableSlot;
    [SerializeField, FormerlySerializedAs("_trowableSlot")]
    private HotbarUISlot _throwableSlot;

    [SerializeField]
    private InventoryManager _inventoryManager;

    [SerializeField] private List<InventoryItem> _consumables = new List<InventoryItem>();

    [SerializeField, FormerlySerializedAs("_trowable")] private List<InventoryItem> _throwable = new List<InventoryItem>();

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
        _throwable.Clear();

        foreach (var slot in _inventoryManager.inventory)
        {
            if (slot == null || slot.itemData == null || slot.amount <= 0) continue;

            if (slot.itemData.itemType == ItemType.Consumable)
            {
                AddExisting(_consumables, slot);
            }
            else if (slot.itemData.itemType == ItemType.Throwable)
            {
                AddExisting(_throwable, slot);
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
        

        //_throwableSlot.SetSlot(_throwable[1]);
    }
}
