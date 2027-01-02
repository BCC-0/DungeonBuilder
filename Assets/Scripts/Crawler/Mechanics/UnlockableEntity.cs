using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Base class for entities that can be unlocked with a key or by a puzzle
/// element. An unlockable that needs a key can be opened with a key, and it
/// shows a locked sprite until it is unlocked.
/// </summary>
public abstract class UnlockableEntity : TriggerableEntity, IInteractable
{
    /// <summary>
    /// The name under which the key requirement is stored in the builder entity.
    /// </summary>
    public const string RequiresKeyFieldName = nameof(requiresKey);

    private readonly HashSet<object> triggerSources = new HashSet<object>();

    [Header("Unlockable")]
    [SaveField(displayName: "needs key", description: "Whether the player needs a key to unlock this object. When off, only puzzle elements can unlock it.")]
    [SerializeField]
    private bool requiresKey = true;

    private bool isOpen;
    private bool openedByKey;

    /// <summary>
    /// Gets a value indicating whether the unlockable is open.
    /// </summary>
    public bool IsOpen => this.isOpen;

    /// <summary>
    /// Gets a value indicating whether the unlockable needs a key.
    /// </summary>
    public bool RequiresKey => this.requiresKey;

    /// <summary>
    /// Gets a value indicating whether the unlockable still shows its locked
    /// state. It is locked while it needs a key and is not open.
    /// </summary>
    public bool IsLocked => this.requiresKey && !this.isOpen;

    /// <inheritdoc/>
    public SpriteRenderer HighlightRenderer => this.SpriteRenderer;

    /// <summary>
    /// Checks whether the player can unlock this object by interacting. It is
    /// ready while it is locked and the player carries a key.
    /// </summary>
    /// <param name="player">The player that wants to interact.</param>
    /// <returns>True when the player can unlock this object.</returns>
    public virtual bool CanInteract(CrawlerPlayerHandler player)
    {
        if (player == null || !this.IsLocked)
        {
            return false;
        }

        CrawlerPlayerData playerData = player.GetComponent<CrawlerPlayerData>();

        return playerData != null && playerData.HasKey();
    }

    /// <summary>
    /// Unlocks this object with a key from the player's inventory.
    /// </summary>
    /// <param name="player">The player that interacts.</param>
    public virtual void Interact(CrawlerPlayerHandler player)
    {
        if (!this.CanInteract(player))
        {
            return;
        }

        CrawlerPlayerData playerData = player.GetComponent<CrawlerPlayerData>();

        if (playerData != null)
        {
            playerData.UseKeyOn(this);
        }
    }

    /// <summary>
    /// Sets whether the given puzzle element triggers this unlockable. It opens
    /// while at least one element triggers it. It closes again when no element
    /// triggers it, unless a key opened it.
    /// </summary>
    /// <param name="source">The puzzle element that changed its state.</param>
    /// <param name="triggered">True when the element triggers this unlockable.</param>
    public override void SetTriggered(object source, bool triggered)
    {
        if (triggered)
        {
            this.triggerSources.Add(source);
            this.Open();
            return;
        }

        if (!this.triggerSources.Remove(source) ||
            this.triggerSources.Count > 0 ||
            this.openedByKey)
        {
            return;
        }

        this.Close();
    }

    /// <summary>
    /// Opens the unlockable.
    /// </summary>
    public void Open()
    {
        if (this.isOpen)
        {
            return;
        }

        this.isOpen = true;
        this.ApplyState();
    }

    /// <summary>
    /// Closes the unlockable again.
    /// </summary>
    public void Close()
    {
        if (!this.isOpen)
        {
            return;
        }

        this.isOpen = false;
        this.ApplyState();
    }

    /// <summary>
    /// Tries to open the unlockable with a key. An unlockable that does not
    /// need a key ignores the key and waits for a puzzle element.
    /// </summary>
    /// <returns>True when the key opened the unlockable.</returns>
    public bool TryOpenWithKey()
    {
        if (!this.requiresKey || this.isOpen)
        {
            return false;
        }

        this.openedByKey = true;
        this.Open();
        return true;
    }

    /// <summary>
    /// Called when the map is finished loading. All entities exist now.
    /// </summary>
    public override void OnFinishMapLoad()
    {
        base.OnFinishMapLoad();
        this.ApplyState();
    }

    /// <summary>
    /// Gets the sprite shown when the unlockable is closed and not locked.
    /// </summary>
    /// <returns>The closed sprite.</returns>
    protected abstract Sprite GetClosedSprite();

    /// <summary>
    /// Gets the sprite shown when the unlockable needs a key and is not open.
    /// </summary>
    /// <returns>The locked sprite.</returns>
    protected abstract Sprite GetLockedSprite();

    /// <summary>
    /// Gets the sprite shown when the unlockable is open. Uses the closed
    /// sprite by default.
    /// </summary>
    /// <returns>The open sprite.</returns>
    protected virtual Sprite GetOpenSprite()
    {
        return this.GetClosedSprite();
    }

    /// <summary>
    /// Updates the unlockable for the current locked and open state.
    /// </summary>
    protected virtual void ApplyState()
    {
        this.ApplyVisualState();
    }

    /// <summary>
    /// Updates the sprite for the current locked and open state.
    /// </summary>
    protected void ApplyVisualState()
    {
        if (this.SpriteRenderer == null)
        {
            return;
        }

        Sprite sprite;

        if (this.IsLocked)
        {
            sprite = this.GetLockedSprite();
        }
        else if (this.isOpen)
        {
            sprite = this.GetOpenSprite();
        }
        else
        {
            sprite = this.GetClosedSprite();
        }

        if (sprite != null)
        {
            this.SpriteRenderer.sprite = sprite;
        }
    }
}
