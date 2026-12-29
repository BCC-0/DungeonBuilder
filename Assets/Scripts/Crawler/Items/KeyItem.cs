using UnityEngine;

/// <summary>
/// A simple key, used like a tool. Any key opens any door that needs a key and
/// is consumed when it opens a door. Using the key checks the cell in the
/// direction the player faces for a door.
/// </summary>
[CreateAssetMenu(fileName = "NewKey", menuName = "Items/Tools/Key")]
public class KeyItem : Tool
{
    /// <summary>
    /// Initializes the key. A key has no extra setup.
    /// </summary>
    public override void Initialize()
    {
    }

    /// <summary>
    /// Opens the door in the direction the player faces when it needs a key,
    /// then removes the key from the player.
    /// </summary>
    /// <param name="direction">The direction the player faces.</param>
    /// <param name="playerHandler">The player that uses the key.</param>
    protected override void PerformAction(
        Vector2 direction,
        CrawlerPlayerHandler playerHandler)
    {
        if (playerHandler == null)
        {
            return;
        }

        Vector2 target =
            (Vector2)playerHandler.transform.position + direction.normalized;

        Collider2D hit = Physics2D.OverlapPoint(
            target,
            LayerMask.GetMask("Wall"));

        if (hit == null)
        {
            return;
        }

        Door door = hit.GetComponentInParent<Door>();

        if (door == null || !door.TryOpenWithKey())
        {
            return;
        }

        CrawlerPlayerData playerData =
            playerHandler.GetComponent<CrawlerPlayerData>();

        if (playerData != null)
        {
            playerData.RemoveItem(this);
        }
    }

    /// <summary>
    /// The key only works with the facing direction, so this does nothing.
    /// </summary>
    protected override void PerformToolAction()
    {
    }
}
