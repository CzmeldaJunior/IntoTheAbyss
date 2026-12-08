using UnityEngine;

public class InteractionManager : MonoBehaviour
{
    [SerializeField]
    private float _radius;

    [SerializeField]
    private InventoryManager _inventoryManager;

    public LayerMask interactionLayer;

    private WorldItem _target;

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

        

        if (closestItem == _target) return;

        SetOutline(_target, false);

        _target = closestItem;

        SetOutline(_target, true);

    }

    private void SetOutline(WorldItem item, bool isOn)
    {
        if (item == null) return;

        if (item.TryGetComponent<Outline>(out var iOutline))
        {
            iOutline.enabled = isOn;
        }
    }

    private void Update()
    {
        FindInteractable();
    }
}
