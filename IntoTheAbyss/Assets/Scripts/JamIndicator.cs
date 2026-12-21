using UnityEngine;
using UnityEngine.UI;

// GDD 3.8: the same circle arrow as ReloadIndicator with a jammed round inside.
// Full and red while the weapon in hand is jammed, white and filling while the jam is being cleared.
public class JamIndicator : MonoBehaviour
{
    [SerializeField]
    private WeaponController _weaponController;
    [SerializeField]
    private ConsumableUser _consumableUser;

    [SerializeField]
    private Image _fill;
    [SerializeField]
    private Image _symbol;

    [SerializeField]
    private Color _jammedColor = Color.red;
    [SerializeField]
    private Color _clearingColor = Color.white;

    private void OnEnable()
    {
        SetVisible(false);
    }

    private void LateUpdate()
    {
        Weapon weapon = _weaponController.currentWeapon;

        // The consumable circle is in the same place.
        bool isVisible = weapon != null && weapon.IsJammed && !_consumableUser.IsUsing;

        SetVisible(isVisible);

        if (!isVisible) return;

        if (weapon.IsClearingJam)
        {
            _fill.fillAmount = weapon.ClearJamProgress;
            SetColor(_clearingColor);
        }
        else
        {
            _fill.fillAmount = 1f;
            SetColor(_jammedColor);
        }
    }

    private void SetVisible(bool isVisible)
    {
        _fill.enabled = isVisible;
        _symbol.enabled = isVisible;
    }

    private void SetColor(Color color)
    {
        _fill.color = color;
        _symbol.color = color;
    }
}
