using System;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerInput : MonoBehaviour, IDamageable
{
    private CharacterController _characterController;
    private UnityEngine.InputSystem.PlayerInput _inputSystemPlayerInput;
    [SerializeField]
    private InventoryUI _inventoryUI;
    private Camera _mainCamera;
    [SerializeField]
    private InteractionManager _interactionManager;

    // GDD 4.7: while aiming a throwable, Look moves its landing point.
    private ThrowController _throwController;

    // GDD 6.1
    [SerializeField]
    private PlayerHUD _hud;

    [SerializeField]
    private LayerMask _groundMask;

    public float maxHp = 100f;

    float _currentHp;

    public float CurrentHp
    {
        get { return _currentHp; }
    }

    public event Action OnHealthChanged;

    // GDD 1.2: health reached 0. The object is destroyed right after.
    public event Action OnDied;

    // GDD 1.1: shows the extraction countdown.
    public PlayerHUD Hud
    {
        get { return _hud; }
    }

    private bool _isGamepad = false;

    [SerializeField]
    private float _speed;

    private Vector2 _moveInput;
    private Vector2 _lookInput;

    /*---InventoryInput---*/

    private bool menuOpened;

    /*---Consumables (GDD 4.5)---*/

    // Fired every time the player takes damage, except from poison (interrupts using a consumable).
    public event Action OnDamaged;

    // GDD 3.7: the weapon in hand can change the move speed (horizontal grip).
    private WeaponController _weaponController;

    // GDD 2.6: sprint and stamina.
    [SerializeField]
    private PlayerStamina _stamina;

    // GDD 4.12: searching loot containers.
    [SerializeField]
    private ContainerSearcher _containerSearcher;


    private void Awake()
    {
        _characterController = GetComponent<CharacterController>();
        _inputSystemPlayerInput = GetComponent<UnityEngine.InputSystem.PlayerInput>();
        _mainCamera = Camera.main;
        _throwController = GetComponent<ThrowController>();
        _weaponController = GetComponentInChildren<WeaponController>();

        _currentHp = maxHp;
    }

    // GDD 2.2: a gamepad player aims with the right stick from the moment they join, never with the mouse.
    // In Start, because the device and control scheme are paired after Awake.
    private void Start()
    {
        _isGamepad = _inputSystemPlayerInput.currentControlScheme == "Gamepad";

        // GDD 2.7
        SplitScreenCamera.AddPlayer(_inputSystemPlayerInput.playerIndex, transform);
    }
    public void OnMove(InputAction.CallbackContext context)
    {
        _moveInput = context.ReadValue<Vector2>();
    }

    // GDD 2.6: hold to sprint (left Shift / LT).
    public void OnSprint(InputAction.CallbackContext context)
    {
        if (context.performed)
        {
            _stamina.SetSprintHeld(true);
        }
        else if (context.canceled)
        {
            _stamina.SetSprintHeld(false);
        }
    }

    public void OnLook(InputAction.CallbackContext context)
    {
        _lookInput = context.ReadValue<Vector2>();

        if (context.control.device is Gamepad)
        {
            _isGamepad = true;
        }
        else if (context.control.device is Keyboard)
        {
            _isGamepad = false;
        }
    }

    public void OnInteract(InputAction.CallbackContext context)
    {
        if (context.performed)
        {
            _interactionManager.TryInteract();
        }
    }

    public void OnToggleInventory(InputAction.CallbackContext context)
    {
        
        if(context.performed && menuOpened)
        {
            CloseInventory();
        }
        else if (context.performed && !menuOpened)
        {
            _containerSearcher.Release();
            OpenInventory(null);
        }

        
    }

    // GDD 4.12: the inventory screen with the contents of a loot container.
    public void OpenLootWindow(LootContainer container)
    {
        OpenInventory(container);
    }

    private void OpenInventory(LootContainer container)
    {
        _inventoryUI.OpenContainer(container);
        _inventoryUI.ToggleInventory(true);
        _hud.SetVisible(false);
        menuOpened = true;
        _inputSystemPlayerInput.SwitchCurrentActionMap("UI");
    }

    public void CloseInventory()
    {
        if (!menuOpened) return;

        _inventoryUI.ToggleInventory(false);
        _inventoryUI.OpenContainer(null);
        _containerSearcher.Release();
        _hud.SetVisible(true);
        menuOpened = false;
        _inputSystemPlayerInput.SwitchCurrentActionMap("Gameplay");
    }

    private void Update()
    {
        _stamina.SetMoving(_moveInput.sqrMagnitude > 0.01f);

        Vector3 move = new Vector3(_moveInput.x, 0, _moveInput.y) * _speed * _stamina.SpeedMultiplier * GetWeaponSpeedMultiplier();

        move.y = -2f;

        _characterController.Move(move * Time.deltaTime);

        if (_isGamepad)
        {
            LookHandelerGamepad();
        }
        else
        {
            LookHandelerMouse();
        }
    }

    private float GetWeaponSpeedMultiplier()
    {
        if (_weaponController == null || _weaponController.currentWeapon == null) return 1f;

        return _weaponController.currentWeapon.MoveSpeedMultiplier;
    }

    private void LookHandelerGamepad()
    {
        if (IsAimingThrowable())
        {
            AimThrowableGamepad();
            return;
        }

        if (_lookInput.sqrMagnitude < 0.1f) return;

        Vector3 lookDirection = new Vector3(_lookInput.x, 0, _lookInput.y);

        transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(lookDirection), 0.10f);
    }

    private bool IsAimingThrowable()
    {
        if (_throwController == null) return false;

        return _throwController.IsAiming;
    }

    // GDD 4.7: the right stick moves the landing point and the player turns to face it.
    private void AimThrowableGamepad()
    {
        if (_lookInput.sqrMagnitude >= 0.1f)
        {
            _throwController.MoveLandingPoint(_lookInput);
        }

        Vector3 lookDirection = _throwController.LandingPoint - transform.position;
        lookDirection.y = 0;

        if (lookDirection.sqrMagnitude < 0.01f) return;

        transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(lookDirection), 0.10f);
    }

    private void LookHandelerMouse()
    {
        _lookInput = Mouse.current.position.ReadValue();

        RaycastHit hit;
        // GDD 2.7: while the screen is split, aim in the player's own view.
        Camera view = SplitScreenCamera.GetView(_inputSystemPlayerInput.playerIndex, _mainCamera);
        Ray ray = view.ScreenPointToRay(_lookInput);

        Debug.DrawRay(ray.origin, ray.direction * 100f, Color.red);

        if (Physics.Raycast(ray, out hit, 100f, _groundMask))
        {
            if (IsAimingThrowable())
            {
                _throwController.SetLandingPoint(hit.point);
            }

            Vector3 lookDirection = hit.point - transform.position;
            lookDirection.y = 0;
            
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(lookDirection), 0.10f);
        }
    }

    public void TakeDamage(float damageToTake)
    {
        OnDamaged?.Invoke();

        LoseHealth(damageToTake);
    }

    // GDD 6.3: poison does not interrupt using a consumable, so a poisoned player can still heal.
    public void TakePoisonDamage(float damageToTake)
    {
        LoseHealth(damageToTake);
    }

    private void LoseHealth(float damageToTake)
    {
        _currentHp -= damageToTake;

        OnHealthChanged?.Invoke();

        if (_currentHp <= 0)
        {
            OnDied?.Invoke();

            Destroy(this.gameObject);
        }
    }

    public bool IsFullHealth
    {
        get { return _currentHp >= maxHp; }
    }

    // GDD 4.5: medkits. Health never goes above maxHp.
    public void Heal(float amount)
    {
        _currentHp = Mathf.Min(_currentHp + amount, maxHp);

        OnHealthChanged?.Invoke();
    }
}
