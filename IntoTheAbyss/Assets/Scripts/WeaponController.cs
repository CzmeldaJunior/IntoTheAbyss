using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class WeaponController : MonoBehaviour
{
    [SerializeField]
    private InventoryManager _inventoryManager;

    public List<Weapon> weapons;

    [SerializeField]
    private List<InventoryItem> slots;
    public Weapon currentWeapon;

    private int _selected = 0;

    private void OnEnable()
    {
        _inventoryManager.OnInventoryChange += RefreshWeapons;

        RefreshWeapons();
    }
    private void OnDisable()
    {
        _inventoryManager.OnInventoryChange -= RefreshWeapons;
    }

    private void RefreshWeapons()
    {

    }

    public void Fire()
    {
        if (currentWeapon == null) return;

        currentWeapon.Shoot();
    }

    public void Reload()
    {
        if (currentWeapon == null) return;

        currentWeapon.Reload();
    }
    public void SwitchWeapon()
    {
        int index = weapons.IndexOf(currentWeapon);
        index = 1 - index;
        SelectWeapon(index);
    }

    private void Awake()
    {
        weapons = GetComponentsInChildren<Weapon>(true).ToList();
    }

    private void Start()
    {
        SelectWeapon(0);
    }

    private void SelectWeapon(int index)
    {
        if (currentWeapon != null)
        {
            currentWeapon.gameObject.SetActive(false);
        }

        currentWeapon = weapons[index];
        currentWeapon.gameObject.SetActive(true);
    }
}
