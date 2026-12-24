using System;
using System.Collections;
using UnityEngine;

// GDD 4.5 Consumables: uses the consumable selected in the quick-use slot (GDD 4.8).
// Using takes useTime seconds. Taking damage interrupts it and nothing is used up.
// The player can move while using, but cannot shoot or throw.
public class ConsumableUser : MonoBehaviour
{
    [SerializeField]
    private QuickUseSlots _quickUseSlots;
    [SerializeField]
    private PlayerInput _player;
    [SerializeField]
    private StatusEffects _statusEffects;
    [SerializeField]
    private PlayerStamina _stamina;

    // 0..1 while using, 1 when finished or cancelled (same idea as Weapon.OnReloadProgress).
    public event Action<float> OnUseProgress;

    private Coroutine _useRoutine;

    // GDD 4.5: how often a bandage heals, in seconds.
    private const float HealTickInterval = 0.5f;

    private Coroutine _healRoutine;

    public bool IsUsing
    {
        get { return _useRoutine != null; }
    }

    private void OnEnable()
    {
        _player.OnDamaged += CancelUse;
    }

    private void OnDisable()
    {
        _player.OnDamaged -= CancelUse;

        CancelUse();
    }

    public void TryUse()
    {
        if (IsUsing) return;

        ConsumableData consumable = _quickUseSlots.selectedConsumable as ConsumableData;

        if (consumable == null) return;
        if (!CanUse(consumable)) return;

        _useRoutine = StartCoroutine(UseRoutine(consumable));
    }

    private bool CanUse(ConsumableData consumable)
    {
        if (consumable.effect == ConsumableEffect.Heal || consumable.effect == ConsumableEffect.HealOverTime)
        {
            // Do not waste a medkit or bandage at full health.
            return !_player.IsFullHealth;
        }

        if (consumable.effect == ConsumableEffect.Revive)
        {
            // Needs downed players (GDD 2.4), which do not exist yet.
            return false;
        }

        return true;
    }

    private IEnumerator UseRoutine(ConsumableData consumable)
    {
        float elapsed = 0f;

        while (elapsed < consumable.useTime)
        {
            elapsed += Time.deltaTime;

            OnUseProgress?.Invoke(elapsed / consumable.useTime);

            yield return null;
        }

        _useRoutine = null;

        OnUseProgress?.Invoke(1f);

        if (_quickUseSlots.ConsumeOne(consumable))
        {
            ApplyEffect(consumable);
        }
    }

    private void ApplyEffect(ConsumableData consumable)
    {
        if (consumable.effect == ConsumableEffect.Heal)
        {
            _player.Heal(consumable.healthAdd);
        }
        else if (consumable.effect == ConsumableEffect.FreeSprint)
        {
            // GDD 2.6, 4.5: adrenaline refills stamina and makes sprinting free for a while.
            _stamina.Refill(consumable.staminaAdd);
            _stamina.ApplyFreeSprint(consumable.effectDuration);
            _statusEffects.Add(consumable.statusEffect, 0f, consumable.effectDuration);
        }
        else if (consumable.effect == ConsumableEffect.HealOverTime)
        {
            // GDD 4.5: a new bandage replaces the running one, they do not add up.
            if (_healRoutine != null)
            {
                StopCoroutine(_healRoutine);
            }

            _healRoutine = StartCoroutine(HealOverTimeRoutine(consumable.healPerSecond, consumable.effectDuration));
        }
    }

    // GDD 4.5: bandages. Taking damage does not stop the healing once it has started.
    private IEnumerator HealOverTimeRoutine(float healPerSecond, float duration)
    {
        int ticks = Mathf.RoundToInt(duration / HealTickInterval);
        WaitForSeconds wait = new WaitForSeconds(HealTickInterval);

        for (int i = 0; i < ticks; i++)
        {
            yield return wait;

            _player.Heal(healPerSecond * HealTickInterval);
        }

        _healRoutine = null;
    }

    public void CancelUse()
    {
        if (_useRoutine == null) return;

        StopCoroutine(_useRoutine);
        _useRoutine = null;

        OnUseProgress?.Invoke(1f);
    }
}
