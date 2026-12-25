using UnityEngine;

// GDD 6.6: what a player can choose in the character creator, and its limits.
[CreateAssetMenu(fileName = "CharacterOptionsData", menuName = "Scriptable Objects/CharacterOptionsData")]
public class CharacterOptionsData : ScriptableObject
{
    // How many characters can be saved on one computer.
    public int maxCharacters = 8;

    public int maxNameLength = 12;

    // GDD 6.7: slots in the stash of each character.
    public int stashSize = 60;

    // Saved characters keep the position of their tone in this list, so only add new ones at the end.
    public Color[] skinTones;

    // Colour of the trousers of a new character. White shows the camo as it is.
    public Color defaultTrousersColor = Color.white;

    // Position of the skin tone of a new character in skinTones.
    public int defaultSkinTone = 1;

    // Darkest brightness (0..1) on the bar under the colour wheel, so the camo stays visible.
    public float minBrightness = 0.2f;

    [Header("--CONTROLS--")]

    // How fast the left stick moves the marker, in wheel radiuses per second.
    public float wheelSpeed = 1.2f;

    // How fast the triggers change the brightness, per second.
    public float brightnessSpeed = 0.7f;

    // Seconds the delete button has to be held.
    public float deleteHoldTime = 1.5f;

    // Seconds between everyone being ready and leaving for the stash.
    public float readyCountdown = 3f;

    public Color GetSkinTone(int index)
    {
        return skinTones[Mathf.Clamp(index, 0, skinTones.Length - 1)];
    }
}
