using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

/// <summary>
/// Keeps track of the map files on this computer, and lets the player create,
/// rename and delete them. The file format itself lives in <see cref="SaveManager"/>.
/// </summary>
public static class MapStore
{
    private static readonly List<MapDefinition> Maps = new List<MapDefinition>();

    /// <summary>
    /// Gets all maps on this computer, sorted by name.
    /// </summary>
    public static IReadOnlyList<MapDefinition> All
    {
        get
        {
            if (Maps.Count == 0)
            {
                Refresh();
            }

            return Maps;
        }
    }

    /// <summary>
    /// Reads the definition of every map file in the map folder again.
    /// Files that cannot be read are skipped.
    /// </summary>
    public static void Refresh()
    {
        Maps.Clear();

        string folder = SaveManager.MapsFolder;

        if (!Directory.Exists(folder))
        {
            return;
        }

        foreach (string path in Directory.GetFiles(folder, "*.map"))
        {
            MapDefinition map = ReadDefinition(path);

            if (map != null)
            {
                Maps.Add(map);
            }
        }

        Maps.Sort((left, right) => string.Compare(
            left.Name,
            right.Name,
            StringComparison.CurrentCultureIgnoreCase));
    }

    /// <summary>
    /// Finds a map by its id.
    /// </summary>
    /// <param name="mapId">The id of the map.</param>
    /// <returns>The map, or null when it does not exist.</returns>
    public static MapDefinition Get(string mapId)
    {
        foreach (MapDefinition map in All)
        {
            if (map.MapId == mapId)
            {
                return map;
            }
        }

        return null;
    }

    /// <summary>
    /// Creates a new empty map and writes its file, so it can be listed and
    /// shared right away.
    /// </summary>
    /// <param name="name">The name of the new map.</param>
    /// <returns>The new map.</returns>
    public static MapDefinition Create(string name)
    {
        MapDefinition map = MapDefinition.Create(name);
        string path = SaveManager.GetMapPath(map.MapId);

        Directory.CreateDirectory(SaveManager.MapsFolder);

        using (FileStream stream = File.Create(path))
        using (BinaryWriter writer = new BinaryWriter(stream))
        {
            SaveManager.WriteMapDefinition(writer, map);
            writer.Write(0);
        }

        Maps.Add(map);

        return map;
    }

    /// <summary>
    /// Gives a map another name and writes its file again.
    /// </summary>
    /// <param name="map">The map to rename.</param>
    /// <param name="newName">The new name.</param>
    /// <returns>True when the new name was stored.</returns>
    public static bool Rename(MapDefinition map, string newName)
    {
        if (map == null || !IsNameValid(newName, out _))
        {
            return false;
        }

        string oldName = map.Name;
        map.Name = newName.Trim();

        if (!SaveManager.RewriteMapDefinition(map))
        {
            map.Name = oldName;
            return false;
        }

        return true;
    }

    /// <summary>
    /// Gives a map another description and writes its file again.
    /// </summary>
    /// <param name="map">The map to change.</param>
    /// <param name="description">The new description.</param>
    /// <returns>True when the new description was stored.</returns>
    public static bool SetDescription(MapDefinition map, string description)
    {
        if (map == null)
        {
            return false;
        }

        string trimmed = (description ?? string.Empty).Trim();

        if (trimmed.Length > MapDefinition.MaxDescriptionLength)
        {
            WarningManager.Warn(
                $"The description can have at most {MapDefinition.MaxDescriptionLength} characters.");

            return false;
        }

        string oldDescription = map.Description;
        map.Description = trimmed;

        if (!SaveManager.RewriteMapDefinition(map))
        {
            map.Description = oldDescription;
            WarningManager.Warn("The description could not be saved.");

            return false;
        }

        return true;
    }

    /// <summary>
    /// Stores a picture in a map and writes its file again.
    /// </summary>
    /// <param name="map">The map to change.</param>
    /// <param name="path">The image file to use.</param>
    /// <returns>True when the picture was stored.</returns>
    public static bool SetPicture(MapDefinition map, string path)
    {
        if (map == null || string.IsNullOrEmpty(path) || !File.Exists(path))
        {
            WarningManager.Warn("The picture could not be read.");

            return false;
        }

        FileInfo file = new FileInfo(path);

        if (file.Length > MapDefinition.MaxPictureBytes)
        {
            WarningManager.Warn(
                $"The picture can be at most {MapDefinition.MaxPictureBytes / (1024 * 1024)} MB.");

            return false;
        }

        byte[] picture;

        try
        {
            picture = File.ReadAllBytes(path);
        }
        catch (IOException exception)
        {
            Debug.LogError($"Could not read picture '{path}': {exception.Message}");
            WarningManager.Warn("The picture could not be read.");

            return false;
        }

        byte[] oldPicture = map.Picture;
        map.Picture = picture;

        if (!SaveManager.RewriteMapDefinition(map))
        {
            map.Picture = oldPicture;
            WarningManager.Warn("The picture could not be saved.");

            return false;
        }

        return true;
    }

    /// <summary>
    /// Removes the picture of a map and writes its file again.
    /// </summary>
    /// <param name="map">The map to change.</param>
    /// <returns>True when the picture was removed.</returns>
    public static bool ClearPicture(MapDefinition map)
    {
        if (map == null)
        {
            return false;
        }

        byte[] oldPicture = map.Picture;
        map.Picture = Array.Empty<byte>();

        if (!SaveManager.RewriteMapDefinition(map))
        {
            map.Picture = oldPicture;
            WarningManager.Warn("The picture could not be saved.");

            return false;
        }

        return true;
    }

    /// <summary>
    /// Deletes the file of a map.
    /// </summary>
    /// <param name="map">The map to delete.</param>
    /// <returns>True when the map is gone.</returns>
    public static bool Delete(MapDefinition map)
    {
        if (map == null)
        {
            return false;
        }

        string path = SaveManager.GetMapPath(map.MapId);

        if (File.Exists(path))
        {
            File.Delete(path);
        }

        Maps.Remove(map);

        return true;
    }

    /// <summary>
    /// Gets the map of this session, and creates a new empty map when the
    /// builder was started without one.
    /// </summary>
    /// <returns>The map that is open.</returns>
    public static MapDefinition EnsureCurrentMap()
    {
        if (MapSession.Current != null)
        {
            return MapSession.Current;
        }

        MapSession.Current = Create("Untitled map");

        return MapSession.Current;
    }

    /// <summary>
    /// Checks whether a name can be used for a map.
    /// </summary>
    /// <param name="name">The name to check.</param>
    /// <param name="error">The reason the name is not valid.</param>
    /// <returns>True when the name is valid.</returns>
    public static bool IsNameValid(string name, out string error)
    {
        error = null;

        if (string.IsNullOrWhiteSpace(name))
        {
            error = "The name cannot be empty.";
            return false;
        }

        if (name.Trim().Length > MapDefinition.MaxNameLength)
        {
            error = $"The name can have at most {MapDefinition.MaxNameLength} characters.";
            return false;
        }

        return true;
    }

    /// <summary>
    /// Reads only the definition at the top of a map file.
    /// </summary>
    /// <param name="path">The path of the map file.</param>
    /// <returns>The definition, or null when the file has none.</returns>
    private static MapDefinition ReadDefinition(string path)
    {
        try
        {
            using FileStream stream = File.OpenRead(path);
            using BinaryReader reader = new BinaryReader(stream);

            MapDefinition map = SaveManager.ReadMapDefinition(reader, out int version);

            if (map == null)
            {
                Debug.LogWarning(
                    $"Map file '{path}' has version {version} and no definition.");
            }

            return map;
        }
        catch (IOException exception)
        {
            Debug.LogError($"Could not read map file '{path}': {exception.Message}");

            return null;
        }
    }
}
