using UnityEngine;

// GDD 4.9: the colour of each item rarity. One asset is shared by all slots and tooltips.
[CreateAssetMenu(fileName = "RarityColors", menuName = "Scriptable Objects/RarityColors")]
public class RarityColors : ScriptableObject
{
    public Color common = new Color32(0x9A, 0x9A, 0x9A, 0xFF);
    public Color uncommon = new Color32(0x4C, 0xAF, 0x50, 0xFF);
    public Color rare = new Color32(0x3D, 0x8B, 0xF2, 0xFF);
    public Color epic = new Color32(0xA6, 0x4D, 0xF0, 0xFF);
    public Color legendary = new Color32(0xF2, 0x8C, 0x28, 0xFF);

    // False for ItemRarity.None: the item shows no colour.
    public bool TryGetColor(ItemRarity rarity, out Color color)
    {
        switch (rarity)
        {
            case ItemRarity.Common:
                color = common;
                return true;
            case ItemRarity.Uncommon:
                color = uncommon;
                return true;
            case ItemRarity.Rare:
                color = rare;
                return true;
            case ItemRarity.Epic:
                color = epic;
                return true;
            case ItemRarity.Legendary:
                color = legendary;
                return true;
            default:
                color = Color.clear;
                return false;
        }
    }

    // GDD 6.2: the rarity colour laid over a slot background at the given alpha.
    // Over a see-through background it is the rarity colour at that alpha; over a solid one it mixes into it.
    public static Color Tint(Color background, Color rarityColor, float alpha)
    {
        float outAlpha = alpha + background.a * (1f - alpha);

        if (outAlpha <= 0f) return Color.clear;

        Color mixed = (rarityColor * alpha + background * background.a * (1f - alpha)) / outAlpha;
        mixed.a = outAlpha;

        return mixed;
    }
}
