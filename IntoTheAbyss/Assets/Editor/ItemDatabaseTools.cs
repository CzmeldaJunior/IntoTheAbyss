using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

// GDD 6.7: Editor tools for the stash. Not part of the built game.
public static class ItemDatabaseTools
{
    private const string DatabasePath = "Assets/ScriptableObjects/Items/ItemDatabase.asset";

    // A few of the 60 slots stay free.
    private const int TestItemCount = 54;

    // Run after adding a new item. An itemId that is already set never changes, saved characters depend on it.
    [MenuItem("Tools/Into the Abyss/Update Item Database")]
    public static void UpdateDatabase()
    {
        ItemDatabase database = AssetDatabase.LoadAssetAtPath<ItemDatabase>(DatabasePath);

        if (database == null)
        {
            database = ScriptableObject.CreateInstance<ItemDatabase>();
            AssetDatabase.CreateAsset(database, DatabasePath);
        }

        List<ItemData> items = new List<ItemData>();
        HashSet<string> usedIds = new HashSet<string>();

        foreach (string guid in AssetDatabase.FindAssets("t:ItemData"))
        {
            ItemData item = AssetDatabase.LoadAssetAtPath<ItemData>(AssetDatabase.GUIDToAssetPath(guid));

            if (string.IsNullOrEmpty(item.itemId))
            {
                item.itemId = item.name;
                EditorUtility.SetDirty(item);
            }

            if (!usedIds.Add(item.itemId))
            {
                Debug.LogError("Two items have the itemId " + item.itemId + ". Change the newer one: " + AssetDatabase.GetAssetPath(item));
            }

            items.Add(item);
        }

        items.Sort((a, b) => string.CompareOrdinal(a.itemId, b.itemId));

        database.items = items;
        EditorUtility.SetDirty(database);
        AssetDatabase.SaveAssets();

        Debug.Log("Item database: " + items.Count + " items.");
    }

    // For testing: only characters who have nothing at all get items, so nobody's stash is overwritten.
    [MenuItem("Tools/Into the Abyss/Fill Empty Stashes (Test)")]
    public static void FillEmptyStashes()
    {
        ItemDatabase database = AssetDatabase.LoadAssetAtPath<ItemDatabase>(DatabasePath);
        int filled = 0;

        foreach (CharacterData character in CharacterStorage.LoadAll())
        {
            if (character.stash.Count + character.loadoutBackpack.Count + character.loadoutWeapons.Count > 0) continue;

            character.stash = CreateTestItems(database);
            CharacterStorage.Save(character);
            filled++;
        }

        Debug.Log("Filled stashes: " + filled + ".");
    }

    // The stash screen keeps its own copy of the items, so the files must not change while the game runs.
    [MenuItem("Tools/Into the Abyss/Fill Empty Stashes (Test)", true)]
    private static bool CanFillEmptyStashes()
    {
        return !EditorApplication.isPlaying;
    }

    // One of every weapon, a stack of everything else and level 1 attachments up to TestItemCount.
    public static List<SavedItem> CreateTestItems(ItemDatabase database)
    {
        List<SavedItem> savedItems = new List<SavedItem>();

        foreach (ItemType itemType in new[] { ItemType.Weapon, ItemType.Ammo, ItemType.Consumable, ItemType.Throwable, ItemType.Material, ItemType.Attachment })
        {
            foreach (ItemData item in database.items)
            {
                if (item.itemType != itemType || savedItems.Count >= TestItemCount) continue;
                if (itemType == ItemType.Attachment && !item.name.EndsWith("Lvl1", StringComparison.Ordinal)) continue;

                WeaponData weapon = item as WeaponData;

                if (weapon != null)
                {
                    savedItems.Add(SavedItem.FromItem(new InventoryItem(item, 1, weapon.magazineSize, UnityEngine.Random.Range(30, 101))));
                }
                else
                {
                    savedItems.Add(SavedItem.FromItem(new InventoryItem(item, item.stackSize)));
                }
            }
        }

        return savedItems;
    }
}
