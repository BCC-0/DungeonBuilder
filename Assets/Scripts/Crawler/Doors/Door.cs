using UnityEngine;

/// <summary>
/// A door that blocks movement and sight. It does not connect to walls, never
/// registers in the wall grid and keeps the orientation chosen in the builder.
/// A door that needs a key opens when a key is used on it and the key is
/// consumed. A door that does not need a key is opened by puzzle elements.
/// Items can never pass through it. An open door lets the player and enemies pass.
/// </summary>
public class Door : UnlockableEntity
{
    /// <summary>
    /// The name under which the orientation is stored in the builder entity.
    /// </summary>
    public const string OrientationFieldName = nameof(orientation);

    [Header("Door")]
    [SerializeField]
    private Collider2D blockingCollider;

    [SerializeField]
    private OrientationSprites closedSprites = new OrientationSprites();

    [SerializeField]
    private OrientationSprites lockedSprites = new OrientationSprites();

    [SerializeField]
    private OrientationSprites openSprites = new OrientationSprites();

    [SaveField(displayName: "orientation", description: "The direction the door faces.")]
    [SerializeField]
    private WallOrientation orientation = WallOrientation.Up;

    /// <summary>
    /// Gets the orientation chosen in the builder.
    /// </summary>
    public WallOrientation Orientation => this.orientation;

    /// <summary>
    /// Gets the sprite the builder shows for the given orientation and key
    /// setting. Falls back to the closed sprite when the locked sprite is not
    /// set.
    /// </summary>
    /// <param name="value">The chosen orientation.</param>
    /// <param name="requiresKey">Whether the door needs a key.</param>
    /// <returns>The preview sprite, or null when none is set.</returns>
    public Sprite GetPreviewSprite(WallOrientation value, bool requiresKey)
    {
        if (requiresKey)
        {
            Sprite locked = this.lockedSprites.Get(value);

            if (locked != null)
            {
                return locked;
            }
        }

        return this.closedSprites.Get(value);
    }

    /// <summary>
    /// Sets the orientation of the door from the saved or builder value.
    /// </summary>
    /// <param name="value">The chosen orientation.</param>
    public void SetOrientation(WallOrientation value)
    {
        this.orientation = value;
        this.ApplyVisualState();
    }

    /// <inheritdoc/>
    protected override Sprite GetClosedSprite()
    {
        return this.closedSprites.Get(this.orientation);
    }

    /// <inheritdoc/>
    protected override Sprite GetLockedSprite()
    {
        return this.lockedSprites.Get(this.orientation);
    }

    /// <inheritdoc/>
    protected override Sprite GetOpenSprite()
    {
        Sprite sprite = this.openSprites.Get(this.orientation);

        if (sprite != null)
        {
            return sprite;
        }

        return base.GetOpenSprite();
    }

    /// <inheritdoc/>
    protected override void ApplyState()
    {
        base.ApplyState();
        this.UpdatePassableCollision();
    }

    /// <inheritdoc/>
    protected override void Awake()
    {
        base.Awake();
        this.ApplyVisualState();
    }

    private void Start()
    {
        this.ApplyVisualState();
    }

    /// <summary>
    /// Ignores or restores the collision with the player and enemies for the
    /// current open state. The collider stays enabled, so items are always
    /// blocked.
    /// </summary>
    private void UpdatePassableCollision()
    {
        if (this.blockingCollider == null)
        {
            return;
        }

        CrawlerPlayerHandler player = FindAnyObjectByType<CrawlerPlayerHandler>();

        if (player != null)
        {
            foreach (Collider2D playerCollider in
                     player.GetComponentsInChildren<Collider2D>(true))
            {
                Physics2D.IgnoreCollision(
                    playerCollider,
                    this.blockingCollider,
                    this.IsOpen);
            }
        }

        foreach (EnemyBody enemy in EnemyBody.ActiveEnemies)
        {
            if (enemy == null)
            {
                continue;
            }

            foreach (Collider2D enemyCollider in
                     enemy.GetComponentsInChildren<Collider2D>(true))
            {
                Physics2D.IgnoreCollision(
                    enemyCollider,
                    this.blockingCollider,
                    this.IsOpen);
            }
        }
    }
}
