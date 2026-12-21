using UnityEngine;

// GDD 3.8: how weapons wear out. One asset is shared by all weapons.
[CreateAssetMenu(fileName = "DurabilityData", menuName = "Scriptable Objects/DurabilityData")]
public class DurabilityData : ScriptableObject
{
    // Durability of a new weapon.
    public const int Max = 100;

    // Chance that a shot takes 1 durability.
    [Range(0f, 1f)]
    public float wearChance = 0.25f;

    [Header("--WORN WEAPON--")]

    // Below this the weapon can jam and its spread climbs faster.
    [Range(0, Max)]
    public int wornBelow = 50;

    // Chance to jam per shot near 0 durability. It grows evenly from 0 at 'wornBelow'.
    [Range(0f, 1f)]
    public float maxJamChance = 0.1f;

    // Multiplies the spread added by every shot.
    [Min(1f)]
    public float wornBloomMultiplier = 1.5f;

    [Header("--FOUND WEAPONS--")]

    [Range(0, Max)]
    public int minFoundDurability = 30;
    [Range(0, Max)]
    public int maxFoundDurability = 100;

    public float GetJamChance(int durability)
    {
        if (durability >= wornBelow) return 0f;

        return maxJamChance * (1f - (float)durability / wornBelow);
    }

    public int GetRandomFoundDurability()
    {
        return Random.Range(minFoundDurability, maxFoundDurability + 1);
    }
}
