using UnityEngine;
using UnityEngine.UI;

public class EmptyIndicator : MonoBehaviour
{
    [SerializeField]
    private Image _emptyIndicator;

    [SerializeField]
    private WeaponController _weaponController;
    [SerializeField]
    private AmmoManager _ammoManager;

    private Weapon _currentWeapon;

    private void OnEnable()
    {
        _weaponController.OnCurrentWeaponChanged += SetCurrentWeapon;
    }

    private void OnDisable()
    {
        _weaponController.OnCurrentWeaponChanged -= SetCurrentWeapon;
    }

    private void SetCurrentWeapon()
    {
        if (_currentWeapon != _weaponController.currentWeapon)
        {
            _currentWeapon = _weaponController.currentWeapon;
        }
    }

    private void HandleEmptyIndicator()
    {

    }
}
