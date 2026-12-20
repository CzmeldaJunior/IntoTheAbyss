using UnityEngine;


public enum ItemType
{
    Consumable,
    Throwable,
    Weapon,
    Material,
    Ammo,
    Attachment
}

// GDD 4.9: None means the item has no rarity and shows no colour.
public enum ItemRarity
{
    None,
    Common,
    Uncommon,
    Rare,
    Epic,
    Legendary
}

[CreateAssetMenu(fileName = "ItemData", menuName = "Scriptable Objects/ItemData")]
public class ItemData : ScriptableObject
{
    public string itemId;
    public string itemName;

    [TextArea]
    public string description;

    public Sprite icon;
    public GameObject prefab;

    public int stackSize = 1;

    public ItemType itemType;

    // GDD 4.9
    public ItemRarity rarity;

    public bool canSpawnMultiple;
}
