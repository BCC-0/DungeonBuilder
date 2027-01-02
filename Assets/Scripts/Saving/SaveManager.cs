using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;

/// <summary>
/// Keeps track of entities to save, can save and load maps.
/// </summary>
public static class SaveManager
{
    private const int SaveVersion = 5;

    private static Dictionary<string, SaveableEntity> saveables =
        new Dictionary<string, SaveableEntity>();

    /// <summary>
    /// Gets the folder that holds the map files.
    /// </summary>
    public static string MapsFolder => Application.persistentDataPath + "/Maps";

    /// <summary>
    /// Clears the registry.
    /// </summary>
    public static void ClearRegistry()
    {
        saveables.Clear();
    }

    /// <summary>
    /// Registers an entity for saving and loading.
    /// </summary>
    /// <param name="entity">The entity to be registered.</param>
    public static void Register(SaveableEntity entity)
    {
        if (entity == null)
        {
            return;
        }

        string id = entity.GetUniqueID();

        if (string.IsNullOrEmpty(id))
        {
            return;
        }

        if (saveables.TryGetValue(id, out SaveableEntity existing) &&
            existing != null &&
            existing != entity)
        {
            return;
        }

        saveables[id] = entity;
    }

    /// <summary>
    /// Removes an entity from the registry when it is destroyed.
    /// </summary>
    /// <param name="entity">The entity to remove.</param>
    public static void Unregister(SaveableEntity entity)
    {
        if (entity == null)
        {
            return;
        }

        string id = entity.GetUniqueID();

        if (string.IsNullOrEmpty(id))
        {
            return;
        }

        if (saveables.TryGetValue(id, out SaveableEntity stored) &&
            stored == entity)
        {
            saveables.Remove(id);
        }
    }

    /// <summary>
    /// Gets an entity by their ID.
    /// </summary>
    /// <param name="id">The id of the entity to find.</param>
    /// <returns>The found SaveableEntity.</returns>
    public static SaveableEntity GetEntityByID(string id)
    {
        saveables.TryGetValue(id, out SaveableEntity entity);
        return entity;
    }

    /// <summary>
    /// Gets the full path of a map file. One map is one file, so a map can be
    /// shared as a single file.
    /// </summary>
    /// <param name="mapId">The id of the map.</param>
    /// <returns>The path of the map file.</returns>
    public static string GetMapPath(string mapId)
    {
        return Application.persistentDataPath + "/Maps/" + mapId + ".map";
    }

    /// <summary>
    /// Reads the file version and the map definition at the top of a map file,
    /// and stops at the first entity record. A file with an older version has
    /// no description and no picture, so it returns null.
    /// </summary>
    /// <param name="reader">The reader for the map file.</param>
    /// <param name="version">The version that was read.</param>
    /// <returns>The definition, or null when the file has none.</returns>
    public static MapDefinition ReadMapDefinition(BinaryReader reader, out int version)
    {
        version = reader.ReadInt32();

        if (version < 5)
        {
            return null;
        }

        return new MapDefinition
        {
            MapId = reader.ReadString(),
            Name = reader.ReadString(),
            AuthorId = reader.ReadString(),
            AuthorName = reader.ReadString(),
            CreatedUtcTicks = reader.ReadInt64(),
            UpdatedUtcTicks = reader.ReadInt64(),
            Description = reader.ReadString(),
            Picture = reader.ReadBytes(reader.ReadInt32()),
        };
    }

    /// <summary>
    /// Writes the file version and the map definition at the top of a map file.
    /// The update time is set to the current time.
    /// </summary>
    /// <param name="writer">The writer for the map file.</param>
    /// <param name="map">The definition to write.</param>
    public static void WriteMapDefinition(BinaryWriter writer, MapDefinition map)
    {
        map.UpdatedUtcTicks = System.DateTime.UtcNow.Ticks;

        writer.Write(SaveVersion);
        writer.Write(map.MapId);
        writer.Write(map.Name);
        writer.Write(map.AuthorId);
        writer.Write(map.AuthorName);
        writer.Write(map.CreatedUtcTicks);
        writer.Write(map.UpdatedUtcTicks);
        writer.Write(map.Description ?? string.Empty);

        byte[] picture = map.Picture ?? Array.Empty<byte>();

        writer.Write(picture.Length);
        writer.Write(picture);
    }

    /// <summary>
    /// Writes the definition of an existing map again, for example after a
    /// rename, and keeps its entities. The whole file is copied, because the
    /// definition has a variable length.
    /// </summary>
    /// <param name="map">The map whose definition changed.</param>
    /// <returns>True when the file was written.</returns>
    public static bool RewriteMapDefinition(MapDefinition map)
    {
        string path = GetMapPath(map.MapId);

        if (!File.Exists(path))
        {
            Debug.LogWarning("Map file not found.");
            return false;
        }

        string temporaryPath = path + ".tmp";
        byte[] body;

        using (FileStream source = File.OpenRead(path))
        using (BinaryReader reader = new BinaryReader(source))
        {
            ReadMapDefinition(reader, out _);

            body = reader.ReadBytes((int)(source.Length - source.Position));
        }

        EnsureDirectory(path);

        using (FileStream target = File.Create(temporaryPath))
        using (BinaryWriter writer = new BinaryWriter(target))
        {
            WriteMapDefinition(writer, map);
            writer.Write(body);
        }

        try
        {
            File.Delete(path);
            File.Move(temporaryPath, path);
        }
        catch (IOException exception)
        {
            Debug.LogError($"Could not write map file: {exception.Message}");
            return false;
        }

        return true;
    }

    /// <summary>
    /// Writes a single entity record as: id, prefabID, payload length, payload bytes.
    /// The length prefix lets a loader skip a record safely even if it can't
    /// resolve the prefab, keeping the rest of the stream aligned.
    /// </summary>
    /// <param name="writer">The writer for the overall file.</param>
    /// <param name="id">The entity's unique ID.</param>
    /// <param name="prefabID">The entity's prefab ID.</param>
    /// <param name="entity">The entity whose Write method produces the payload.</param>
    private static void WriteEntityRecord(BinaryWriter writer, string id, string prefabID, SaveableEntity entity)
    {
        writer.Write(id);
        writer.Write(prefabID);

        using MemoryStream payloadStream = new MemoryStream();
        using (BinaryWriter payloadWriter = new BinaryWriter(payloadStream))
        {
            entity.Write(payloadWriter);
        }

        byte[] payload = payloadStream.ToArray();
        writer.Write(payload.Length);
        writer.Write(payload);
    }

    /// <summary>
    /// Reads a single entity record's header and payload bytes without
    /// interpreting them, so the caller can decide what to do with the
    /// payload (or discard it) while keeping the stream aligned.
    /// </summary>
    /// <param name="reader">The reader for the overall file.</param>
    /// <param name="id">The entity's unique ID.</param>
    /// <param name="prefabID">The entity's prefab ID.</param>
    /// <param name="payload">The raw payload bytes for this entity.</param>
    private static void ReadEntityRecord(BinaryReader reader, out string id, out string prefabID, out byte[] payload)
    {
        id = reader.ReadString();
        prefabID = reader.ReadString();

        int length = reader.ReadInt32();
        payload = reader.ReadBytes(length);
    }

    /// <summary>
    /// Creates the folder of a map file when it does not exist yet.
    /// </summary>
    /// <param name="filePath">The full path of the file that will be written.</param>
    private static void EnsureDirectory(string filePath)
    {
        string directory = Path.GetDirectoryName(filePath);

        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }
    }

    /// <summary>
    /// Reads the part of a map file that follows its definition: the entities
    /// and the tilemaps.
    /// </summary>
    /// <param name="path">The path of the map file.</param>
    /// <returns>The body bytes of the map file.</returns>
    private static byte[] ReadMapBody(string path)
    {
        using FileStream stream = File.OpenRead(path);
        using BinaryReader reader = new BinaryReader(stream);

        ReadMapDefinition(reader, out _);

        return reader.ReadBytes((int)(stream.Length - stream.Position));
    }

    /// <summary>
    /// DO NOT USE!
    /// Saves this map to its own file using raw entities.
    /// </summary>
    /// <param name="map">The map to save.</param>
    public static void SaveMap(MapDefinition map)
    {
        string path = GetMapPath(map.MapId);

        EnsureDirectory(path);

        using FileStream stream = File.Create(path);
        using BinaryWriter writer = new BinaryWriter(stream);

        WriteMapDefinition(writer, map);

        List<SaveableEntity> runtimeEntities = saveables.Values
            .Where(e => !(e is BuilderEntity))
            .ToList();

        writer.Write(runtimeEntities.Count);

        foreach (SaveableEntity entity in runtimeEntities)
        {
            WriteEntityRecord(writer, entity.GetUniqueID(), entity.GetPrefabID(), entity);
        }

        Debug.Log($"Saved {runtimeEntities.Count} runtime entities.");
    }

    /// <summary>
    /// Loads this map into the current scene.
    /// </summary>
    /// <param name="map">The map to load.</param>
    public static void LoadMap(MapDefinition map)
    {
        ClearRegistry();

        if (!SaveRegistry.IsInitialized)
        {
            SaveRegistry.InitializeRegistryFromResources();
        }

        string path = GetMapPath(map.MapId);
        if (!File.Exists(path))
        {
            Debug.LogWarning("Save file not found.");
            return;
        }

        Transform entityParent = GameObject.FindWithTag("Entity parent").transform;
        SaveableTilemap sceneTilemap = GameObject.FindWithTag("TilemapEntity")?.GetComponent<SaveableTilemap>();

        using FileStream stream = File.Open(path, FileMode.Open);
        using BinaryReader reader = new BinaryReader(stream);

        MapDefinition stored = ReadMapDefinition(reader, out int version);

        if (version > SaveVersion)
        {
            Debug.LogWarning($"Map was saved by a newer version ({version}).");
        }

        if (stored != null)
        {
            MapSession.Current = stored;
        }

        int count = reader.ReadInt32();
        int loadedCount = 0;

        for (int i = 0; i < count; i++)
        {
            ReadEntityRecord(reader, out string id, out string prefabID, out byte[] payload);

            using MemoryStream payloadStream = new MemoryStream(payload);
            using BinaryReader payloadReader = new BinaryReader(payloadStream);

            if (sceneTilemap != null && sceneTilemap.GetUniqueID() == id)
            {
                sceneTilemap.Read(payloadReader);
                loadedCount++;
                continue;
            }

            GameObject prefab = SaveRegistry.GetPrefab(prefabID);
            if (prefab != null)
            {
                bool isPlayer = prefab.CompareTag("PlayerEntity");
                GameObject obj;

                if (isPlayer)
                {
                    obj = GameObject.FindWithTag("PlayerEntity");
                    if (obj == null)
                    {
                        Debug.LogWarning($"Player not found in scene.");
                        continue;
                    }
                }
                else
                {
                    obj = GameObject.Instantiate(prefab);
                    obj.transform.SetParent(entityParent);
                }

                SaveableEntity entity = obj.GetComponent<SaveableEntity>();
                if (entity == null)
                {
                    Debug.LogWarning($"Prefab {prefabID} does not contain a SaveableEntity component.");
                    continue;
                }

                typeof(SaveableEntity)
                    .GetField("uniqueID", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                    .SetValue(entity, id);

                entity.Read(payloadReader);
                Register(entity);
                loadedCount++;
            }
            else
            {
                Debug.LogWarning($"Prefab {prefabID} not found for entity {id}. Skipping this entity.");
            }
        }

        foreach (SaveableEntity entity in saveables.Values)
        {
            entity.OnFinishMapLoad();
        }
    }

    /// <summary>
    /// Saves the map from the builder.
    /// </summary>
    /// <param name="map">The map to save.</param>
    public static void SaveBuilderMap(MapDefinition map)
    {
        string path = GetMapPath(map.MapId);
        byte[] previousBody = File.Exists(path) ? ReadMapBody(path) : null;
        List<BuilderEntity> builders = BuilderRegistry.GetAll();
        List<SaveableTilemap> tilemaps = saveables.Values
            .OfType<SaveableTilemap>()
            .Where(tilemap => tilemap != null)
            .ToList();

        EnsureDirectory(path);

        using (FileStream stream = File.Create(path))
        using (BinaryWriter writer = new BinaryWriter(stream))
        {
            WriteMapDefinition(writer, map);
            writer.Write(builders.Count + tilemaps.Count);

            foreach (SaveableTilemap tilemap in tilemaps)
            {
                string id = tilemap.GetUniqueID();
                string prefabID = tilemap.GetPrefabID();

                if (string.IsNullOrEmpty(id))
                {
                    Debug.LogError($"Tilemap has EMPTY ID: {tilemap.name}");
                    continue;
                }

                if (string.IsNullOrEmpty(prefabID))
                {
                    Debug.LogError($"Tilemap has EMPTY PrefabID: {tilemap.name}");
                    continue;
                }

                Debug.Log($"Saving Tilemap | ID: {id} | Prefab: {prefabID}");

                WriteEntityRecord(writer, id, prefabID, tilemap);
            }

            foreach (BuilderEntity builder in builders)
            {
                string id = builder.GetUniqueID();
                string prefabID = builder.PrefabID;

                if (string.IsNullOrEmpty(id))
                {
                    Debug.LogError($"Builder entity has EMPTY ID: {builder.name}");
                    continue;
                }

                if (string.IsNullOrEmpty(prefabID))
                {
                    Debug.LogError($"Builder entity has EMPTY PrefabID: {builder.name}");
                    continue;
                }

                WriteEntityRecord(writer, id, prefabID, builder);
            }
        }

        Debug.Log($"Saved {builders.Count} builder entities and {tilemaps.Count} tilemaps.");

        if (previousBody != null &&
            !previousBody.SequenceEqual(ReadMapBody(path)))
        {
            MapCompletion.ClearCompleted(map.MapId);
        }
    }

    /// <summary>
    /// Loads the map into the builder using BuilderEntities to omit unneeded behaviour.
    /// </summary>
    /// <param name="map">The map to load.</param>
    public static void LoadBuilderMap(MapDefinition map)
    {
        if (!SaveRegistry.IsInitialized)
        {
            SaveRegistry.InitializeRegistryFromResources();
        }

        GameObject entityParentObject = GameObject.FindWithTag("Entity parent");

        if (entityParentObject == null)
        {
            Debug.LogError("Builder load: no object tagged 'Entity parent' in the scene.");

            return;
        }

        Transform entityParent = entityParentObject.transform;

        string path = GetMapPath(map.MapId);
        if (!File.Exists(path))
        {
            Debug.LogWarning("Builder save file not found.");
            return;
        }

        foreach (BuilderEntity b in BuilderRegistry.GetAll())
        {
            UnityEngine.Object.DestroyImmediate(b.gameObject);
        }

        using FileStream stream = File.Open(path, FileMode.Open);
        using BinaryReader reader = new BinaryReader(stream);

        MapDefinition stored = ReadMapDefinition(reader, out int version);

        if (version > SaveVersion)
        {
            Debug.LogWarning($"Map was saved by a newer version ({version}).");
        }

        if (stored != null)
        {
            MapSession.Current = stored;
        }

        int count = reader.ReadInt32();
        int loadedCount = 0;

        for (int i = 0; i < count; i++)
        {
            ReadEntityRecord(reader, out string id, out string prefabID, out byte[] payload);

            using MemoryStream payloadStream = new MemoryStream(payload);
            using BinaryReader payloadReader = new BinaryReader(payloadStream);

            if (string.IsNullOrEmpty(id))
            {
                Debug.LogError("Builder load: EMPTY ID — skipping entity.");
                continue;
            }

            if (string.IsNullOrEmpty(prefabID))
            {
                Debug.LogError($"Builder load: EMPTY prefabID for entity {id} — skipping.");
                continue;
            }

            SaveableEntity existingSceneEntity = SaveManager.GetEntityByID(id);
            if (existingSceneEntity != null && existingSceneEntity is SaveableTilemap)
            {
                existingSceneEntity.Read(payloadReader);
                loadedCount++;
                continue;
            }

            GameObject go = new GameObject(prefabID);
            go.transform.SetParent(entityParent);
            BuilderEntity builder =
                BuilderEntityFactory.AddTo(go, prefabID);

            BuilderRegistry.Unregister(builder);

            typeof(SaveableEntity)
                .GetField("uniqueID", BindingFlags.NonPublic | BindingFlags.Instance)
                .SetValue(builder, id);

            builder.Initialize(prefabID);

            builder.Read(payloadReader);
            BuilderRegistry.Register(builder);
            loadedCount++;
        }

        Debug.Log($"Loaded {loadedCount}/{count} builder entities.");
    }
}