using UnityEngine;

[CreateAssetMenu(fileName = "WeaponData", menuName = "Scriptable Objects/WeaponData")]
public class WeaponData : ItemData
{
    [Header("--WEAPON SETTINGS--")]

    public AmmoType ammoType;

    public float damage;
    public float reloadTime;
    public float fireRate;
    public int magazineSize;
    public float range;
    [Range(0f, 1f)]
    public float spread;


}
