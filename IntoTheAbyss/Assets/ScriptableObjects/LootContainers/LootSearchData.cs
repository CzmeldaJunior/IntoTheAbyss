using UnityEngine;

// GDD 4.12: how players search loot containers. One asset is shared by both players and all containers.
[CreateAssetMenu(fileName = "LootSearchData", menuName = "Scriptable Objects/LootSearchData")]
public class LootSearchData : ScriptableObject
{
    // Seconds to reveal one slot.
    [Min(0f)]
    public float slotSearchTime = 1.5f;
}
