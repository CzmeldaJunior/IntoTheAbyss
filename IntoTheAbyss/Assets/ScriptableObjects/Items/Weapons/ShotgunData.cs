using UnityEngine;

[CreateAssetMenu(fileName = "ShotgunData", menuName = "Scriptable Objects/ShotgunData")]
public class ShotgunData : WeaponData
{
    [Header("--SHOTGUN SETTINGS--")]

    //pocet broku v jednom vystrelu, kazdy brok dava plny damage
    [Min(1)]
    public int pelletCount = 8;
}
