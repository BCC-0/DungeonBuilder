using UnityEngine;

/// <summary>
/// Formats positions for messages, so every log shows the whole grid
/// coordinates the builder uses instead of a Vector3 with fractions.
/// </summary>
public static class GridPositionText
{
    /// <summary>
    /// Formats a world position as the whole numbers of its grid cell.
    /// </summary>
    /// <param name="position">The world position to format.</param>
    /// <returns>The cell as "x,y", for example "3,4".</returns>
    public static string Format(Vector3 position)
    {
        return $"{Mathf.FloorToInt(position.x)},{Mathf.FloorToInt(position.y)}";
    }

    /// <summary>
    /// Formats a grid cell.
    /// </summary>
    /// <param name="cell">The cell to format.</param>
    /// <returns>The cell as "x,y", for example "3,4".</returns>
    public static string Format(Vector2Int cell)
    {
        return $"{cell.x},{cell.y}";
    }
}
