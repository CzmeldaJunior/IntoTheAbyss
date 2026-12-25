using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// GDD 6.1: health, weapon in hand and the hold-to-inspect rows of one player.
// The quick-use slots are HotbarUI, the status rings are StatusEffectList.
public class PlayerHUD : MonoBehaviour
{
    private const float LowHealth = 0.35f;
    private const float LowMagazine = 0.25f;
    private const float HealthLineSpeed = 3f;
    private const float StaminaFadeSpeed = 4f;

    [SerializeField]
    private PlayerInput _player;
    [SerializeField]
    private WeaponController _weaponController;
    [SerializeField]
    private AmmoManager _ammoManager;
    [SerializeField]
    private InventoryManager _inventoryManager;

    // Everything that disappears while this player's inventory is open.
    [SerializeField]
    private GameObject _content;

    [Header("--HEALTH--")]

    [SerializeField]
    private TMP_Text _healthText;
    [SerializeField]
    private Image _healthLine;

    [Header("--STAMINA (GDD 2.6)--")]

    [SerializeField]
    private PlayerStamina _stamina;
    [SerializeField]
    private Image _staminaLine;
    // Fades the whole stamina line (fill and track) in and out.
    [SerializeField]
    private CanvasGroup _staminaGroup;
    [SerializeField]
    private Color _staminaColor = Color.white;

    [Header("--WEAPON--")]

    [SerializeField]
    private GameObject _weaponRoot;
    [SerializeField]
    private Image _weaponIcon;
    [SerializeField]
    private Vector2 _weaponIconSize = new Vector2(150f, 56f);
    [SerializeField]
    private GameObject _ammoRoot;
    [SerializeField]
    private TMP_Text _magazineText;
    [SerializeField]
    private TMP_Text _reserveText;
    [SerializeField]
    private GameObject _reloadRoot;
    [SerializeField]
    private RectTransform _reloadLine;
    // GDD 3.8: "Jammed" or "Broken" instead of the rounds.
    [SerializeField]
    private TMP_Text _conditionText;
    [SerializeField]
    private Image _durabilityLine;

    [Header("--EXTRACTION (GDD 1.1)--")]

    [SerializeField]
    private GameObject _extractionRoot;
    [SerializeField]
    private TMP_Text _extractionText;
    [SerializeField]
    private RectTransform _extractionLine;

    [Header("--STATUS--")]

    [SerializeField]
    private GameObject _statusDetails;

    [Header("--COLORS--")]

    [SerializeField]
    private Color _playerColor = Color.white;
    [SerializeField]
    private Color _textColor = Color.white;
    [SerializeField]
    private Color _dangerColor = Color.red;

    private Weapon _weapon;
    private bool _isReloading;

    // Refreshed in LateUpdate, after the weapon and ammo scripts have handled the same event.
    private bool _isDirty;

    private void OnEnable()
    {
        _player.OnHealthChanged += SetDirty;
        _weaponController.OnCurrentWeaponChanged += SetDirty;
        _inventoryManager.OnInventoryChange += SetDirty;

        _statusDetails.SetActive(false);
        _weaponRoot.SetActive(false);
        _extractionRoot.SetActive(false);

        SetDirty();
    }

    private void OnDisable()
    {
        _player.OnHealthChanged -= SetDirty;
        _weaponController.OnCurrentWeaponChanged -= SetDirty;
        _inventoryManager.OnInventoryChange -= SetDirty;

        SetWeapon(null);
    }

    private void SetDirty()
    {
        _isDirty = true;
    }

    public void SetVisible(bool isVisible)
    {
        _content.SetActive(isVisible);
        _statusDetails.SetActive(false);
    }

    // GDD 1.1: seconds left in the extraction zone, with a line that fills up.
    public void ShowExtraction(float timeInZone, float extractTime)
    {
        _extractionRoot.SetActive(true);
        _extractionText.text = Mathf.Max(1, Mathf.CeilToInt(extractTime - timeInZone)).ToString();

        SetLine(_extractionLine, Mathf.Clamp01(timeInZone / extractTime));
    }

    public void HideExtraction()
    {
        _extractionRoot.SetActive(false);
    }

    // GDD 6.3: the rows are shown only while the button is held.
    public void OnInspectStatus(InputAction.CallbackContext context)
    {
        if (context.performed)
        {
            _statusDetails.SetActive(true);
        }
        else if (context.canceled)
        {
            _statusDetails.SetActive(false);
        }
    }

    private void LateUpdate()
    {
        if (_isDirty)
        {
            _isDirty = false;

            SetWeapon(_weaponController.currentWeapon);
            UpdateHealth();
            UpdateAmmo();
            UpdateCondition();
        }

        MoveHealthLine();
        UpdateStamina();
    }

    // GDD 6.1: hidden while stamina is full, red while Exhausted.
    private void UpdateStamina()
    {
        SetLine(_staminaLine.rectTransform, Mathf.Clamp01(_stamina.Current / _stamina.Max));

        if (_stamina.IsExhausted)
        {
            _staminaLine.color = _dangerColor;
        }
        else
        {
            _staminaLine.color = _staminaColor;
        }

        float targetAlpha = 1f;

        if (_stamina.IsFull)
        {
            targetAlpha = 0f;
        }

        _staminaGroup.alpha = Mathf.MoveTowards(_staminaGroup.alpha, targetAlpha, StaminaFadeSpeed * Time.deltaTime);
    }

    private void UpdateHealth()
    {
        _healthText.text = Mathf.CeilToInt(_player.CurrentHp).ToString();

        if (IsLowHealth(_player))
        {
            _healthText.color = _dangerColor;
            _healthLine.color = _dangerColor;
        }
        else
        {
            _healthText.color = _textColor;
            _healthLine.color = _playerColor;
        }
    }

    private void MoveHealthLine()
    {
        float target = Mathf.Clamp01(_player.CurrentHp / _player.maxHp);
        float current = Mathf.MoveTowards(_healthLine.rectTransform.anchorMax.x, target, HealthLineSpeed * Time.deltaTime);

        SetLine(_healthLine.rectTransform, current);
    }

    private void SetLine(RectTransform line, float fill)
    {
        line.anchorMax = new Vector2(fill, 1f);
    }

    private void SetWeapon(Weapon weapon)
    {
        if (_weapon == weapon) return;

        if (_weapon != null)
        {
            _weapon.OnAmmoChanged -= SetDirty;
            _weapon.OnConditionChanged -= SetDirty;
            _weapon.OnReloadProgress -= ShowReload;
        }

        _weapon = weapon;

        ShowReload(1f);
        _weaponRoot.SetActive(_weapon != null);

        if (_weapon == null) return;

        _weapon.OnAmmoChanged += SetDirty;
        _weapon.OnConditionChanged += SetDirty;
        _weapon.OnReloadProgress += ShowReload;

        Sprite icon = _weapon.Data.hudIcon;

        if (icon == null)
        {
            icon = _weapon.Data.icon;
        }

        IconFitter.Fit(_weaponIcon, icon, _weaponIconSize);
    }

    private void UpdateAmmo()
    {
        if (_weapon == null) return;

        _magazineText.text = _weapon.currentAmmo.ToString();
        _reserveText.text = _ammoManager.GetAmmo(_weapon.Data.ammoType).ToString();

        if (IsLowMagazine(_weapon.currentAmmo, _weapon.MagazineSize))
        {
            _magazineText.color = _dangerColor;
        }
        else
        {
            _magazineText.color = _textColor;
        }
    }

    // GDD 3.8, 6.1: durability line under the weapon, red when the weapon is worn.
    private void UpdateCondition()
    {
        if (_weapon == null) return;

        SetLine(_durabilityLine.rectTransform, Mathf.Clamp01((float)_weapon.Durability / DurabilityData.Max));

        if (_weapon.IsWorn)
        {
            _durabilityLine.color = _dangerColor;
        }
        else
        {
            _durabilityLine.color = _textColor;
        }

        if (_weapon.IsBroken)
        {
            _conditionText.text = "Broken";
        }
        else
        {
            _conditionText.text = "Jammed";
        }

        UpdateWeaponTexts();
    }

    // Only one of these is shown: the reload line, "Jammed" / "Broken", or the rounds.
    private void UpdateWeaponTexts()
    {
        bool cannotFire = _weapon != null && (_weapon.IsBroken || _weapon.IsJammed);

        _reloadRoot.SetActive(_isReloading);
        _conditionText.gameObject.SetActive(!_isReloading && cannotFire);
        _ammoRoot.SetActive(!_isReloading && !cannotFire);
    }

    // Both are also used by the inventory.
    public static bool IsLowHealth(PlayerInput player)
    {
        return player.CurrentHp <= player.maxHp * LowHealth;
    }

    public static bool IsLowMagazine(int ammo, int magazineSize)
    {
        return ammo <= magazineSize * LowMagazine;
    }

    private void ShowReload(float progress)
    {
        _isReloading = progress < 1f;

        UpdateWeaponTexts();

        SetLine(_reloadLine, Mathf.Clamp01(progress));
    }
}
