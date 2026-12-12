using UnityEngine;
using UnityEngine.UI;

public class ReloadIndicator : MonoBehaviour
{
    [SerializeField]
    private WeaponController _weaponController;

    [SerializeField]
    private Image _reloadFill;

    private Weapon _currentWeapon;

    private void OnEnable()
    {
        _weaponController.OnCurrentWeaponChanged += SetCurrentWeapon;
        Subscribe();
    }
    private void OnDisable()
    {
        _weaponController.OnCurrentWeaponChanged -= SetCurrentWeapon;
        Unsubscribe();
        _currentWeapon = null;
    }

    private void SetCurrentWeapon()
    {
        if (_currentWeapon != _weaponController.currentWeapon)
        {
            Unsubscribe();
            _reloadFill.enabled = false;

            _currentWeapon = _weaponController.currentWeapon;
            Subscribe();
        }

        
    }
    private void Subscribe()
    {
        if (_currentWeapon == null) return;

        _currentWeapon.OnReloadProgress += HandleIndicator;


    }
    private void Unsubscribe()
    {
        if (_currentWeapon == null) return;

        _currentWeapon.OnReloadProgress -= HandleIndicator;
    }

    private void HandleIndicator(float progress)
    {
        _reloadFill.enabled = progress < 1f;

        _reloadFill.fillAmount = progress;
    }

}
