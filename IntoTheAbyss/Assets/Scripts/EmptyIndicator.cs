using System.Collections;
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

    [SerializeField]
    private float _fadeTime;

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
            Unsubscribe();

            _currentWeapon = _weaponController.currentWeapon;
            Subscribe();
        }
    }
    private void Subscribe()
    {
        if (_currentWeapon == null) return;

        _currentWeapon.OnNoAmmo += HandleIndicator;


    }
    private void Unsubscribe()
    {
        if (_currentWeapon == null) return;

        _currentWeapon.OnNoAmmo -= HandleIndicator;
    }

    private void HandleIndicator()
    {
        StartCoroutine(ShowRutine());
    }

    private IEnumerator ShowRutine()
    {
        _emptyIndicator.enabled = true;

        yield return new WaitForSeconds(_fadeTime);

        _emptyIndicator.enabled = false;
    }
}
