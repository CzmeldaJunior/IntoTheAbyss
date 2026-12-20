using UnityEngine;

public enum AttachmentSlot
{
    Magazine,
    Barrel,
    Optic,
    Handguard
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
}
