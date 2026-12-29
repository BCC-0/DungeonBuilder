using UnityEngine;

/// <summary>
/// A door that blocks movement and sight. It does not connect to walls, never
/// registers in the wall grid and keeps the orientation chosen in the builder.
/// A key door opens when a key is used on it and the key is consumed. A door
/// that does not need a key is opened by puzzle elements. Enemies and items
/// can never pass through it.
/// </summary>
public class Door : TriggerableEntity
{
    /// <summary>
    /// The name under which the orientation is stored in the builder entity.
    /// </summary>
    public const string OrientationFieldName = nameof(orientation);

    [Header("Door")]
    [SerializeField]
    private Collider2D blockingCollider;

    [SerializeField]
    private Sprite openSprite;

    [SaveField(displayName: "needs key", description: "Whether the player needs a key to open this door. When off, puzzle elements open it.")]
    [SerializeField]
    private bool requiresKey = true;

    [SaveField(displayName: "orientation", description: "The direction the door faces.")]
    [SerializeField]
    private WallOrientation orientation = WallOrientation.Up;

    private bool isOpen;

    /// <summary>
    /// Gets a value indicating whether the door is open.
    /// </summary>
    public bool IsOpen => this.isOpen;

    /// <summary>
    /// Gets a value indicating whether the door needs a key to open.
    /// </summary>
    public bool RequiresKey => this.requiresKey;

    /// <summary>
    /// Gets the orientation chosen in the builder.
    /// </summary>
    public WallOrientation Orientation => this.orientation;

    /// <inheritdoc/>
    public override void Trigger()
    {
        this.Open();
    }

    /// <summary>
    /// Opens the door, so the player can pass. Enemies and items stay blocked.
    /// </summary>
    public void Open()
    {
        if (this.isOpen)
        {
            return;
        }

        this.isOpen = true;
        this.ApplyOpenState();
    }

    /// <summary>
    /// Closes the door again.
    /// </summary>
    public void Close()
    {
        if (!this.isOpen)
        {
            return;
        }

        this.isOpen = false;
        this.ApplyOpenState();
    }

    /// <summary>
    /// Tries to open the door with a key. A door that does not need a key
    /// ignores the key and waits for a puzzle element.
    /// </summary>
    /// <returns>True when the key opened the door.</returns>
    public bool TryOpenWithKey()
    {
        if (!this.requiresKey)
        {
            return false;
        }

        this.Open();
        return true;
    }

    /// <summary>
    /// Called when the map is finished loading. All entities exist now.
    /// </summary>
    public override void OnFinishMapLoad()
    {
        base.OnFinishMapLoad();

        this.ApplyOrientation();
    }

    /// <summary>
    /// Sets the orientation of the door from the saved or builder value.
    /// </summary>
    /// <param name="value">The chosen orientation.</param>
    public void SetOrientation(WallOrientation value)
    {
        this.orientation = value;
        this.ApplyOrientation();
    }

    /// <summary>
    /// Applies the orientation to the transform, the same way wall sprites
    /// are rotated.
    /// </summary>
    protected void ApplyOrientation()
    {
        float angle = -90f * (int)this.orientation;
        this.transform.localRotation = Quaternion.Euler(0f, 0f, angle);
    }

    /// <summary>
    /// Updates the sprite and the collision with the player for the current
    /// open state. The collider stays enabled, so enemies and items are always
    /// blocked.
    /// </summary>
    protected virtual void ApplyOpenState()
    {
        if (this.openSprite != null && this.SpriteRenderer != null)
        {
            this.SpriteRenderer.sprite = this.openSprite;
        }

        if (this.blockingCollider == null)
        {
            return;
        }

        CrawlerPlayerHandler player = FindAnyObjectByType<CrawlerPlayerHandler>();

        if (player == null)
        {
            return;
        }

        foreach (Collider2D playerCollider in
                 player.GetComponentsInChildren<Collider2D>(true))
        {
            Physics2D.IgnoreCollision(
                playerCollider,
                this.blockingCollider,
                this.isOpen);
        }
    }

    /// <inheritdoc/>
    protected override void Awake()
    {
        base.Awake();
        this.ApplyOrientation();
    }

    private void Start()
    {
        this.ApplyOrientation();
    }
}
