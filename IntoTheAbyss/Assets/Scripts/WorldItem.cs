using UnityEngine;
using UnityEngine.UIElements;

public class WorldItem : MonoBehaviour, IInteractable
{
    public ItemData itemData;

    public int amount;

    // GDD 3.8: durability of a weapon placed for testing. Below 0 = random like any found weapon.
    [SerializeField]
    private int _fixedDurability = -1;

    private void Awake()
    {
        // GDD 7.1
        HiddenInFog.AddTo(gameObject);

        if (itemData.canSpawnMultiple)
        {
            // GDD 4.2: a stack on the ground holds 1 up to the item's stack size.
            amount = Random.Range(1, itemData.stackSize + 1);
        }
        else
        {
            amount = 1;
        }

        // GDD 3.2: a weapon on the ground has a random number of rounds, from empty to a full magazine.
        WeaponData weaponData = itemData as WeaponData;

        if (weaponData != null && TryGetComponent<Weapon>(out Weapon weapon))
        {
            weapon.currentAmmo = Random.Range(0, weaponData.magazineSize + 1);
            weapon.SetDurability(GetStartDurability(weaponData));
        }
    }

    // GDD 3.8: a found weapon is already used.
    private int GetStartDurability(WeaponData weaponData)
    {
        if (_fixedDurability >= 0) return Mathf.Min(_fixedDurability, DurabilityData.Max);

        if (weaponData.durabilityData == null) return DurabilityData.Max;

        return weaponData.durabilityData.GetRandomFoundDurability();
    }
}
