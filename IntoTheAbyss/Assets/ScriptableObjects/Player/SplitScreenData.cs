using UnityEngine;

// GDD 2.7: the shared camera, when it splits into two views, and how the line between them looks.
[CreateAssetMenu(fileName = "SplitScreen", menuName = "Scriptable Objects/SplitScreenData")]
public class SplitScreenData : ScriptableObject
{
    [Header("--CAMERA--")]

    // Distance from the camera to the point it looks at, in metres. It never changes during play.
    public float cameraDistance = 19.245f;

    // Degrees down from the horizon. 90 looks straight down.
    [Range(30f, 89f)]
    public float cameraPitch = 71.565f;

    // About how many seconds the camera needs to catch up with a player.
    public float followTime = 0.15f;

    // How long the camera takes to include a player who joined, or to let go of one who died.
    public float joinTime = 0.8f;

    [Header("--SPLIT--")]

    // How far from the middle of the screen the players get before it splits: 0 = middle, 1 = edge.
    // 0.5 keeps each player in the middle of their own half.
    [Range(0.2f, 0.9f)]
    public float splitPosition = 0.5f;

    [Header("--LINE--")]

    // Width of the whole line in pixels on a 1080p screen, half of it in each player's colour.
    public float lineWidth = 6f;

    // The line reaches its full width when the players are this many metres past the split.
    public float lineFadeDistance = 3f;

    public Color player1Color = new Color(0.91f, 0.639f, 0.227f);
    public Color player2Color = new Color(0.31f, 0.69f, 0.749f);
}
