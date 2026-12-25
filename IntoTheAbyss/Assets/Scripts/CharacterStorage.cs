using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

// GDD 6.6: reads and writes the saved characters, one JSON file per character.
public static class CharacterStorage
{
    private static string Folder
    {
        get { return Path.Combine(Application.persistentDataPath, "Characters"); }
    }

    // All saved characters, the last used one first. A file that cannot be read is skipped, never deleted.
    public static List<CharacterData> LoadAll()
    {
        List<CharacterData> characters = new List<CharacterData>();

        if (!Directory.Exists(Folder)) return characters;

        foreach (string path in Directory.GetFiles(Folder, "*.json"))
        {
            CharacterData character = Load(path);

            if (character != null)
            {
                characters.Add(character);
            }
        }

        characters.Sort((a, b) => string.CompareOrdinal(b.lastUsed, a.lastUsed));

        return characters;
    }

    // False when the file could not be written.
    public static bool Save(CharacterData character)
    {
        string path = GetPath(character.id);
        string newPath = path + ".new";

        character.version = CharacterData.CurrentVersion;

        try
        {
            Directory.CreateDirectory(Folder);

            // Written next to the old file first, so a crash in the middle never damages the character.
            File.WriteAllText(newPath, JsonUtility.ToJson(character, true));

            if (File.Exists(path))
            {
                File.Replace(newPath, path, null);
            }
            else
            {
                File.Move(newPath, path);
            }

            return true;
        }
        catch (Exception exception)
        {
            Debug.LogError("Character could not be saved: " + exception.Message);

            return false;
        }
    }

    public static bool Delete(CharacterData character)
    {
        try
        {
            File.Delete(GetPath(character.id));

            return true;
        }
        catch (Exception exception)
        {
            Debug.LogError("Character could not be deleted: " + exception.Message);

            return false;
        }
    }

    private static CharacterData Load(string path)
    {
        try
        {
            CharacterData character = JsonUtility.FromJson<CharacterData>(File.ReadAllText(path));

            if (character == null || string.IsNullOrEmpty(character.name) || character.version > CharacterData.CurrentVersion)
            {
                Debug.LogWarning("Character file skipped: " + path);

                return null;
            }

            character.id = Path.GetFileNameWithoutExtension(path);

            return character;
        }
        catch (Exception exception)
        {
            Debug.LogWarning("Character file skipped: " + path + ", " + exception.Message);

            return null;
        }
    }

    private static string GetPath(string id)
    {
        return Path.Combine(Folder, id + ".json");
    }
}
