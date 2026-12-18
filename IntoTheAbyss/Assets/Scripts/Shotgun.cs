using UnityEngine;

public class Shotgun : Weapon
{
    private int _pelletCount = 1;

    protected override void Awake()
    {
        base.Awake();

        if (_weaponData is ShotgunData shotgunData)
        {
            _pelletCount = shotgunData.pelletCount;
        }
        else
        {
            Debug.LogWarning(name + ": Shotgun needs ShotgunData, firing a single pellet.");
        }
    }

    //kazdy brok ma vlastni nahodny smer v ramci spreadu; naboj, hluk a fire rate resi Weapon.Shoot jednou za vystrel
    protected override void ShootingLogic()
    {
        for (int i = 0; i < _pelletCount; i++)
        {
            FireRay(GetSpreadDirection());
        }
    }
}
