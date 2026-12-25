using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "WeaponData", menuName = "Scriptable Objects/WeaponData")]
public class WeaponData : ItemData
{
    // GDD 6.1: white silhouette for the HUD. Without one the HUD shows the icon.
    public Sprite hudIcon;

    [Header("--WEAPON SETTINGS--")]

    public AmmoType ammoType;

    public float damage;
    public float reloadTime;
    public float fireRate;
    public int magazineSize;
    public float range;
    [Range(0f, 1f)]
    public float spread;

    // GDD 5.3: loudness of a shot, 1 = normal gunshot. Lower for weapons with a built-in suppressor.
    [Min(0f)]
    public float noiseLoudness = 1f;

    // GDD 3.1: fire at the muzzle of every shot. Empty = no flash.
    public MuzzleFlash muzzleFlash;

    [Header("--BLOOM (GDD 3.6)--")]

    // Spread added by every shot, on top of 'spread' (the spread of the first shot).
    [Min(0f)]
    public float bloomPerShot;

    // The spread never grows above this.
    [Range(0f, 1f)]
    public float maxSpread;

    // Seconds after the weapon could fire again before the spread starts to shrink.
    [Min(0f)]
    public float bloomRecoveryDelay;

    // How much the spread shrinks per second.
    [Min(0f)]
    public float bloomRecovery;

    [Header("--DURABILITY (GDD 3.8)--")]

    // Shared by all weapons. Without it the weapon never wears out.
    public DurabilityData durabilityData;

    [Header("--ATTACHMENTS (GDD 3.7)--")]

    public List<AttachmentSlot> attachmentSlots = new List<AttachmentSlot>
    {
        AttachmentSlot.Magazine,
        AttachmentSlot.Barrel,
        AttachmentSlot.Optic,
        AttachmentSlot.Handguard
    };

    // GDD 3.8: below the limit the weapon can jam and its spread climbs faster.
    public bool IsWorn(int durability)
    {
        if (durabilityData == null) return false;

        return durability < durabilityData.wornBelow;
    }

    public bool CanFit(AttachmentData attachment)
    {
        if (!attachmentSlots.Contains(attachment.slot)) return false;

        if (attachment.slot == AttachmentSlot.Magazine)
            return attachment.ammoType == ammoType;

        return true;
    }

}
