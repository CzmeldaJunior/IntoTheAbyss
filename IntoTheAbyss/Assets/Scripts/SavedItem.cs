using System;
using System.Collections.Generic;
using UnityEngine;

// GDD 6.7: one item of the stash or the loadout, as it is written in the character's file.
// A jam is left out on purpose: weapons in the stash are never jammed (GDD 3.8).
[Serializable]
public class SavedItem
{
    public string itemId;
    public int amount;

    // Only used by weapons.
    public int rounds;
    public int durability;
    public List<string> attachmentIds = new List<string>();

    public static SavedItem FromItem(InventoryItem item)
    {
        SavedItem saved = new SavedItem();
        saved.itemId = GetId(item.itemData);
        saved.amount = item.amount;
        saved.rounds = item.currentAmmo;
        saved.durability = item.durability;

        foreach (AttachmentData attachment in item.attachments)
        {
            saved.attachmentIds.Add(GetId(attachment));
        }

        return saved;
    }

    public static List<SavedItem> FromItems(List<InventoryItem> items)
    {
        List<SavedItem> savedItems = new List<SavedItem>();

        foreach (InventoryItem item in items)
        {
            savedItems.Add(FromItem(item));
        }

        return savedItems;
    }

    // Takes items out of a saved list, smallest stacks first. Returns how much was taken.
    public static int Take(List<SavedItem> savedItems, ItemData itemData, int amount)
    {
        List<SavedItem> stacks = savedItems.FindAll(saved => saved.itemId == itemData.itemId);
        stacks.Sort((a, b) => a.amount.CompareTo(b.amount));

        int left = amount;

        foreach (SavedItem stack in stacks)
        {
            int taken = Mathf.Min(stack.amount, left);

            stack.amount -= taken;
            left -= taken;

            if (stack.amount <= 0)
            {
                savedItems.Remove(stack);
            }
        }

        return amount - left;
    }

    // Puts items into a saved list, started stacks first, then free slots. Returns what did not fit.
    public static int Add(List<SavedItem> savedItems, int slots, ItemData itemData, int amount)
    {
        foreach (SavedItem saved in savedItems)
        {
            if (saved.itemId != itemData.itemId) continue;

            int added = Mathf.Clamp(itemData.stackSize - saved.amount, 0, amount);

            saved.amount += added;
            amount -= added;
        }

        while (amount > 0 && savedItems.Count < slots)
        {
            int added = Mathf.Min(amount, itemData.stackSize);

            savedItems.Add(FromItem(new InventoryItem(itemData, added)));
            amount -= added;
        }

        return amount;
    }

    // Null when the game does not know the item.
    public InventoryItem ToItem(ItemDatabase database)
    {
        ItemData itemData = database.Find(itemId);

        if (itemData == null || amount <= 0) return null;

        InventoryItem item = new InventoryItem(itemData, amount, rounds, durability);

        foreach (string attachmentId in attachmentIds)
        {
            AttachmentData attachment = database.Find(attachmentId) as AttachmentData;

            if (attachment != null)
            {
                item.SetAttachment(attachment.slot, attachment);
            }
        }

        return item;
    }

    private static string GetId(ItemData itemData)
    {
        if (string.IsNullOrEmpty(itemData.itemId))
        {
            Debug.LogError(itemData.name + " has no itemId and cannot be saved. Run Tools > Into the Abyss > Update Item Database.");
        }

        return itemData.itemId;
    }
}
