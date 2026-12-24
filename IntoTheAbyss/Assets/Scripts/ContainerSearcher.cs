using System;
using UnityEngine;

// GDD 4.12: opens loot containers for one player and reveals their slots one by one while the loot window is open.
// Taking damage (except poison) closes the window.
public class ContainerSearcher : MonoBehaviour
{
    [SerializeField]
    private PlayerInput _player;
    [SerializeField]
    private ThrowController _throwController;
    [SerializeField]
    private LootSearchData _searchData;

    public event Action OnSlotRevealed;

    // The container open in the loot window, or null.
    private LootContainer _container;

    private bool _isOpen;

    // Seconds spent on the slot that is being searched now.
    private float _slotTime;

    // The slot that is being searched now, -1 for none.
    public int SearchedSlot
    {
        get
        {
            if (!_isOpen) return -1;

            return _container.GetNextHiddenSlot();
        }
    }

    // 0..1 for the slot that is being searched now.
    public float SearchProgress
    {
        get
        {
            if (_searchData.slotSearchTime <= 0f) return 1f;

            return Mathf.Clamp01(_slotTime / _searchData.slotSearchTime);
        }
    }

    private void OnEnable()
    {
        _player.OnDamaged += HandleDamage;
    }

    private void OnDisable()
    {
        _player.OnDamaged -= HandleDamage;

        Release();
    }

    public void Interact(LootContainer container)
    {
        if (_container != null) return;
        if (!container.TryStartUse(this)) return;

        _throwController.CancelAim();

        // The window opens in the next Update, not in the middle of the button press,
        // because the same button is also used in the inventory.
        _container = container;
    }

    // Called when the loot window closes. A slot that was not finished starts over next time.
    public void Release()
    {
        _isOpen = false;
        _slotTime = 0f;

        if (_container == null) return;

        _container.StopUse(this);
        _container = null;
    }

    private void Update()
    {
        if (_container == null) return;

        if (!_isOpen)
        {
            _isOpen = true;
            _container.Open();
            _player.OpenLootWindow(_container);
            return;
        }

        SearchSlots();
    }

    private void SearchSlots()
    {
        int slot = _container.GetNextHiddenSlot();

        if (slot < 0) return;

        _slotTime += Time.deltaTime;

        if (_slotTime < _searchData.slotSearchTime) return;

        _slotTime = 0f;
        _container.Reveal(slot);

        OnSlotRevealed?.Invoke();
    }

    private void HandleDamage()
    {
        if (_isOpen)
        {
            _player.CloseInventory();
        }
    }
}
