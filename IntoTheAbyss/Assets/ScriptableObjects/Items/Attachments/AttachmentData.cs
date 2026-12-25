using System;
using System.Collections.Generic;
using UnityEngine;

public enum AttachmentSlot
{
    Magazine,
    Barrel,
    Optic,
    Handguard
}

// Places on a weapon where an attachment model can sit.
public enum AttachmentMount
{
    Magazine,
    Muzzle,
    Rail,
    Underbarrel,
    Side,
    ShellTube,
    ShellHolder
}

// One model shown on the weapon. Most attachments have one, the shotgun hybrids have two.
[Serializable]
public class FittedPart
{
    public GameObject model;

    public AttachmentMount mount;

    // Point of the model that touches the weapon, in the model's own space.
    public Vector3 fitPoint;

    // Turns the model around its front axis, in degrees. 180 for models with their clamp on top.
    public float roll;
}

// GDD 3.7: one level of one weapon attachment.
// Bonuses are fractions of the weapon's own value: 0.25 = +25%, -0.15 = -15%.
[CreateAssetMenu(fileName = "AttachmentData", menuName = "Scriptable Objects/AttachmentData")]
public class AttachmentData : ItemData
{
    [Header("--ATTACHMENT SETTINGS--")]

    public AttachmentSlot slot;

    [Range(1, 3)]
    public int level = 1;

    // Only used by magazines: they fit weapons that use this ammo.
    public AmmoType ammoType;

    [Header("--BONUSES (GDD 3.7)--")]

    public float magazineSizeBonus;
    public float reloadTimeBonus;
    public float bloomPerShotBonus;
    public float maxSpreadBonus;
    public float bloomRecoveryBonus;
    public float rangeBonus;
    public float noiseBonus;
    public float moveSpeedBonus;

    // Laser only: length of the aim line as a fraction of the weapon's range.
    [Range(0f, 1f)]
    public float laserLength;

    // Flashlight only: full angle of the player's vision cone in degrees (GDD 7.1), 0 = no flashlight.
    [Range(0f, 360f)]
    public float flashlightConeAngle;

    [Header("--ON THE WEAPON (GDD 3.7)--")]

    public List<FittedPart> fittedParts = new List<FittedPart>();
}
