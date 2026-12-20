using System;
using UnityEngine;

// GDD 2.6: stamina of one player. Sprinting drains it, it regenerates after a short delay.
// Running out makes the player Exhausted until it is back at the threshold.
public class PlayerStamina : MonoBehaviour
{
    [SerializeField]
    private StaminaData _data;
    [SerializeField]
    private StatusEffects _statusEffects;

    // GDD 6.3: shown as a status ring while Exhausted.
    [SerializeField]
    private StatusEffectData _exhaustedEffect;

    private float _current;
    private bool _sprintHeld;
    private bool _isMoving;
    private bool _isSprinting;
    private bool _isExhausted;
    private float _regenStart;

    // GDD 4.5: adrenaline, sprinting costs no stamina until this time.
    private float _freeSprintEnd;

    public event Action OnStaminaChanged;

    public float Current
    {
        get { return _current; }
    }

    public float Max
    {
        get { return _data.maxStamina; }
    }

    public bool IsFull
    {
        get { return _current >= _data.maxStamina; }
    }

    public bool IsSprinting
    {
        get { return _isSprinting; }
    }

    public bool IsExhausted
    {
        get { return _isExhausted; }
    }

    // Multiplies the move speed: sprintMultiplier while sprinting, 1 otherwise.
    public float SpeedMultiplier
    {
        get
        {
            if (_isSprinting)
            {
                return _data.sprintMultiplier;
            }

            return 1f;
        }
    }

    // GDD 3.6: multiplies the spread added by each shot.
    public float BloomMultiplier
    {
        get
        {
            if (_isExhausted)
            {
                return _data.exhaustedBloomMultiplier;
            }

            return 1f;
        }
    }

    private bool HasFreeSprint
    {
        get { return Time.time < _freeSprintEnd; }
    }

    private void Awake()
    {
        _current = _data.maxStamina;
    }

    public void SetSprintHeld(bool isHeld)
    {
        _sprintHeld = isHeld;
    }

    // Holding Sprint while standing still does not drain stamina.
    public void SetMoving(bool isMoving)
    {
        _isMoving = isMoving;
    }

    // GDD 4.5: adrenaline. Using another one restarts the time.
    public void ApplyFreeSprint(float duration)
    {
        _freeSprintEnd = Time.time + duration;
    }

    public void Refill(float amount)
    {
        if (amount <= 0f) return;

        SetCurrent(_current + amount);
        UpdateExhausted();
    }

    private void Update()
    {
        _isSprinting = _sprintHeld && _isMoving && !_isExhausted;

        if (_isSprinting)
        {
            Drain();
        }
        else if (Time.time >= _regenStart && !IsFull)
        {
            SetCurrent(_current + _data.regenPerSecond * Time.deltaTime);
        }

        UpdateExhausted();
    }

    private void Drain()
    {
        if (!HasFreeSprint)
        {
            SetCurrent(_current - _data.drainPerSecond * Time.deltaTime);
        }

        if (_current <= 0f)
        {
            SetExhausted(true);
        }

        if (_isExhausted)
        {
            _regenStart = Time.time + _data.exhaustedRegenDelay;
        }
        else
        {
            _regenStart = Time.time + _data.regenDelay;
        }
    }

    private void UpdateExhausted()
    {
        if (!_isExhausted) return;

        float threshold = _data.maxStamina * _data.exhaustedThreshold;

        if (_current >= threshold)
        {
            SetExhausted(false);
            return;
        }

        // The ring fills up as stamina gets back to the threshold.
        _statusEffects.SetUntimed(_exhaustedEffect, _data.exhaustedBloomMultiplier, _current / threshold);
    }

    private void SetExhausted(bool isExhausted)
    {
        if (_isExhausted == isExhausted) return;

        _isExhausted = isExhausted;

        if (_isExhausted)
        {
            _isSprinting = false;
            _statusEffects.SetUntimed(_exhaustedEffect, _data.exhaustedBloomMultiplier, 0f);
        }
        else
        {
            _statusEffects.Remove(_exhaustedEffect);
        }

        OnStaminaChanged?.Invoke();
    }

    private void SetCurrent(float value)
    {
        float clamped = Mathf.Clamp(value, 0f, _data.maxStamina);

        if (Mathf.Approximately(clamped, _current)) return;

        _current = clamped;

        OnStaminaChanged?.Invoke();
    }
}
