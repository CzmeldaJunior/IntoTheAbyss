using UnityEngine;

// GDD 4.7: what a throwable does when it goes off.
public enum ThrowableEffect
{
    Explosion,
    Noise,
    Fire
}

[CreateAssetMenu(fileName = "ThrowableData", menuName = "Scriptable Objects/ThrowableData")]
public class ThrowableData : ItemData
{
    [Header("--THROW SETTINGS--")]

    public ThrowableEffect effect;

    // Optional. Without it a small placeholder sphere is thrown.
    public GameObject projectilePrefab;

    public float minThrowDistance = 3f;
    public float maxThrowDistance = 15f;

    // Seconds the throw button must be held to reach maxThrowDistance.
    public float chargeTime = 1f;

    // The fuse starts when the throwable is thrown.
    public float fuseTime = 3f;

    // Degrees per second the throwable tumbles in flight (varies a little per throw).
    public float spin = 360f;

    // Goes off when it hits something instead of waiting for the fuse.
    public bool triggerOnImpact;

    [Header("--EFFECT--")]

    public float radius = 4f;

    // Explosion: damage once. Fire: damage per second.
    public float damage = 80f;

    // Multiplies the enemy hearing range (gunshot = 1).
    public float noiseLoudness = 2f;

    // Noise and fire: how long the effect lasts.
    public float effectDuration = 6f;

    // Noise: seconds between noise pulses. Fire: seconds between damage ticks.
    public float effectInterval = 1f;
}
