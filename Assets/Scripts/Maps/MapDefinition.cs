using System;

/// <summary>
/// The definition of one map: its identity, its name and who made it.
/// It is stored at the top of the map file, so a map is one file.
/// </summary>
public class MapDefinition
{
    /// <summary>
    /// The maximum length of a map name.
    /// </summary>
    public const int MaxNameLength = 40;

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
            CreatedUtcTicks = now,
            UpdatedUtcTicks = now,
        };
    }
}
