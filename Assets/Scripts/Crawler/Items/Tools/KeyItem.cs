using UnityEngine;

/// <summary>
/// A simple key, used like a tool. Any key unlocks any unlockable that needs a
/// key and is consumed when it unlocks one. Using the key checks the cell in the
/// direction the player faces for an unlockable.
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
    /// Unlocks the unlockable in the direction the player faces when it needs a
    /// key, then removes the key from the player.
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

        // Player and unlockable roots sit at the bottom-center of their cells,
        // so add half a cell up to check the center of the cell in front.
        Vector2 target =
            (Vector2)playerHandler.transform.position +
            new Vector2(0f, 0.5f) +
            direction.normalized;

        Collider2D hit = Physics2D.OverlapPoint(
            target,
            LayerMask.GetMask("Wall"));

        if (hit == null)
        {
            return;
        }

        UnlockableEntity unlockable = hit.GetComponentInParent<UnlockableEntity>();

        if (unlockable == null || !unlockable.TryOpenWithKey())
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
