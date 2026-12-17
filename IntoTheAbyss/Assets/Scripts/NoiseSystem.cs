using System;
using UnityEngine;

public static class NoiseSystem
{
    // position, loudness. Loudness multiplies the enemy's hearing range (gunshot = 1).
    public static event Action<Vector3, float> OnNoise;

    public static void EmitSound(Vector3 position)
    {
        EmitSound(position, 1f);
    }

    // GDD 5.3: explosions are louder than gunshots (loudness > 1).
    public static void EmitSound(Vector3 position, float loudness)
    {
        OnNoise?.Invoke(position, loudness);
    }
}
