using System;

/// <summary>
/// The definition of one map: its identity, its name, who made it, its
/// description and its picture. It is stored at the top of the map file,
/// so a map is one file.
/// </summary>
public class MapDefinition
{
    /// <summary>
    /// The maximum length of a map name.
    /// </summary>
    public const int MaxNameLength = 25;

    /// <summary>
    /// The maximum length of a map description.
    /// </summary>
    public const int MaxDescriptionLength = 190;

    /// <summary>
    /// The maximum size of a map picture in bytes.
    /// </summary>
    public const int MaxPictureBytes = 4 * 1024 * 1024;

    /// <summary>
    /// Gets or sets the unique id of this map. It is also the name of its file.
    /// </summary>
    public string MapId { get; set; }

    /// <summary>
    /// Gets or sets the name the player sees.
    /// </summary>
    public string Name { get; set; }

    /// <summary>
    /// Gets or sets the id of the player who made this map.
    /// </summary>
    public string AuthorId { get; set; }

    /// <summary>
    /// Gets or sets the name of the player who made this map.
    /// </summary>
    public string AuthorName { get; set; }

    /// <summary>
    /// Gets or sets the text that describes this map.
    /// </summary>
    public string Description { get; set; }

    /// <summary>
    /// Gets or sets the picture of this map, as the bytes of an image file.
    /// </summary>
    public byte[] Picture { get; set; }

    /// <summary>
    /// Gets or sets the time this map was created, in UTC ticks.
    /// </summary>
    public long CreatedUtcTicks { get; set; }

    /// <summary>
    /// Gets or sets the time this map was last saved, in UTC ticks.
    /// </summary>
    public long UpdatedUtcTicks { get; set; }

    /// <summary>
    /// Gets a value indicating whether the local player may edit this map.
    /// A map that was shared with the player is read only, because another
    /// player made it.
    /// </summary>
    public bool IsEditable => this.AuthorId == PlayerProfile.PlayerId;

    /// <summary>
    /// Creates a new map definition with a new id and the local player as author.
    /// </summary>
    /// <param name="name">The name of the map.</param>
    /// <returns>The new definition.</returns>
    public static MapDefinition Create(string name)
    {
        long now = DateTime.UtcNow.Ticks;

        return new MapDefinition
        {
            MapId = Guid.NewGuid().ToString("N"),
            Name = name,
            AuthorId = PlayerProfile.PlayerId,
            AuthorName = PlayerProfile.PlayerName,
            Description = string.Empty,
            Picture = Array.Empty<byte>(),
            CreatedUtcTicks = now,
            UpdatedUtcTicks = now,
        };
    }
}
