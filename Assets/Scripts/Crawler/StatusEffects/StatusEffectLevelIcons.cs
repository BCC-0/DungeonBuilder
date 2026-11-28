using UnityEngine;

/// <summary>
/// Holds the sprites that show the level of a status effect, such as the Roman
/// numerals for level one to five, and how long those icons take to fade.
/// Place one on the world UI prefab; <see cref="EntityWorldUI"/> reads it to
/// draw the level in front of every status icon.
/// </summary>
public class StatusEffectLevelIcons : MonoBehaviour
{
    [SerializeField]
    [Tooltip("The sprites of level one, two, three and so on, in that order.")]
    private Sprite[] levelIcons;

    [SerializeField]
    [Min(0f)]
    [Tooltip("How long the status icons and level badges take to fade in and out, in seconds.")]
    private float fadeDuration = 0.15f;

    /// <summary>
    /// Gets how long the status icons and level badges take to fade in and
    /// out, in seconds.
    /// </summary>
    public float FadeDuration => Mathf.Max(0f, this.fadeDuration);

    /// <summary>
    /// Gets the sprite of the given level.
    /// </summary>
    /// <param name="level">The level, starting at one.</param>
    /// <returns>The sprite of that level, or null when there is none.</returns>
    public Sprite GetIcon(int level)
    {
        if (this.levelIcons == null ||
            level < 1 ||
            level > this.levelIcons.Length)
        {
            return null;
        }

        return this.levelIcons[level - 1];
    }
}
