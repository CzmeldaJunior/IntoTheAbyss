using System;
using System.Collections.Generic;
using UnityEngine;

public class WeaponController : MonoBehaviour
{
    [SerializeField]
    private InventoryManager _inventoryManager;

    // GDD 2.8: weapon prefabs are sized for lying on the ground. In the hands they are smaller.
    [SerializeField]
    private float _handScale = 0.52f;

    // How far in front of this object the right hand holds the weapon (metres, negative = closer to the body).
    [SerializeField]
    private float _gripForward = -0.244f;

    private List<InventoryItem> _inventoryWeapons = new List<InventoryItem>();

    private Dictionary<InventoryItem, Weapon> _spawnedWeapons = new Dictionary<InventoryItem, Weapon>();
    public Weapon currentWeapon;

    public event Action OnCurrentWeaponChanged;

    private int _selected = 0;

    private void OnEnable()
    {
        _inventoryManager.OnInventoryChange += RefreshInventoryWeapons;

        RefreshInventoryWeapons();
    }
    private void OnDisable()
    {
        _inventoryManager.OnInventoryChange -= RefreshInventoryWeapons;
    }

    private void RefreshInventoryWeapons()
    {
        _inventoryWeapons.Clear();

        foreach (InventoryItem item in _inventoryManager.weaponSlots)
        {
            _inventoryWeapons.Add(item);
        }

        RemoveOldWeapons();
        SpawnWeapons();
        SelectWeapon(_selected);
    }

    private void RemoveOldWeapons()
    {
        List<InventoryItem> toRemove = new List<InventoryItem>();

        //Pro kazdy item v dictionary
        foreach (InventoryItem item in _spawnedWeapons.Keys)
        {
            //pokud neni zbran v inventari pro zbrane tak se da do listu toRemove na odstraneni
            if (!_inventoryWeapons.Contains(item))
            {
                toRemove.Add(item);
            }
        }

        //odstraneni vsech gameobjektu a zapisu v dictionary (uz nejsou v inventari pro zbrane)
        foreach (InventoryItem item in toRemove)
        {
            //currentAmmo itemu se nastavi na currentAmmo fyzicke zbrane
            //predtim nez se znici aby se neztratili naboje ve chvili kdy hrac ma zbran s x naboji a da ji do inventare/ zahodi ji
            item.currentAmmo = _spawnedWeapons[item].currentAmmo;

            Destroy(_spawnedWeapons[item].gameObject);
            _spawnedWeapons.Remove(item);
        }
        
    }

    private void SpawnWeapons()
    {

        foreach (InventoryItem item in _inventoryWeapons)
        {
            // pokud uz je zbran spawnuta tak ji preskocime
            // GDD 3.7: jen se obnovi jeji attachmenty a naboje
            if (_spawnedWeapons.ContainsKey(item))
            {
                _spawnedWeapons[item].RefreshFromItem();
                continue;
            }

            GameObject created = Instantiate(item.itemData.prefab, transform);

            created.layer = 0;

            Weapon weapon = created.GetComponent<Weapon>();

            PlaceInHands(weapon);

            weapon.SetItem(item);

            _spawnedWeapons.Add(item, weapon);
        }
    }

    // GDD 2.8: shrinks the weapon and moves its grip to the right hand.
    // The muzzle stays as high as with the full size, so bullets fly at the same height.
    private void PlaceInHands(Weapon weapon)
    {
        Transform weaponTransform = weapon.transform;
        float muzzleHeight = transform.InverseTransformPoint(weapon.firePoint.position).y;

        weaponTransform.localScale *= _handScale;

        WeaponGrip grip = weapon.GetComponent<WeaponGrip>();
        Vector3 position = weaponTransform.localPosition;

        if (grip != null)
        {
            float gripForward = transform.InverseTransformPoint(grip.rightHand.position).z;

            position.z += _gripForward + grip.extraForward - gripForward;
        }

        position.y += muzzleHeight - transform.InverseTransformPoint(weapon.firePoint.position).y;

        weaponTransform.localPosition = position;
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
        if (_inventoryWeapons.Count == 0) return;

        _selected = (_selected + 1) % _inventoryWeapons.Count;

        SelectWeapon(_selected);
    }

    private void SelectWeapon(int index)
    {
        currentWeapon = null;

        if (_inventoryWeapons.Count == 0) return;

        //pokud se index dostane pres pocet zbrani v inventari pro zbrane -> nastavit na 0
        if (index >= _inventoryWeapons.Count)
        {
            index = 0;
        }

        _selected = index;

        //vybrany item zbrane podle '_selected' indexu
        InventoryItem selectedItem = _inventoryWeapons[_selected];

        //pro kazdy gameobject paru v dictionary rozhodnou zda bude visible podle toho jestli je jeho key (Inventory item) selected nebo ne
        foreach (KeyValuePair<InventoryItem, Weapon> pair in _spawnedWeapons)
        {
            pair.Value.gameObject.SetActive(pair.Key == selectedItem);
        }

        currentWeapon = _spawnedWeapons[selectedItem];

        OnCurrentWeaponChanged?.Invoke();


    }

}
