using System;
using UnityEngine;

public static class NoiseSystem
{
    public static event Action<Vector3> OnNoise;

    public static void EmitSound(Vector3 position)
    {
        OnNoise?.Invoke(position);
    }
}
