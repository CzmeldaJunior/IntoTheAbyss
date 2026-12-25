using System;
using System.Collections.Generic;
using UnityEngine;

// GDD 6.6: one saved character, written as one JSON file. The id never changes, so the character
// can be renamed and keeps its stash.
[Serializable]
public class CharacterData
{
    public const int CurrentVersion = 2;

    public int version = CurrentVersion;
    public string id;
    public string name;

    // Colours as RRGGBB.
    public string hoodieColor;
    public string trousersColor;

    // Position in CharacterOptionsData.skinTones.
    public int skinTone;

    // UTC time of the last time the character was taken to the stash, or of its creation.
    public string lastUsed;

    // GDD 6.7: what the character takes into a run, and what stays at home. Empty in files of version 1.
    public List<SavedItem> loadoutWeapons = new List<SavedItem>();
    public List<SavedItem> loadoutBackpack = new List<SavedItem>();
    public List<SavedItem> stash = new List<SavedItem>();

    public Color HoodieColor
    {
        get { return ParseColor(hoodieColor); }
        set { hoodieColor = ColorUtility.ToHtmlStringRGB(value); }
    }

    public Color TrousersColor
    {
        get { return ParseColor(trousersColor); }
        set { trousersColor = ColorUtility.ToHtmlStringRGB(value); }
    }

    public static CharacterData CreateNew(Color hoodieColor, CharacterOptionsData options)
    {
        CharacterData character = new CharacterData();
        character.id = Guid.NewGuid().ToString("N");
        character.name = string.Empty;
        character.HoodieColor = hoodieColor;
        character.TrousersColor = options.defaultTrousersColor;
        character.skinTone = options.defaultSkinTone;
        character.MarkUsed();

        return character;
    }

    // A copy to edit, so going back leaves the saved character as it was.
    public CharacterData Copy()
    {
        return (CharacterData)MemberwiseClone();
    }

    public void MarkUsed()
    {
        lastUsed = DateTime.UtcNow.ToString("o");
    }

    private static Color ParseColor(string text)
    {
        Color color;

        if (ColorUtility.TryParseHtmlString("#" + text, out color)) return color;

        return Color.white;
    }
}
