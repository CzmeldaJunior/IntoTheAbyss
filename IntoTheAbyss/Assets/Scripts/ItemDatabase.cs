using System.Collections.Generic;
using UnityEngine;

// GDD 6.7: every item in the game by its itemId, so saved items can be found again.
// Updated with Tools > Into the Abyss > Update Item Database.
[CreateAssetMenu(fileName = "ItemDatabase", menuName = "Scriptable Objects/ItemDatabase")]
public class ItemDatabase : ScriptableObject
{
    public List<ItemData> items = new List<ItemData>();

    private Dictionary<string, ItemData> _itemsById;

    private void OnEnable()
    {
        _itemsById = null;
    }

    // Null when there is no such item.
    public ItemData Find(string itemId)
    {
        if (string.IsNullOrEmpty(itemId)) return null;

        if (_itemsById == null)
        {
            BuildLookup();
        }

        ItemData item;

        _itemsById.TryGetValue(itemId, out item);

        return item;
    }

    private void BuildLookup()
    {
        _itemsById = new Dictionary<string, ItemData>();

        foreach (ItemData item in items)
        {
            if (item != null && !string.IsNullOrEmpty(item.itemId))
            {
                _itemsById[item.itemId] = item;
            }
        }
    }
}
