using System.Collections.Generic;
using UnityEngine;

// GDD 4.12: a container in the level that players search for loot.
public class LootContainer : MonoBehaviour, IInteractable
{
    public const int SlotCount = 4;

    [SerializeField]
    private LootContainerData _data;

    [Header("--LOOK--")]

    // Optional. Turned by this much once the container has been searched.
    [SerializeField]
    private Transform _lid;
    [SerializeField]
    private Vector3 _openLidRotation = new Vector3(-110f, 0f, 0f);

    // Seconds already spent searching. Kept when the search is stopped.
    private float _searchedTime;

    private readonly List<InventoryItem> _items = new List<InventoryItem>();

    public LootContainerData Data
    {
        get { return _data; }
    }

    // What is inside, at most SlotCount items. Empty until it has been searched.
    public List<InventoryItem> Items
    {
        get { return _items; }
    }

    public bool IsSearched { get; private set; }

    // The player who is searching it or has it open, or null.
    public ContainerSearcher User { get; private set; }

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

    // Returns the progress, 0..1. At 1 the container is searched and has its loot.
    public float AddSearchTime(float seconds)
    {
        if (IsSearched) return 1f;

        _searchedTime += seconds;

        if (_searchedTime >= _data.searchTime)
        {
            FinishSearch();
            return 1f;
        }

        return _searchedTime / _data.searchTime;
    }

    private void FinishSearch()
    {
        IsSearched = true;

        _items.AddRange(_data.Roll(SlotCount));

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
}
