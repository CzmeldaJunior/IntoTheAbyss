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

    // GDD 3.7: ammo items, to give back the rounds that do not fit a smaller magazine.
    [SerializeField]
    private List<AmmoData> _ammoItems = new List<AmmoData>();

    private InventoryUISlot _fromSlot;

    // GDD 4.12: the loot container open in the inventory screen, or null.
    public LootContainer OpenContainer { get; private set; }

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
    public int AddToInventory(ItemData itemData, int amount, int currentAmmo, int durability)
    {
        if (weaponSlots.Count >= weaponSlotsSize)
        {
            if (inventory.Count >= inventorySize)
            {
                return amount;
            }
            else
            {
                inventory.Add(new InventoryItem(itemData, 1, currentAmmo, durability));
            }
        }
        else
        {
            weaponSlots.Add(new InventoryItem(itemData, 1, currentAmmo, durability));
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
        else if (type == InventorySlotType.Container)
        {
            if (OpenContainer == null) return null;

            return OpenContainer.Items;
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

        if (fromList == null || toList == null) return;
        if (fromIndex >= fromList.Count) return;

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

    // Moves between any two slots of the inventory screen.
    public void MoveBetweenSlots(InventoryUISlot from, InventoryUISlot to)
    {
        if (from.slotType == InventorySlotType.Attachment)
        {
            // GDD 4.12: a fitted attachment goes to the backpack first.
            if (to.slotType == InventorySlotType.Container) return;

            if (to.slotType == InventorySlotType.Normal)
            {
                RemoveAttachment(from.slotIndex, from.attachmentSlot, to.slotIndex);
            }
            else
            {
                MoveAttachment(from.slotIndex, to.slotIndex, from.attachmentSlot);
            }

            return;
        }

        bool isAttachment = from.slotType == InventorySlotType.Normal
            && from.slotIndex < inventory.Count
            && inventory[from.slotIndex].itemData is AttachmentData;

        if (isAttachment && (to.slotType == InventorySlotType.Weapon || to.slotType == InventorySlotType.Attachment))
        {
            FitAttachment(from.slotIndex, to.slotIndex);
            return;
        }

        if (to.slotType == InventorySlotType.Attachment) return;

        TryMoveItem(from.slotType, from.slotIndex, to.slotType, to.slotIndex);
    }

    // GDD 3.7: backpack -> weapon. An attachment that is already there takes its place in the backpack.
    private void FitAttachment(int backpackIndex, int weaponIndex)
    {
        if (weaponIndex >= weaponSlots.Count) return;

        InventoryItem weapon = weaponSlots[weaponIndex];
        AttachmentData attachment = (AttachmentData)inventory[backpackIndex].itemData;

        if (!CanFit(weapon, attachment)) return;

        AttachmentData oldAttachment = weapon.GetAttachment(attachment.slot);
        int freeSlots = inventorySize - inventory.Count;

        if (oldAttachment == null)
        {
            freeSlots++;
        }

        weapon.SetAttachment(attachment.slot, attachment);

        if (!HasRoomForExtraRounds(weapon, freeSlots))
        {
            weapon.SetAttachment(attachment.slot, oldAttachment);
            return;
        }

        if (oldAttachment == null)
        {
            inventory.RemoveAt(backpackIndex);
        }
        else
        {
            inventory[backpackIndex] = new InventoryItem(oldAttachment, 1);
        }

        ReturnExtraRounds(weapon);
        OnInventoryChange?.Invoke();
    }

    // GDD 3.7: weapon -> backpack. Placed on an attachment that fits the same slot, the two swap.
    private void RemoveAttachment(int weaponIndex, AttachmentSlot slot, int backpackIndex)
    {
        if (weaponIndex >= weaponSlots.Count) return;

        InventoryItem weapon = weaponSlots[weaponIndex];
        AttachmentData attachment = weapon.GetAttachment(slot);

        if (attachment == null) return;

        if (backpackIndex < inventory.Count && inventory[backpackIndex].itemData is AttachmentData other)
        {
            if (other.slot == slot && CanFit(weapon, other))
            {
                FitAttachment(backpackIndex, weaponIndex);
                return;
            }
        }

        int freeSlots = inventorySize - inventory.Count - 1;

        if (freeSlots < 0) return;

        weapon.SetAttachment(slot, null);

        if (!HasRoomForExtraRounds(weapon, freeSlots))
        {
            weapon.SetAttachment(slot, attachment);
            return;
        }

        inventory.Add(new InventoryItem(attachment, 1));

        ReturnExtraRounds(weapon);
        OnInventoryChange?.Invoke();
    }

    // GDD 3.7: weapon -> other weapon.
    private void MoveAttachment(int fromWeaponIndex, int toWeaponIndex, AttachmentSlot slot)
    {
        if (fromWeaponIndex == toWeaponIndex) return;
        if (fromWeaponIndex >= weaponSlots.Count || toWeaponIndex >= weaponSlots.Count) return;

        InventoryItem fromWeapon = weaponSlots[fromWeaponIndex];
        InventoryItem toWeapon = weaponSlots[toWeaponIndex];
        AttachmentData attachment = fromWeapon.GetAttachment(slot);
        AttachmentData otherAttachment = toWeapon.GetAttachment(slot);

        if (attachment == null || !CanFit(toWeapon, attachment)) return;
        if (otherAttachment != null && !CanFit(fromWeapon, otherAttachment)) return;

        fromWeapon.SetAttachment(slot, otherAttachment);
        toWeapon.SetAttachment(slot, attachment);

        int freeSlots = inventorySize - inventory.Count;

        // When one magazine gets smaller the other gets bigger, so only one of these two can need room.
        if (!HasRoomForExtraRounds(fromWeapon, freeSlots) || !HasRoomForExtraRounds(toWeapon, freeSlots))
        {
            fromWeapon.SetAttachment(slot, attachment);
            toWeapon.SetAttachment(slot, otherAttachment);
            return;
        }

        ReturnExtraRounds(fromWeapon);
        ReturnExtraRounds(toWeapon);
        OnInventoryChange?.Invoke();
    }

    private bool CanFit(InventoryItem weapon, AttachmentData attachment)
    {
        return weapon.itemData is WeaponData weaponData && weaponData.CanFit(attachment);
    }

    private int GetExtraRounds(InventoryItem weapon)
    {
        return Mathf.Max(0, weapon.currentAmmo - weapon.GetMagazineSize());
    }

    private AmmoData GetAmmoItem(InventoryItem weapon)
    {
        AmmoType ammoType = ((WeaponData)weapon.itemData).ammoType;

        return _ammoItems.Find(ammo => ammo.ammoType == ammoType);
    }

    private bool HasRoomForExtraRounds(InventoryItem weapon, int freeSlots)
    {
        int extraRounds = GetExtraRounds(weapon);

        if (extraRounds == 0) return true;

        AmmoData ammoItem = GetAmmoItem(weapon);

        if (ammoItem == null)
        {
            Debug.LogWarning(name + ": no ammo item for " + weapon.itemData.name + " in Ammo Items.");
            return false;
        }

        int room = freeSlots * ammoItem.stackSize;

        foreach (InventoryItem item in inventory)
        {
            if (item.itemData == ammoItem)
            {
                room += ammoItem.stackSize - item.amount;
            }
        }

        return room >= extraRounds;
    }

    private void ReturnExtraRounds(InventoryItem weapon)
    {
        int extraRounds = GetExtraRounds(weapon);

        if (extraRounds == 0) return;

        weapon.currentAmmo -= extraRounds;

        int left = extraRounds;
        int leftBefore = extraRounds + 1;

        // AddToInventory fills one started stack per call.
        while (left > 0 && left < leftBefore)
        {
            leftBefore = left;
            left = AddToInventory(GetAmmoItem(weapon), left);
        }
    }

    // GDD 4.12: null when the inventory is opened without a container.
    public void SetOpenContainer(LootContainer container)
    {
        OpenContainer = container;
    }

    // GDD 4.12: moves an item from the open container to the first free place. What does not fit stays inside.
    // Returns true if the whole item was taken.
    public bool TakeFromContainer(int index)
    {
        if (OpenContainer == null || index >= OpenContainer.Items.Count) return false;

        InventoryItem item = OpenContainer.Items[index];
        bool isTaken;

        if (item.itemData is WeaponData)
        {
            isTaken = TakeWeapon(item);
        }
        else
        {
            isTaken = TakeStack(item);
        }

        if (isTaken)
        {
            OpenContainer.Items.RemoveAt(index);
        }

        OnInventoryChange?.Invoke();

        return isTaken;
    }

    public void TakeAllFromContainer()
    {
        if (OpenContainer == null) return;

        CancelPick();

        int index = 0;

        while (index < OpenContainer.Items.Count)
        {
            // A taken item is removed, so the next one is at the same index.
            if (!TakeFromContainer(index))
            {
                index++;
            }
        }
    }

    // The same object moves, so the weapon keeps its rounds, durability and attachments.
    private bool TakeWeapon(InventoryItem weapon)
    {
        if (weaponSlots.Count < weaponSlotsSize)
        {
            weaponSlots.Add(weapon);
            return true;
        }

        if (inventory.Count < inventorySize)
        {
            inventory.Add(weapon);
            return true;
        }

        return false;
    }

    private bool TakeStack(InventoryItem item)
    {
        int leftBefore = item.amount + 1;

        // AddToInventory fills one started stack per call.
        while (item.amount > 0 && item.amount < leftBefore)
        {
            leftBefore = item.amount;
            item.amount = AddToInventory(item.itemData, item.amount);
        }

        return item.amount <= 0;
    }

    public void PickSlot(InventoryUISlot slot)
    {
        if (_fromSlot == null)
        {
            // GDD 4.12: one press takes an item out of a loot container.
            if (slot.slotType == InventorySlotType.Container)
            {
                TakeFromContainer(slot.slotIndex);
                return;
            }

            if (slot.quantity > 0)
            {
                _fromSlot = slot;
                _fromSlot.SetPicked(true);
            }

            return;
        }

        if (_fromSlot != slot)
        {
            MoveBetweenSlots(_fromSlot, slot);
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
