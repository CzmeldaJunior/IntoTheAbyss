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

    // GDD 6.7: only used on the stash screen. In a level the size is 0.
    public List<InventoryItem> stash = new List<InventoryItem>();

    public int stashSize = 0;

    // GDD 3.7: ammo items, to give back the rounds that do not fit a smaller magazine.
    [SerializeField]
    private List<AmmoData> _ammoItems = new List<AmmoData>();

    private InventoryUISlot _fromSlot;

    // GDD 4.12: the loot container open in the inventory screen, or null.
    public LootContainer OpenContainer { get; private set; }

    // An item is picked up and waits for the slot it goes to.
    public bool IsPicking
    {
        get { return _fromSlot != null; }
    }

    public event Action OnInventoryChange;

    // The grabbed item: dragged with the mouse or picked with a gamepad. Null when nothing is grabbed.
    public InventoryItem HeldItem { get; private set; }

    public event Action OnHeldItemChange;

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
        else if (type == InventorySlotType.Stash)
        {
            return stash;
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
        if (!IsSlotUsable(fromType, fromIndex) || !IsSlotUsable(toType, toIndex)) return;

        InventoryItem fromItem = GetSlotItem(fromType, fromIndex);
        InventoryItem toItem = GetSlotItem(toType, toIndex);

        if (fromItem == null) return;

        if (!CanPlaceInSlot(fromItem, toType)) return;
        if (!CanPlaceInSlot(toItem, fromType)) return;

        bool isStashUsed = fromType == InventorySlotType.Stash || toType == InventorySlotType.Stash;

        // GDD 6.7: in the stash the same items join into one stack.
        if (isStashUsed && toItem != null && TryJoinStacks(fromItem, toItem))
        {
            if (fromItem.amount <= 0)
            {
                SetSlotItem(fromType, fromIndex, null);
            }

            OnInventoryChange?.Invoke();
            return;
        }

        SetSlotItem(fromType, fromIndex, toItem);
        SetSlotItem(toType, toIndex, fromItem);

        OnInventoryChange?.Invoke();
    }

    // GDD 4.12: a container slot cannot be used until it has been searched.
    private bool IsSlotUsable(InventorySlotType type, int index)
    {
        if (type != InventorySlotType.Container) return true;

        return OpenContainer != null && !OpenContainer.IsHidden(index);
    }

    // Null when the slot is empty or not searched yet.
    private InventoryItem GetSlotItem(InventorySlotType type, int index)
    {
        if (!IsSlotUsable(type, index)) return null;

        if (type == InventorySlotType.Container) return OpenContainer.GetItem(index);

        List<InventoryItem> list = GetList(type);

        if (index >= list.Count) return null;

        return list[index];
    }

    // Null empties the slot. The backpack and the weapons have no gaps, so there the next items move up.
    private void SetSlotItem(InventorySlotType type, int index, InventoryItem item)
    {
        if (type == InventorySlotType.Container)
        {
            OpenContainer.SetItem(index, item);
            return;
        }

        List<InventoryItem> list = GetList(type);

        // GDD 3.8: a weapon in the stash is never jammed.
        if (type == InventorySlotType.Stash && item != null)
        {
            item.isJammed = false;
        }

        if (item == null)
        {
            list.RemoveAt(index);
        }
        else if (index < list.Count)
        {
            list[index] = item;
        }
        else
        {
            list.Add(item);
        }
    }

    // Moves between any two slots of the inventory screen.
    public void MoveBetweenSlots(InventoryUISlot from, InventoryUISlot to)
    {
        if (from.slotType == InventorySlotType.Attachment)
        {
            // GDD 4.12: a fitted attachment goes to the backpack first.
            if (to.slotType == InventorySlotType.Container) return;

            if (to.slotType == InventorySlotType.Normal || to.slotType == InventorySlotType.Stash)
            {
                RemoveAttachment(from.slotIndex, from.attachmentSlot, to.slotType, to.slotIndex);
            }
            else
            {
                MoveAttachment(from.slotIndex, to.slotIndex, from.attachmentSlot);
            }

            return;
        }

        bool isLoose = from.slotType == InventorySlotType.Normal || from.slotType == InventorySlotType.Stash;
        InventoryItem fromItem = GetSlotItem(from.slotType, from.slotIndex);
        bool isAttachment = isLoose && fromItem != null && fromItem.itemData is AttachmentData;

        if (isAttachment && (to.slotType == InventorySlotType.Weapon || to.slotType == InventorySlotType.Attachment))
        {
            FitAttachment(from.slotType, from.slotIndex, to.slotIndex);
            return;
        }

        if (to.slotType == InventorySlotType.Attachment) return;

        TryMoveItem(from.slotType, from.slotIndex, to.slotType, to.slotIndex);
    }

    // GDD 3.7: backpack or stash -> weapon. An attachment that is already there takes its place.
    private void FitAttachment(InventorySlotType fromType, int fromIndex, int weaponIndex)
    {
        if (weaponIndex >= weaponSlots.Count) return;

        InventoryItem weapon = weaponSlots[weaponIndex];
        List<InventoryItem> fromList = GetList(fromType);
        AttachmentData attachment = (AttachmentData)fromList[fromIndex].itemData;

        if (!CanFit(weapon, attachment)) return;

        AttachmentData oldAttachment = weapon.GetAttachment(attachment.slot);
        int freeSlots = inventorySize - inventory.Count;

        if (oldAttachment == null && fromType == InventorySlotType.Normal)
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
            fromList.RemoveAt(fromIndex);
        }
        else
        {
            fromList[fromIndex] = new InventoryItem(oldAttachment, 1);
        }

        ReturnExtraRounds(weapon);
        OnInventoryChange?.Invoke();
    }

    // GDD 3.7: weapon -> backpack or stash. Placed on an attachment that fits the same slot, the two swap.
    private void RemoveAttachment(int weaponIndex, AttachmentSlot slot, InventorySlotType toType, int toIndex)
    {
        if (weaponIndex >= weaponSlots.Count) return;

        InventoryItem weapon = weaponSlots[weaponIndex];
        AttachmentData attachment = weapon.GetAttachment(slot);

        if (attachment == null) return;

        List<InventoryItem> toList = GetList(toType);

        if (toIndex < toList.Count && toList[toIndex].itemData is AttachmentData other)
        {
            if (other.slot == slot && CanFit(weapon, other))
            {
                FitAttachment(toType, toIndex, weaponIndex);
                return;
            }
        }

        // Rounds that do not fit the magazine any more always go to the backpack.
        int freeSlots = inventorySize - inventory.Count;

        if (toType == InventorySlotType.Stash)
        {
            if (stash.Count >= stashSize) return;
        }
        else
        {
            freeSlots--;

            if (freeSlots < 0) return;
        }

        weapon.SetAttachment(slot, null);

        if (!HasRoomForExtraRounds(weapon, freeSlots))
        {
            weapon.SetAttachment(slot, attachment);
            return;
        }

        toList.Add(new InventoryItem(attachment, 1));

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
        InventoryItem item = GetSlotItem(InventorySlotType.Container, index);

        if (item == null) return false;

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
            OpenContainer.SetItem(index, null);
        }

        OnInventoryChange?.Invoke();

        return isTaken;
    }

    // Only what has already been revealed.
    public void TakeAllFromContainer()
    {
        if (OpenContainer == null) return;

        CancelPick();

        for (int i = 0; i < LootContainer.SlotCount; i++)
        {
            TakeFromContainer(i);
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

    /*---Stash (GDD 6.7)---*/

    // The items a player brings into the level.
    public void SetLoadout(List<InventoryItem> weapons, List<InventoryItem> backpack)
    {
        weaponSlots.Clear();
        weaponSlots.AddRange(weapons);

        inventory.Clear();
        inventory.AddRange(backpack);

        OnInventoryChange?.Invoke();
    }

    // GDD 3.2: fills the weapons in the weapon slots at the start of a run, from the backpack first and then from the saved stash.
    public void FillMagazines(List<SavedItem> savedStash)
    {
        foreach (InventoryItem weapon in weaponSlots)
        {
            AmmoData ammoItem = GetAmmoItem(weapon);
            int missing = weapon.GetMagazineSize() - weapon.currentAmmo;

            if (ammoItem == null || missing <= 0) continue;

            int taken = RemoveFromInventory(ammoItem, missing);

            taken += SavedItem.Take(savedStash, ammoItem, missing - taken);

            weapon.currentAmmo += taken;
        }

        OnInventoryChange?.Invoke();
    }

    // GDD 3.2: on extraction the rounds of every carried weapon become ammo in the backpack. What does not fit
    // goes to the saved stash, and if that is full too, it stays in the weapon.
    public void UnloadWeapons(List<SavedItem> savedStash, int savedStashSize)
    {
        // A copy, because the ammo is added to the backpack on the way.
        List<InventoryItem> carried = new List<InventoryItem>(weaponSlots);
        carried.AddRange(inventory);

        foreach (InventoryItem weapon in carried)
        {
            if (!(weapon.itemData is WeaponData)) continue;

            AmmoData ammoItem = GetAmmoItem(weapon);

            if (ammoItem == null) continue;

            int left = PutInBackpack(ammoItem, weapon.currentAmmo);

            weapon.currentAmmo = SavedItem.Add(savedStash, savedStashSize, ammoItem, left);
        }

        OnInventoryChange?.Invoke();
    }

    // Started stacks first, then free slots. Returns what did not fit.
    private int PutInBackpack(ItemData itemData, int amount)
    {
        foreach (InventoryItem item in inventory)
        {
            if (item.itemData != itemData) continue;

            int added = Mathf.Min(amount, itemData.stackSize - item.amount);

            item.amount += added;
            amount -= added;
        }

        while (amount > 0 && inventory.Count < inventorySize)
        {
            int added = Mathf.Min(amount, itemData.stackSize);

            inventory.Add(new InventoryItem(itemData, added));
            amount -= added;
        }

        return amount;
    }

    // Fills started stacks first, then a free slot. Returns true if the whole item fitted.
    private bool AddToStash(InventoryItem item)
    {
        foreach (InventoryItem stashItem in stash)
        {
            if (TryJoinStacks(item, stashItem) && item.amount <= 0) return true;
        }

        if (stash.Count >= stashSize) return false;

        item.isJammed = false;
        stash.Add(item);

        return true;
    }

    // Moves as much as fits. False when the two cannot be joined.
    private static bool TryJoinStacks(InventoryItem from, InventoryItem to)
    {
        if (from == to || from.itemData != to.itemData) return false;

        int moved = Mathf.Min(from.amount, to.itemData.stackSize - to.amount);

        if (moved <= 0) return false;

        to.amount += moved;
        from.amount -= moved;

        return true;
    }

    // From the backpack, a weapon slot or an attachment slot. What does not fit stays. True if all of it was stored.
    public bool StoreInStash(InventoryUISlot slot)
    {
        if (slot.slotType == InventorySlotType.Attachment)
        {
            RemoveAttachment(slot.slotIndex, slot.attachmentSlot, InventorySlotType.Stash, stash.Count);

            return weaponSlots[slot.slotIndex].GetAttachment(slot.attachmentSlot) == null;
        }

        return StoreInStash(slot.slotType, slot.slotIndex);
    }

    private bool StoreInStash(InventorySlotType type, int index)
    {
        InventoryItem item = GetSlotItem(type, index);

        if (item == null) return false;

        bool isStored = AddToStash(item);

        if (isStored)
        {
            SetSlotItem(type, index, null);
        }

        OnInventoryChange?.Invoke();

        return isStored;
    }

    // The whole loadout. False if something did not fit.
    public bool StoreAllInStash()
    {
        bool isAllStored = true;

        foreach (InventorySlotType type in new[] { InventorySlotType.Weapon, InventorySlotType.Normal })
        {
            // From the end, because the next items move up.
            for (int i = GetList(type).Count - 1; i >= 0; i--)
            {
                if (!StoreInStash(type, i))
                {
                    isAllStored = false;
                }
            }
        }

        return isAllStored;
    }

    // To the first free place of the loadout. What does not fit stays. True if all of it was taken.
    public bool TakeFromStash(int index)
    {
        InventoryItem item = GetSlotItem(InventorySlotType.Stash, index);

        if (item == null) return false;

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
            stash.RemoveAt(index);
        }

        OnInventoryChange?.Invoke();

        return isTaken;
    }

    // GDD 6.7, item menu: a weapon needs a free weapon slot, an attachment a weapon that can take it,
    // anything else some room in the backpack.
    public bool CanEquip(int stashIndex)
    {
        InventoryItem item = GetSlotItem(InventorySlotType.Stash, stashIndex);

        if (item == null) return false;

        if (item.itemData is WeaponData) return weaponSlots.Count < weaponSlotsSize;
        if (item.itemData is AttachmentData attachment) return FindWeaponFor(attachment) >= 0;

        return HasRoom(inventory, inventorySize, item.itemData);
    }

    // True if all of it was equipped.
    public bool Equip(int stashIndex)
    {
        if (!CanEquip(stashIndex)) return false;

        InventoryItem item = stash[stashIndex];

        if (item.itemData is AttachmentData attachment)
        {
            int weaponIndex = FindWeaponFor(attachment);

            FitAttachment(InventorySlotType.Stash, stashIndex, weaponIndex);

            return weaponSlots[weaponIndex].GetAttachment(attachment.slot) == attachment;
        }

        return TakeFromStash(stashIndex);
    }

    public bool HasRoomInStash(ItemData itemData)
    {
        return HasRoom(stash, stashSize, itemData);
    }

    // The first weapon that can take it, -1 when there is none.
    private int FindWeaponFor(AttachmentData attachment)
    {
        return weaponSlots.FindIndex(weapon => CanFit(weapon, attachment));
    }

    // For at least a part of a stack.
    private static bool HasRoom(List<InventoryItem> items, int size, ItemData itemData)
    {
        return items.Count < size || items.Exists(item => item.itemData == itemData && item.amount < itemData.stackSize);
    }

    // Into the other player's stash. What does not fit stays. True if all of it was given.
    public bool GiveTo(InventoryUISlot slot, InventoryManager receiver)
    {
        InventoryItem item = GetSlotItem(slot.slotType, slot.slotIndex);

        if (item == null) return false;

        bool isGiven = receiver.AddToStash(item);

        if (isGiven)
        {
            SetSlotItem(slot.slotType, slot.slotIndex, null);
        }

        OnInventoryChange?.Invoke();
        receiver.OnInventoryChange?.Invoke();

        return isGiven;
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
                HoldItem(slot.Item);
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
        HoldItem(null);
    }

    public void HoldItem(InventoryItem item)
    {
        HeldItem = item;

        OnHeldItemChange?.Invoke();
    }

    // GDD 3.7: an attachment is grabbed that the weapon in this weapon slot cannot take.
    public bool IsBlockedForHeldItem(int weaponIndex)
    {
        if (HeldItem == null || weaponIndex >= weaponSlots.Count) return false;

        return HeldItem.itemData is AttachmentData attachment && !CanFit(weaponSlots[weaponIndex], attachment);
    }
}
