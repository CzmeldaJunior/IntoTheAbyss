using System;
using UnityEngine;

// GDD 4.12: lets one player search loot containers and opens the loot window.
// Pressing Interact again, moving or taking damage (except poison) stops the search.
public class ContainerSearcher : MonoBehaviour
{
    [SerializeField]
    private PlayerInput _player;
    [SerializeField]
    private ConsumableUser _consumableUser;
    [SerializeField]
    private ThrowController _throwController;

    // A player who presses Interact while walking has this long to stop.
    [SerializeField]
    private float _stopTime = 0.3f;
    // Moving farther than this from the starting place stops the search.
    [SerializeField]
    private float _maxMove = 0.2f;

    // 0..1 while searching, 1 when finished or stopped (same idea as ConsumableUser.OnUseProgress).
    public event Action<float> OnSearchProgress;

    // The container being searched or open in the loot window, or null.
    private LootContainer _container;

    private bool _isSearching;
    private bool _isOpen;

    private Vector3 _startPosition;
    private float _startTime;

    public bool IsSearching
    {
        get { return _isSearching; }
    }

    private void OnEnable()
    {
        _player.OnDamaged += HandleDamage;
    }

    private void OnDisable()
    {
        _player.OnDamaged -= HandleDamage;

        StopSearch();
        Release();
    }

    public void Interact(LootContainer container)
    {
        if (_container != null) return;
        if (_consumableUser.IsUsing) return;
        if (!container.TryStartUse(this)) return;

        _throwController.CancelAim();

        // An already searched container opens in the next Update, not in the middle of the button press,
        // because the same button is also used in the inventory.
        _container = container;
        _isSearching = !container.IsSearched;

        _startPosition = transform.position;
        _startTime = Time.time;
    }

    public void StopSearch()
    {
        if (!_isSearching) return;

        _isSearching = false;
        Release();

        OnSearchProgress?.Invoke(1f);
    }

    // Called when the loot window closes.
    public void Release()
    {
        _isOpen = false;

        if (_container == null) return;

        _container.StopUse(this);
        _container = null;
    }

    private void Update()
    {
        if (_container == null || _isOpen) return;

        if (_isSearching)
        {
            if (HasMoved())
            {
                StopSearch();
                return;
            }

            float progress = _container.AddSearchTime(Time.deltaTime);

            OnSearchProgress?.Invoke(progress);

            if (progress < 1f) return;

            _isSearching = false;
        }

        _isOpen = true;
        _player.OpenLootWindow(_container);
    }

    private bool HasMoved()
    {
        if (Time.time - _startTime < _stopTime)
        {
            _startPosition = transform.position;
            return false;
        }

        Vector3 move = transform.position - _startPosition;
        move.y = 0f;

        return move.magnitude > _maxMove;
    }

    private void HandleDamage()
    {
        if (_isOpen)
        {
            _player.CloseInventory();
            return;
        }

        StopSearch();
    }
}
