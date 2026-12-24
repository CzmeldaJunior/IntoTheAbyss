using System;
using System.Collections.Generic;
using UnityEngine;

// GDD 4.12: one item a loot container can hold.
[Serializable]
public class LootEntry
{
    public ItemData item;

    // Chance compared to the other entries of the same list.
    [Min(0f)]
    public float weight = 1f;

    [Min(1)]
    public int minAmount = 1;
    [Min(1)]
    public int maxAmount = 1;
}

// GDD 4.12: one type of loot container and what can be inside.
[CreateAssetMenu(fileName = "LootContainerData", menuName = "Scriptable Objects/LootContainerData")]
public class LootContainerData : ScriptableObject
{
    public string containerName;

    [Min(0f)]
    public float searchTime = 1.5f;

    // GDD 5.3: loudness of the noise when the search finishes, 1 = gunshot. 0 = silent.
    [Min(0f)]
    public float noiseLoudness;

    [Header("--LOOT--")]

    // How many different items are rolled from 'loot'.
    [Min(0)]
    public int minRolls;
    [Min(0)]
    public int maxRolls;

    public List<LootEntry> loot = new List<LootEntry>();

    [Header("--ONLY IN WEAPON CASES--")]

    // One of these is always inside, together with its ammo.
    public List<LootEntry> weapons = new List<LootEntry>();

    // Amounts for each kind of ammo. The weapon decides which one is used, so the weights do nothing here.
    public List<LootEntry> weaponAmmo = new List<LootEntry>();

    [Range(0f, 1f)]
    public float attachmentChance;

    public List<LootEntry> attachments = new List<LootEntry>();

    // GDD 4.12: random contents of one container. No item is in it twice.
    public List<InventoryItem> Roll(int maxItems)
    {
        List<InventoryItem> items = new List<InventoryItem>();

        RollWeapon(items);

        if (UnityEngine.Random.value < attachmentChance)
        {
            RollEntry(attachments, items);
        }

        int rolls = UnityEngine.Random.Range(minRolls, maxRolls + 1);

        for (int i = 0; i < rolls; i++)
        {
            RollEntry(loot, items);
        }

        if (items.Count > maxItems)
        {
            Debug.LogWarning(name + ": more loot than slots, the rest is left out.");
            items.RemoveRange(maxItems, items.Count - maxItems);
        }

        return items;
    }

    private void RollWeapon(List<InventoryItem> items)
    {
        LootEntry entry = PickEntry(weapons, items);

        if (entry == null) return;

        WeaponData weaponData = entry.item as WeaponData;

        if (weaponData == null)
        {
            Debug.LogWarning(name + ": " + entry.item.name + " in Weapons is not a weapon.");
            return;
        }

        // GDD 3.2, 3.8: a found weapon has random rounds and is already used.
        int rounds = UnityEngine.Random.Range(0, weaponData.magazineSize + 1);
        int durability = DurabilityData.Max;

        if (weaponData.durabilityData != null)
        {
            durability = weaponData.durabilityData.GetRandomFoundDurability();
        }

        items.Add(new InventoryItem(weaponData, 1, rounds, durability));

        LootEntry ammo = weaponAmmo.Find(ammoEntry => ammoEntry.item is AmmoData ammoData && ammoData.ammoType == weaponData.ammoType);

        if (ammo != null)
        {
            AddItem(ammo, items);
        }
    }

    private void RollEntry(List<LootEntry> entries, List<InventoryItem> items)
    {
        LootEntry entry = PickEntry(entries, items);

        if (entry == null) return;

        AddItem(entry, items);
    }

    private void AddItem(LootEntry entry, List<InventoryItem> items)
    {
        int amount = UnityEngine.Random.Range(entry.minAmount, entry.maxAmount + 1);

        items.Add(new InventoryItem(entry.item, Mathf.Clamp(amount, 1, entry.item.stackSize)));
    }

    // Weighted random entry, without the items that are already inside. Null when nothing is left.
    private LootEntry PickEntry(List<LootEntry> entries, List<InventoryItem> items)
    {
        List<LootEntry> possible = entries.FindAll(entry => entry.item != null && entry.weight > 0f
            && !items.Exists(item => item.itemData == entry.item));

        if (possible.Count == 0) return null;

        float total = 0f;

        foreach (LootEntry entry in possible)
        {
            total += entry.weight;
        }

        float roll = UnityEngine.Random.value * total;

        foreach (LootEntry entry in possible)
        {
            roll -= entry.weight;

            if (roll <= 0f) return entry;
        }

        return possible[possible.Count - 1];
    }
}
