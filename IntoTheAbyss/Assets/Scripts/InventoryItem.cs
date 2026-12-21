using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using UnityEngine;

[System.Serializable]
public class InventoryItem
{
    public ItemData itemData;
    public int amount;

    //[NonSerialized]
    public int currentAmmo;

    // GDD 3.8: only used by weapons.
    public int durability = DurabilityData.Max;
    public bool isJammed;

    // GDD 3.7: fitted attachments of a weapon, at most one per slot.
    public List<AttachmentData> attachments = new List<AttachmentData>();

    //Basic loot
    public InventoryItem(ItemData data, int amount)
    {
        itemData = data;
        this.amount = amount;
    }
    //Weapons
    public InventoryItem(ItemData data, int amount, int currentAmmo, int durability /*attachmenty*/)
    {
        itemData = data;
        this.amount = amount;
        this.currentAmmo = currentAmmo;
        this.durability = durability;
    }

    public AttachmentData GetAttachment(AttachmentSlot slot)
    {
        return attachments.Find(attachment => attachment.slot == slot);
    }

    // Replaces whatever is in the slot. Null empties it.
    public void SetAttachment(AttachmentSlot slot, AttachmentData newAttachment)
    {
        attachments.RemoveAll(attachment => attachment.slot == slot);

        if (newAttachment != null)
        {
            attachments.Add(newAttachment);
        }
    }

    // GDD 3.7: bonuses to the same stat add up.
    public float SumBonus(Func<AttachmentData, float> getBonus)
    {
        float sum = 0f;

        foreach (AttachmentData attachment in attachments)
        {
            sum += getBonus(attachment);
        }

        return sum;
    }

    // GDD 3.7: ammo capacity with the fitted attachments, rounded up.
    public int GetMagazineSize()
    {
        WeaponData weaponData = itemData as WeaponData;

        if (weaponData == null) return 0;

        float size = weaponData.magazineSize * (1f + SumBonus(attachment => attachment.magazineSizeBonus));

        // The small number stops float errors from rounding an exact 15 up to 16.
        return Mathf.CeilToInt(size - 0.001f);
    }
}
