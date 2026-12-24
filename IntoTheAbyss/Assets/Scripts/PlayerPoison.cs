using UnityEngine;

// GDD 6.3 Poison: the player loses health every second until it runs out.
// Poisoning again restarts the time, it does not stack. A shorter poison never cuts a longer one short.
public class PlayerPoison : MonoBehaviour
{
    private const float TickInterval = 1f;

    [SerializeField]
    private PlayerInput _player;
    [SerializeField]
    private StatusEffects _statusEffects;

    private float _damagePerSecond;
    private int _ticksLeft;
    private float _tickTimer;

    public void Apply(StatusEffectData effect, float damagePerSecond, float duration)
    {
        if (damagePerSecond <= 0f || duration <= 0f) return;

        int ticks = Mathf.CeilToInt(duration / TickInterval);

        if (ticks < _ticksLeft) return;

        // The running tick is kept, so constant hits cannot hold the damage back.
        if (_ticksLeft == 0)
        {
            _tickTimer = 0f;
        }

        _damagePerSecond = damagePerSecond;
        _ticksLeft = ticks;

        _statusEffects.Add(effect, damagePerSecond, duration);
    }

    private void Update()
    {
        if (_ticksLeft == 0) return;

        _tickTimer += Time.deltaTime;

        if (_tickTimer < TickInterval) return;

        _tickTimer -= TickInterval;
        _ticksLeft--;

        _player.TakePoisonDamage(_damagePerSecond * TickInterval);
    }
}
