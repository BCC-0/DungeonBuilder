using UnityEngine;

/// <summary>
/// A chest that opens once and drops its items. A chest that needs a key is
/// opened with a key. A chest that does not need a key is opened by interacting
/// when no puzzle element is wired to it, or by the puzzle element when one is.
/// An open chest shows its open frame and can never close again.
/// </summary>
public class Chest : UnlockableEntity
{
    [Header("Chest")]
    [SerializeField]
    private Sprite noLockSprite;

    [SerializeField]
    private Sprite lockedSprite;

    [SerializeField]
    private Sprite wiredSprite;

    [SerializeField]
    private Sprite openSprite;

    private bool isWired;
    private bool hasDropped;

    /// <inheritdoc/>
    protected override bool CanHaveDrops => true;

    /// <inheritdoc/>
    public override bool CanInteract(CrawlerPlayerHandler player)
    {
        if (player == null || this.IsOpen)
        {
            return false;
        }

        if (!this.RequiresKey)
        {
            return !this.isWired;
        }

        return base.CanInteract(player);
    }

    /// <inheritdoc/>
    public override void Interact(CrawlerPlayerHandler player)
    {
        if (!this.CanInteract(player))
        {
            return;
        }

        if (!this.RequiresKey)
        {
            this.Open();
            return;
        }

        base.Interact(player);
    }

    /// <summary>
    /// Gets the sprite the builder shows for the given key setting and wiring
    /// state. Uses the locked sprite when the chest needs a key, the wired
    /// sprite when a puzzle element triggers the chest, and the no lock sprite
    /// otherwise.
    /// </summary>
    /// <param name="requiresKey">Whether the chest needs a key.</param>
    /// <param name="wired">Whether a puzzle element wires to the chest.</param>
    /// <returns>The preview sprite, or null when none is set.</returns>
    public Sprite GetPreviewSprite(bool requiresKey, bool wired)
    {
        if (requiresKey)
        {
            return this.lockedSprite != null
                ? this.lockedSprite
                : this.noLockSprite;
        }

        if (wired && this.wiredSprite != null)
        {
            return this.wiredSprite;
        }

        return this.noLockSprite;
    }

    /// <inheritdoc/>
    public override void SetTriggered(object source, bool triggered)
    {
        if (!triggered)
        {
            return;
        }

        this.Open();
    }

    /// <inheritdoc/>
    public override void OnFinishMapLoad()
    {
        base.OnFinishMapLoad();
        this.UpdateWiredState();
    }

    /// <inheritdoc/>
    protected override Sprite GetClosedSprite()
    {
        if (this.isWired)
        {
            return this.wiredSprite;
        }

        return this.noLockSprite;
    }

    /// <inheritdoc/>
    protected override Sprite GetLockedSprite()
    {
        return this.lockedSprite;
    }

    /// <inheritdoc/>
    protected override Sprite GetOpenSprite()
    {
        if (this.openSprite != null)
        {
            return this.openSprite;
        }

        return base.GetOpenSprite();
    }

    /// <inheritdoc/>
    protected override void ApplyState()
    {
        base.ApplyState();

        if (!this.IsOpen || this.hasDropped)
        {
            return;
        }

        this.hasDropped = true;
        this.DropItems();
    }

    private void Start()
    {
        this.UpdateWiredState();
    }

    /// <summary>
    /// Finds out whether a puzzle element wires to this chest, so the closed
    /// chest shows the wired frame before any trigger arrives.
    /// </summary>
    private void UpdateWiredState()
    {
        bool wired = false;

        foreach (PuzzleElement element in FindObjectsByType<PuzzleElement>())
        {
            if (element.Triggers(this))
            {
                wired = true;
                break;
            }
        }

        if (this.isWired == wired)
        {
            return;
        }

        this.isWired = wired;
        this.ApplyVisualState();
    }
}
