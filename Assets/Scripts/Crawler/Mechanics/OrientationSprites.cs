using System;
using UnityEngine;

/// <summary>
/// A set of sprites with one sprite for each orientation.
/// </summary>
[Serializable]
public class OrientationSprites
{
    [SerializeField]
    private Sprite up;

    [SerializeField]
    private Sprite right;

    [SerializeField]
    private Sprite down;

    [SerializeField]
    private Sprite left;

    /// <summary>
    /// Gets the sprite for the given orientation.
    /// </summary>
    /// <param name="orientation">The orientation to get the sprite for.</param>
    /// <returns>The sprite, or null when it is not set.</returns>
    public Sprite Get(WallOrientation orientation)
    {
        switch (orientation)
        {
            case WallOrientation.Right:
                return this.right;
            case WallOrientation.Down:
                return this.down;
            case WallOrientation.Left:
                return this.left;
            default:
                return this.up;
        }
    }
}
