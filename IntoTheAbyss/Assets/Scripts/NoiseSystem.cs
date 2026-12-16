using System;
using UnityEngine;

public static class NoiseSystem
{
    public static event Action<Vector3> OnShotFired;

    public static void EmitSound(Vector3 position)
    {
        OnShotFired?.Invoke(position);
    }
}
