using System;
using UnityEngine;

public class InteractionManager : MonoBehaviour
{
    [SerializeField]
    private float _radius;

    [SerializeField]
    private InventoryManager _inventoryManager;

    public LayerMask interactionLayer;

    [SerializeField]
    private Color _cannotPickUpColor = Color.red;

    [SerializeField]
    private ContainerSearcher _containerSearcher;

    private WorldItem _target;

    // GDD 4.12: the highlighted loot container. Only one of the two targets is set at a time.
    private LootContainer _targetContainer;

    private Color _targetNormalColor;

    // GDD 6.5: the item tooltip follows the highlighted item.
    public event Action<WorldItem> OnTargetChanged;

    // GDD 4.12, 6.5: the same for the highlighted loot container.
    public event Action<LootContainer> OnTargetContainerChanged;

    public LootContainer TargetContainer
    {
        get { return _targetContainer; }
    }

    public ContainerSearcher Searcher
    {
        get { return _containerSearcher; }
    }

    // GDD 4.12: false while the other player is using the highlighted container ("In use").
    public bool CanUseTargetContainer
    {
        get
        {
            if (_targetContainer == null) return false;

            return _targetContainer.User == null || _targetContainer.User == _containerSearcher;
        }
    }

    public WorldItem Target
    {
        get { return _target; }
    }

    // GDD 4.6, 6.5: false when the inventory has no room for the highlighted item (red outline, "Inventory full").
    public bool CanPickUpTarget
    {
        get { return _target != null && _inventoryManager.HasRoomFor(_target.itemData); }
    }

    public void TryInteract()
    {
        int amountLeft;

        // GDD 4.12: pressing Interact again stops the search.
        if (_containerSearcher.IsSearching)
        {
            _containerSearcher.StopSearch();
            return;
        }

        if (_targetContainer != null)
        {
            _containerSearcher.Interact(_targetContainer);
            return;
        }

        if (_target == null) return;

        if (_target.itemData.itemType == ItemType.Weapon)
        {
            Weapon weapon = _target.GetComponent<Weapon>();

            amountLeft = _inventoryManager.AddToInventory(_target.itemData, 1, weapon.currentAmmo, weapon.Durability);
        }
        else
        {
            amountLeft = _inventoryManager.AddToInventory(_target.itemData, _target.amount);
        }

        if (amountLeft <= 0)
        {
            Destroy(_target.gameObject);

            _target = null;
            OnTargetChanged?.Invoke(null);
        }
        else
        {
            _target.amount = amountLeft;
        }

        
    }

    private void FindInteractable()
    {
        Vector3 center = transform.position;

        Collider[] found = Physics.OverlapSphere(center, _radius, interactionLayer);

        WorldItem closestItem = null;
        LootContainer closestContainer = null;
        float bestDistance = _radius;

        foreach(var item in found)
        {
            if(item.TryGetComponent<WorldItem>(out var wItem))
            {
                float distance = Vector3.Distance(item.transform.position, center);

                if (distance < bestDistance)
                {
                    bestDistance = distance;

                    closestItem = wItem;
                    closestContainer = null;
                }
            }
            else if (item.TryGetComponent<LootContainer>(out var container))
            {
                float distance = Vector3.Distance(item.transform.position, center);

                if (distance < bestDistance)
                {
                    bestDistance = distance;

                    closestContainer = container;
                    closestItem = null;
                }
            }
        }

        if (closestContainer != _targetContainer)
        {
            // The item goes first, so only one of the two is highlighted.
            if (closestContainer != null && _target != null)
            {
                SetOutline(_target, false);
                _target = null;
                OnTargetChanged?.Invoke(null);
            }

            SetOutline(_targetContainer, false);

            _targetContainer = closestContainer;

            SetOutline(_targetContainer, true);

            OnTargetContainerChanged?.Invoke(_targetContainer);
        }

        if (closestItem != _target)
        {
            SetOutline(_target, false);

            _target = closestItem;

            SetOutline(_target, true);

            OnTargetChanged?.Invoke(_target);
        }

        UpdateOutlineColor();
    }

    // GDD 4.6: the outline turns red when the highlighted item cannot be picked up (no room in the inventory).
    // GDD 4.12: a container turns red while the other player is using it.
    private void UpdateOutlineColor()
    {
        if (_targetContainer != null && _targetContainer.TryGetComponent<Outline>(out var containerOutline))
        {
            if (CanUseTargetContainer)
            {
                containerOutline.OutlineColor = _targetNormalColor;
            }
            else
            {
                containerOutline.OutlineColor = _cannotPickUpColor;
            }
        }

        if (_target == null) return;

        if (_target.TryGetComponent<Outline>(out var iOutline))
        {
            Color wanted;

            if (_inventoryManager.HasRoomFor(_target.itemData))
            {
                wanted = _targetNormalColor;
            }
            else
            {
                wanted = _cannotPickUpColor;
            }

            if (iOutline.OutlineColor != wanted)
                iOutline.OutlineColor = wanted;
        }
    }

    private void SetOutline(Component item, bool isOn)
    {
        if (item == null) return;

        if (item.TryGetComponent<Outline>(out var iOutline))
        {
            if (isOn)
                _targetNormalColor = iOutline.OutlineColor;
            else
                iOutline.OutlineColor = _targetNormalColor;

            iOutline.enabled = isOn;
        }
    }

    private void Update()
    {
        FindInteractable();
    }
}
