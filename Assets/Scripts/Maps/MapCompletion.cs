using System.Collections.Generic;
using System.IO;
using UnityEngine;

/// <summary>
/// Remembers which maps the local player has finished. The file is named after
/// the profile id, so every profile on this computer has its own list.
/// </summary>
public static class MapCompletion
{
    private static readonly HashSet<string> CompletedMaps = new HashSet<string>();

    private static bool loaded;

    /// <summary>
    /// Gets the file that holds the completed map ids of this profile.
    /// </summary>
    private static string CompletionPath =>
        Application.persistentDataPath + "/" + PlayerProfile.PlayerId + ".completed";

    /// <summary>
    /// Checks whether the local player has finished a map.
    /// </summary>
    /// <param name="mapId">The id of the map.</param>
    /// <returns>True when the map is completed for this profile.</returns>
    public static bool IsCompleted(string mapId)
    {
        if (string.IsNullOrEmpty(mapId))
        {
            return false;
        }

        Load();

        return CompletedMaps.Contains(mapId);
    }

    /// <summary>
    /// Stores that the local player finished a map. Call this from the win
    /// trigger of the crawler.
    /// </summary>
    /// <param name="mapId">The id of the finished map.</param>
    public static void MarkCompleted(string mapId)
    {
        if (string.IsNullOrEmpty(mapId))
        {
            return;
        }

        Load();

        if (CompletedMaps.Add(mapId))
        {
            Save();
        }
    }

    /// <summary>
    /// Removes the completed mark of a map, so the player has to finish it
    /// again after the map changes.
    /// </summary>
    /// <param name="mapId">The id of the map that changed.</param>
    public static void ClearCompleted(string mapId)
    {
        if (string.IsNullOrEmpty(mapId))
        {
            return;
        }

        Load();

        if (CompletedMaps.Remove(mapId))
        {
            Save();
        }
    }

    /// <summary>
    /// Reads the completed map ids once.
    /// </summary>
    private static void Load()
    {
        if (loaded)
        {
            return;
        }

        loaded = true;

        string path = CompletionPath;

        if (!File.Exists(path))
        {
            return;
        }

        try
        {
            foreach (string line in File.ReadAllLines(path))
            {
                if (!string.IsNullOrWhiteSpace(line))
                {
                    CompletedMaps.Add(line.Trim());
                }
            }
        }
        catch (IOException exception)
        {
            Debug.LogWarning($"Could not read completed maps: {exception.Message}");
        }
    }

    /// <summary>
    /// Writes the completed map ids of this profile.
    /// </summary>
    private static void Save()
    {
        try
        {
            File.WriteAllLines(CompletionPath, CompletedMaps);
        }
        catch (IOException exception)
        {
            Debug.LogError($"Could not write completed maps: {exception.Message}");
        }
    }
}
