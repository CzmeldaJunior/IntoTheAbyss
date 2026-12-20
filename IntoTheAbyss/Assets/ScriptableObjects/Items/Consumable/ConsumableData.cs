using UnityEngine;

// GDD 4.5: what a consumable does when it is used.
public enum ConsumableEffect
{
    Heal,
    FreeSprint,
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

    [Header("--FREE SPRINT (adrenaline)--")]

    // GDD 2.6: seconds during which sprinting costs no stamina. Stamina is refilled by staminaAdd.
    public float effectDuration = 8f;

    // GDD 6.3: how the effect is shown on the HUD.
    public StatusEffectData statusEffect;
}
