using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class InventoryManager : MonoBehaviour
{
    public List<InventoryItem> inventory = new List<InventoryItem>();

    public List<InventoryItem> weaponSlots = new List<InventoryItem>();

    public int inventorySize = 5;

    public int weaponSlotsSize = 2;

    private InventoryUISlot _fromSlot;

    public event Action OnInventoryChange;

    public void NotifyInventoryChanged()
    {
        OnInventoryChange?.Invoke();
    }

    public int AddToInventory(ItemData itemData, int amount)
    {
        InventoryItem existingItem = inventory.Find(item => item.itemData == itemData && item.amount < itemData.stackSize);

        if (existingItem != null)
        {
            int spaceInStack = itemData.stackSize - existingItem.amount;

            int amountToAdd = Mathf.Min(amount, spaceInStack);

            existingItem.amount += amountToAdd;

            amount -= amountToAdd;
        }

        while (amount >= itemData.stackSize && inventory.Count < inventorySize)
        {
            inventory.Add(new InventoryItem(itemData, itemData.stackSize));

            amount -= itemData.stackSize;
        }

        if (amount > 0 && inventory.Count < inventorySize)
        {
            inventory.Add(new InventoryItem(itemData, amount));

            amount = 0;
        }

        OnInventoryChange?.Invoke();
        return amount;
    }
    public int AddToInventory(ItemData itemData, int amount, int currentAmmo)
    {
        if (weaponSlots.Count >= weaponSlotsSize)
        {
            if (inventory.Count >= inventorySize)
            {
                return amount;
            }
            else
            {
                inventory.Add(new InventoryItem(itemData, 1, currentAmmo));
            }
        }
        else
        {
            weaponSlots.Add(new InventoryItem(itemData, 1, currentAmmo));
        }

        OnInventoryChange?.Invoke();
        return 0;
    }
    public int AddToInventory(AmmoData ammoData, int amount)
    {
        InventoryItem existingItem = inventory.Find(item => item.itemData == ammoData && item.amount < ammoData.stackSize);

        if (existingItem != null)
        {
            int spaceInStack = ammoData.stackSize - existingItem.amount;

            int amountToAdd = Mathf.Min(amount, spaceInStack);

            existingItem.amount += amountToAdd;

            amount -= amountToAdd;
        }

        while (amount >= ammoData.stackSize && inventory.Count < inventorySize)
        {
            inventory.Add(new InventoryItem(ammoData, ammoData.stackSize));

            amount -= ammoData.stackSize;
        }

        if (amount > 0 && inventory.Count < inventorySize)
        {
            inventory.Add(new InventoryItem(ammoData, amount));

            amount = 0;
        }

        OnInventoryChange?.Invoke();
        return amount;
    }

    // GDD 4.6: true if at least part of the item fits (same rules as AddToInventory, but changes nothing).
    public bool HasRoomFor(ItemData itemData)
    {
        if (inventory.Count < inventorySize) return true;

        if (itemData.itemType == ItemType.Weapon)
            return weaponSlots.Count < weaponSlotsSize;

        return inventory.Exists(item => item.itemData == itemData && item.amount < itemData.stackSize);
    }

    // GDD 4.8: removes up to 'amount' of an item from the backpack (smallest stacks first).
    // Returns how many were actually removed.
    public int RemoveFromInventory(ItemData itemData, int amount)
    {
        int remaining = amount;

        foreach (InventoryItem item in inventory.OrderBy(slot => slot.amount))
        {
            if (remaining <= 0) break;
            if (item.itemData != itemData) continue;

            int removeFromSlot = Mathf.Min(item.amount, remaining);

            item.amount -= removeFromSlot;
            remaining -= removeFromSlot;
        }

        inventory.RemoveAll(item => item.amount <= 0);

        OnInventoryChange?.Invoke();

        return amount - remaining;
    }

    // GDD 4.8: total amount of an item in the backpack, over all stacks.
    public int CountItem(ItemData itemData)
    {
        int total = 0;

        foreach (InventoryItem item in inventory)
        {
            if (item.itemData == itemData)
            {
                total += item.amount;
            }
        }

        return total;
    }


    private List<InventoryItem> GetList(InventorySlotType type)
    {
        if (type == InventorySlotType.Weapon)
        {
            return weaponSlots;
        }
        else
        {
            return inventory;
        }
    }

    public bool CanPlaceInSlot(InventoryItem item, InventorySlotType slotType)
    {
        if (item == null) return true;

        if (slotType == InventorySlotType.Weapon)
            return item.itemData is WeaponData;

        return true;
    }

    public void TryMoveItem(InventorySlotType fromType, int fromIndex, InventorySlotType toType, int toIndex)
    {
        List<InventoryItem> fromList = GetList(fromType);
        List<InventoryItem> toList = GetList(toType);

        if (fromIndex >= fromList.Count) return;
        if (toIndex >= toList.Count) return;

        InventoryItem fromItem = fromList[fromIndex];

        InventoryItem toItem;

        if (toIndex < toList.Count)
        {
            toItem = toList[toIndex];
        }
        else
        {
            toItem = null;
        }

        if (!CanPlaceInSlot(fromItem, toType)) return;
        if (!CanPlaceInSlot(toItem, fromType)) return;

        if (toItem == null)
        {
           fromList.RemoveAt(fromIndex);
            toList.Add(fromItem);
        }
        else
        {
           fromList[fromIndex] = toItem;
            toList[toIndex] = fromItem;
        }

        OnInventoryChange?.Invoke();
    }

    public void PickSlot(InventoryUISlot slot)
    {
        if (_fromSlot == null)
        {
            if (slot.quantity > 0)
            {
                _fromSlot = slot;
                _fromSlot.SetPicked(true);
            }

            return;
        }

        if (_fromSlot != slot)
        {
            TryMoveItem(_fromSlot.slotType, _fromSlot.slotIndex, slot.slotType, slot.slotIndex);
        }

        CancelPick();
    }

    public void CancelPick()
    {
        if (_fromSlot == null) return;

        _fromSlot.SetPicked(false);
        _fromSlot = null;
    }
}
