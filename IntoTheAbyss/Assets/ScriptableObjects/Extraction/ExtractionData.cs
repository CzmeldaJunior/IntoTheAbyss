using UnityEngine;

// GDD 1.1: times and size of the extraction.
[CreateAssetMenu(fileName = "ExtractionData", menuName = "Scriptable Objects/ExtractionData")]
public class ExtractionData : ScriptableObject
{
    // Metres from the middle of the zone to its edge.
    public float zoneRadius = 2f;

    // Seconds a player has to stay in the zone to get out.
    public float extractTime = 10f;

    // Seconds the partner has to get out after the first player did.
    public float partnerTime = 60f;

    // Seconds the result is shown before the stash opens.
    public float resultTime = 3f;
}
