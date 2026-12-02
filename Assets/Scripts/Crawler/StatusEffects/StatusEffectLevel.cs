/// <summary>
/// The level a status effect is applied at. The numerals match the level badge
/// shown next to the status icon.
/// </summary>
public enum StatusEffectLevel
{
    /// <summary>
    /// The weakest level.
    /// </summary>
    I = 1,

    /// <summary>
    /// The second level.
    /// </summary>
    II = 2,

    /// <summary>
    /// The third level.
    /// </summary>
    III = 3,

    /// <summary>
    /// The fourth level.
    /// </summary>
    IV = 4,

    /// <summary>
    /// The strongest level. Status effects support at most five levels.
    /// </summary>
    V = 5,
}
