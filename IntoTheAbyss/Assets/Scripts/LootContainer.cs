using System.Collections.Generic;
using UnityEngine;

// GDD 4.12: a container in the level that players search for loot, slot by slot.
public class LootContainer : MonoBehaviour, IInteractable
{
    public const int SlotCount = 4;

    [SerializeField]
    private LootContainerData _data;

    [Header("--LOOK--")]

    // Optional. Turned by this much when the container is opened for the first time.
    [SerializeField]
    private Transform _lid;
    [SerializeField]
    private Vector3 _openLidRotation = new Vector3(-110f, 0f, 0f);

    // Null = nothing in the slot. An item keeps its slot when others are taken.
    private readonly InventoryItem[] _items = new InventoryItem[SlotCount];
    private readonly bool[] _isRevealed = new bool[SlotCount];

    private bool _wasOpened;

    public LootContainerData Data
    {
        get { return _data; }
    }

    // The player who has it open, or null.
    public ContainerSearcher User { get; private set; }

    // True once every item has been revealed.
    public bool IsSearched
    {
        get { return _wasOpened && GetNextHiddenSlot() < 0; }
    }

    public bool IsEmpty
    {
        get
        {
            foreach (InventoryItem item in _items)
            {
                if (item != null) return false;
            }

            return true;
        }
    }

    public bool TryStartUse(ContainerSearcher searcher)
    {
        if (User != null && User != searcher) return false;

        User = searcher;
        return true;
    }

    public void StopUse(ContainerSearcher searcher)
    {
        if (User == searcher)
        {
            User = null;
        }
    }

    // The loot is rolled once, when the container is opened for the first time.
    public void Open()
    {
        if (_wasOpened) return;

        _wasOpened = true;

        List<InventoryItem> loot = _data.Roll(SlotCount);

        for (int i = 0; i < loot.Count; i++)
        {
            _items[i] = loot[i];
        }

        if (_lid != null)
        {
            _lid.localRotation *= Quaternion.Euler(_openLidRotation);
        }

        // GDD 5.3: weapon cases are heard by enemies nearby.
        if (_data.noiseLoudness > 0f)
        {
            NoiseSystem.EmitSound(transform.position, _data.noiseLoudness);
        }
    }

    public InventoryItem GetItem(int slot)
    {
        return _items[slot];
    }

    // Null empties the slot. An item a player puts in is always visible.
    public void SetItem(int slot, InventoryItem item)
    {
        _items[slot] = item;
        _isRevealed[slot] = true;
    }

    // There is an item in the slot that has not been found yet.
    public bool IsHidden(int slot)
    {
        return _items[slot] != null && !_isRevealed[slot];
    }

    public void Reveal(int slot)
    {
        _isRevealed[slot] = true;
    }

    // Slots are searched from left to right. -1 when nothing is hidden.
    public int GetNextHiddenSlot()
    {
        for (int i = 0; i < SlotCount; i++)
        {
            if (IsHidden(i)) return i;
        }

        return -1;
    }
}
