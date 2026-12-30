using UnityEngine;

/// <summary>
/// Implemented by entities the player can interact with, such as switches,
/// buttons and locked doors.
/// </summary>
public interface IInteractable
{
    /// <summary>
    /// Gets the renderer that is tinted while the player can interact with
    /// this object.
    /// </summary>
    SpriteRenderer HighlightRenderer { get; }

    /// <summary>
    /// Checks whether the player can interact with this object right now.
    /// </summary>
    /// <param name="player">The player that wants to interact.</param>
    /// <returns>True when the object is ready to be interacted with.</returns>
    bool CanInteract(CrawlerPlayerHandler player);

    /// <summary>
    /// Interacts with this object.
    /// </summary>
    /// <param name="player">The player that interacts.</param>
    void Interact(CrawlerPlayerHandler player);
}
