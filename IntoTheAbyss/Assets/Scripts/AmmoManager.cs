using System.Linq;
using UnityEngine;

public class AmmoManager : MonoBehaviour
{
    [SerializeField]
    private InventoryManager _inventoryManager;

    public int lightAmmoCount;
    public int mediumAmmoCount;
    public int HeavyAmmoCount;
    public int shotgunShellsCount;

    private void OnEnable()
    {
        _inventoryManager.OnInventoryChange += CheckInventoryForAmmo;

        CheckInventoryForAmmo();
    }
    private void OnDisable()
    {
        _inventoryManager.OnInventoryChange -= CheckInventoryForAmmo;
    }

    private void CheckInventoryForAmmo()
    {
        lightAmmoCount = 0;
        mediumAmmoCount = 0;
        HeavyAmmoCount = 0;
        shotgunShellsCount = 0;

        foreach (var slot in _inventoryManager.inventory)
        {
            if (slot.itemData is AmmoData ammoData)
            {
                switch (ammoData.ammoType)
                {
                    case AmmoType.Light:
                        lightAmmoCount += slot.amount;
                        break;

                    case AmmoType.Medium:
                        mediumAmmoCount += slot.amount;
                        break;

                    case AmmoType.Heavy:
                        HeavyAmmoCount += slot.amount;
                        break;

                    case AmmoType.ShotgunShells:
                        shotgunShellsCount += slot.amount;
                        break;
                }
            }

        }
    }

    public int GetAmmo(AmmoType ammoType)
    {
        switch (ammoType)
        {
            case AmmoType.Light:
                return lightAmmoCount;
            case AmmoType.Medium:
                return mediumAmmoCount;
            case AmmoType.Heavy:
                return HeavyAmmoCount;
            case AmmoType.ShotgunShells:
                return shotgunShellsCount;
            default: 
                return 0;
        }
    }

    public int RemoveAmmo(AmmoType ammoType, int count)
    {
        int remainingAmmoToRemove = count;

        foreach (var slot in _inventoryManager.inventory.OrderBy(item => item.amount))
        {
            if (slot.itemData is AmmoData ammoData && ammoData.ammoType == ammoType)
            {
                int amountToRemoveFromSlot = Mathf.Min(slot.amount, remainingAmmoToRemove);

                slot.amount -= amountToRemoveFromSlot;
                remainingAmmoToRemove -= amountToRemoveFromSlot;

                if (remainingAmmoToRemove <= 0)
                    break;
            }
        }

        _inventoryManager.inventory.RemoveAll(item => item.amount <= 0);

        CheckInventoryForAmmo();

        _inventoryManager.NotifyInventoryChanged();

        return count - remainingAmmoToRemove;

        


    }
}
