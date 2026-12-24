/// <summary>
/// Keeps the map that is open while the game moves between scenes.
/// The builder and the crawler both read it, so no scene field has to be set.
/// </summary>
public static class MapSession
{
    /// <summary>
    /// Gets or sets the map that is open in the builder or the crawler.
    /// </summary>
    public static MapDefinition Current { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the crawler was started from
    /// the map list. When it was, leaving the crawler returns to the map list
    /// instead of the builder.
    /// </summary>
    public static bool CameFromMapList { get; set; }
}
