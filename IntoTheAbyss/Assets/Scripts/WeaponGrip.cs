using UnityEngine;

// GDD 2.8: where the player's hands go on this weapon and how it is held.
// In every hand point, forward is where the fingers point and up is where the thumb is.
public class WeaponGrip : MonoBehaviour
{
    public Transform rightHand;
    public Transform leftHand;

    // The left hand goes here while reloading or clearing a jam.
    public Transform magazine;

    // How much farther from the body it is held (metres). Pistols are held with straighter arms.
    public float extraForward = 0f;

    // How high the muzzle is above the point the weapon hangs on (metres).
    public float muzzleHeight = 0.05f;

    // Size in the hands compared to the prefab. Pistols lie on the ground at twice their real size (GDD 7), so they use 0.5.
    public float handScale = 1f;

    // How far the chest turns to bring the left shoulder forward (degrees).
    public float chestTurn = 32f;

    // Where the left elbow points, relative to the player.
    public Vector3 leftElbowDirection = new Vector3(-0.75f, -0.8f, 0.1f);
}
