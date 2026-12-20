using UnityEngine;

// GDD 4.5: what a consumable does when it is used.
public enum ConsumableEffect
{
    Heal,
    SpeedBoost,
    Revive
}

[CreateAssetMenu(fileName = "ConsumableData", menuName = "Scriptable Objects/ConsumableData")]
public class ConsumableData : ItemData
{
    public float healthAdd;

    public float staminaAdd;

    [Header("--USE SETTINGS--")]

    public ConsumableEffect effect;

    // Seconds the player needs to use it. Taking damage interrupts the use.
    public float useTime = 2f;

    [Header("--SPEED BOOST (adrenaline)--")]

    public float speedMultiplier = 1.5f;

    public float effectDuration = 8f;

    // GDD 6.3: how the effect is shown on the HUD.
    public StatusEffectData statusEffect;
}
