using UnityEngine;

// GDD 6.3: how a status effect is shown on the HUD and in the Status tab.
[CreateAssetMenu(fileName = "StatusEffectData", menuName = "Scriptable Objects/StatusEffectData")]
public class StatusEffectData : ScriptableObject
{
    public string effectName;

    // {0} is replaced by the strength of the effect, e.g. "{0}x movement speed."
    [TextArea]
    public string description;

    public Sprite icon;

    public Color color = Color.white;

    // The time left of a harmful effect turns red when it is about to end.
    public bool isHarmful;
}
