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

    private WorldItem _target;

    private Color _targetNormalColor;

    public void TryInteract()
    {
        int amountLeft;

        if (_target == null) return;

        if (_target.itemData.itemType == ItemType.Weapon)
        {
            amountLeft = _inventoryManager.AddToInventory(_target.itemData, 1, _target.GetComponent<Weapon>().currentAmmo);
        }
        else
        {
            amountLeft = _inventoryManager.AddToInventory(_target.itemData, _target.amount);
        }

        if (amountLeft <= 0)
        {
            Debug.LogWarning("Znicit item");

            Destroy(_target.gameObject);
        }
        else
        {
            Debug.LogWarning("Inv full");
            _target.amount = amountLeft;
        }

        
    }

    private void FindInteractable()
    {
        Vector3 center = transform.position;

        Collider[] found = Physics.OverlapSphere(center, _radius, interactionLayer);

        WorldItem closestItem = null;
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
                }
            }
        }

        

        if (closestItem != _target)
        {
            SetOutline(_target, false);

            _target = closestItem;

            SetOutline(_target, true);
        }

        UpdateOutlineColor();
    }

    // GDD 4.6: the outline turns red when the highlighted item cannot be picked up (no room in the inventory).
    private void UpdateOutlineColor()
    {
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

    private void SetOutline(WorldItem item, bool isOn)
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
