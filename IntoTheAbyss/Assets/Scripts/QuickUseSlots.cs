using System;
using System.Collections.Generic;
using UnityEngine;

// GDD 4.8 Quick-use slots.
// The slots do not hold items. They only remember which item type (ItemData) is selected
// from the items of that type the player has in the backpack. Each player has their own.
public class QuickUseSlots : MonoBehaviour
{
    [SerializeField]
    private InventoryManager _inventoryManager;

    public ItemData selectedThrowable;
    public ItemData selectedConsumable;

    public event Action OnSelectionChanged;

    private List<ItemData> _throwables = new List<ItemData>();
    private List<ItemData> _consumables = new List<ItemData>();

    public InventoryManager Inventory
    {
        get { return _inventoryManager; }
    }

    private void OnEnable()
    {
        _inventoryManager.OnInventoryChange += Refresh;

        Refresh();
    }

    private void OnDisable()
    {
        _inventoryManager.OnInventoryChange -= Refresh;
    }

    private void Refresh()
    {
        FillList(_throwables, ItemType.Throwable);
        FillList(_consumables, ItemType.Consumable);

        selectedThrowable = KeepOrFirst(_throwables, selectedThrowable);
        selectedConsumable = KeepOrFirst(_consumables, selectedConsumable);

        OnSelectionChanged?.Invoke();
    }

    // Every distinct item of the given type in the backpack, in backpack order.
    private void FillList(List<ItemData> list, ItemType type)
    {
        list.Clear();

        foreach (InventoryItem item in _inventoryManager.inventory)
        {
            if (item == null || item.itemData == null || item.amount <= 0) continue;
            if (item.itemData.itemType != type) continue;
            if (IsInventoryOnly(item.itemData)) continue;
            if (list.Contains(item.itemData)) continue;

            list.Add(item.itemData);
        }
    }

    // GDD 4.5: the CPR machine is applied through the Revive prompt at a downed partner,
    // so it stays in the inventory and never shows in the quick-use slot.
    private bool IsInventoryOnly(ItemData itemData)
    {
        ConsumableData consumable = itemData as ConsumableData;

        return consumable != null && consumable.effect == ConsumableEffect.Revive;
    }

    // Keep the current selection while the player still has it, otherwise select the first one.
    private ItemData KeepOrFirst(List<ItemData> list, ItemData current)
    {
        if (current != null && list.Contains(current))
        {
            return current;
        }

        if (list.Count > 0)
        {
            return list[0];
        }

        return null;
    }

    public void CycleThrowable()
    {
        selectedThrowable = Next(_throwables, selectedThrowable);

        OnSelectionChanged?.Invoke();
    }

    public void CycleConsumable()
    {
        selectedConsumable = Next(_consumables, selectedConsumable);

        OnSelectionChanged?.Invoke();
    }

    private ItemData Next(List<ItemData> list, ItemData current)
    {
        if (list.Count == 0) return null;

        int index = list.IndexOf(current);

        return list[(index + 1) % list.Count];
    }

    public int GetCount(ItemData itemData)
    {
        if (itemData == null) return 0;

        return _inventoryManager.CountItem(itemData);
    }

    // Takes one of the item from the backpack. Returns false if the player has none.
    public bool ConsumeOne(ItemData itemData)
    {
        if (itemData == null) return false;

        return _inventoryManager.RemoveFromInventory(itemData, 1) > 0;
    }
}
