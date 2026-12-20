using UnityEngine;

// GDD 2.6: stamina and sprint values of a player.
[CreateAssetMenu(fileName = "StaminaData", menuName = "Scriptable Objects/StaminaData")]
public class StaminaData : ScriptableObject
{
    public float maxStamina = 100f;

    // Multiplies the walk speed while sprinting.
    public float sprintMultiplier = 1.5f;

    // Stamina lost per second of sprinting.
    public float drainPerSecond = 20f;

    // Stamina gained per second once regeneration starts.
    public float regenPerSecond = 25f;

    // Seconds after sprinting stops before regeneration starts.
    public float regenDelay = 1f;

    [Header("--EXHAUSTED--")]

    // Regeneration delay after stamina ran out.
    public float exhaustedRegenDelay = 2f;

    // Part of max stamina (0..1) needed to sprint again after running out.
    public float exhaustedThreshold = 0.3f;

    // Multiplies the spread added by each shot while Exhausted.
    public float exhaustedBloomMultiplier = 1.5f;
}
