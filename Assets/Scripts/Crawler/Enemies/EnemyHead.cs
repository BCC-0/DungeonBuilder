using UnityEngine;

/// <summary>
/// Base class for enemy heads. A head is consumed by an <see cref="EnemyBody"/>
/// and decides when and how that enemy acts. The base class only provides the
/// link to the body and the hooks the body calls. Everything else, such as
/// targeting, cooldowns and animation, is up to the head itself.
/// </summary>
/// <remarks>
/// Fields marked with [SaveField] on a head can be private. Only the fields
/// declared on this base class would need to be protected, because
/// SaveableEntity does not find private fields of a base class.
/// </remarks>
public abstract class EnemyHead : SaveableEntity
{
    private EnemyBody body;

    /// <summary>
    /// Gets the body that uses this head. Null until attached.
    /// </summary>
    public EnemyBody Body => this.body;

    /// <summary>
    /// Gets the direction the body is facing. The body decides when this
    /// changes, so the head always matches the visible body direction.
    /// </summary>
    public EnemyBody.Direction FacingDirection { get; private set; } = EnemyBody.Direction.Down;

    /// <summary>
    /// Gets the sprite of this head, used by the body to draw it.
    /// </summary>
    public Sprite Sprite => this.SpriteRenderer != null ? this.SpriteRenderer.sprite : null;

    /// <summary>
    /// Gets the direction used to determine the head's sorting order.
    /// Derived heads can override this when their displayed direction differs
    /// from the body's facing direction.
    /// </summary>
    protected virtual EnemyBody.Direction SortingDirection => this.FacingDirection;

    /// <summary>
    /// Gets the position of the body this head sits on.
    /// </summary>
    protected Vector2 Origin =>
        this.body != null ? (Vector2)this.body.transform.position : (Vector2)this.transform.position;

    /// <summary>
    /// Sets the direction this head should face.
    /// </summary>
    /// <param name="direction">The direction the body is facing.</param>
    public void SetFacingDirection(EnemyBody.Direction direction)
    {
        if (this.FacingDirection == direction)
        {
            return;
        }

        this.FacingDirection = direction;
        this.OnFacingDirectionChanged();
        this.UpdateSortingOrder();
    }

    /// <summary>
    /// Attaches this head to the body that uses it.
    /// </summary>
    /// <param name="enemyBody">The body that uses this head.</param>
    public void Attach(EnemyBody enemyBody)
    {
        this.body = enemyBody;

        // Start with the direction the body shows, so OnAttached already
        // sees the right direction.
        this.FacingDirection = enemyBody.VisibleDirection;

        this.SpriteRenderer.enabled = true;
        this.OnAttached();
        this.UpdateSortingOrder();
    }

    /// <summary>
    /// Called every frame by the body while the enemy is alive. The head
    /// decides what to do with it.
    /// </summary>
    public abstract void Tick();

    /// <summary>
    /// Gets the movement this head forces on its body, such as a charge. The
    /// body then ignores its own movement until the head stops overriding it.
    /// </summary>
    /// <param name="direction">The direction the body should move in.</param>
    /// <param name="speed">The speed to move at. Zero holds the body still.</param>
    /// <returns>True when the head overrides the movement of the body.</returns>
    public virtual bool TryGetMovement(out Vector2 direction, out float speed)
    {
        direction = Vector2.zero;
        speed = 0f;
        return false;
    }

    /// <summary>
    /// Called when the body this head belongs to touches the player, every
    /// physics step for as long as the contact lasts.
    /// </summary>
    /// <param name="player">The player that touches the body.</param>
    public virtual void OnContactPlayer(CrawlerPlayerData player)
    {
    }

    /// <summary>
    /// Called when the body this head belongs to runs into something that is not
    /// the player, such as a wall.
    /// </summary>
    /// <param name="collision">The collision with the obstacle.</param>
    public virtual void OnContactObstacle(Collision2D collision)
    {
    }

    /// <summary>
    /// Updates the head's sorting order. The head renders behind the body
    /// when looking up, and in front of the body in every other direction.
    /// </summary>
    protected void UpdateSortingOrder()
    {
        if (this.SpriteRenderer == null)
        {
            return;
        }

        this.SpriteRenderer.sortingOrder =
            this.SortingDirection == EnemyBody.Direction.Up ? -1 : 1;
    }

    /// <summary>
    /// Scales an attack interval by the attack speed of the body this head
    /// belongs to, so attack speed status effects work for every head that
    /// uses this helper.
    /// </summary>
    /// <param name="interval">The unscaled interval in seconds.</param>
    /// <returns>The interval after the status effects of the body are applied.</returns>
    protected float ScaleAttackInterval(float interval)
    {
        return this.body != null
            ? interval * this.body.StatusEffects.AttackSpeedMultiplier
            : interval;
    }

    /// <summary>
    /// Called when the enemy is about to receive damage. Change the amount
    /// to block or scale the damage, or react to being hit.
    /// </summary>
    /// <param name="damage">The damage that is about to be applied.</param>
    public virtual void OnDamageReceived(ref DamageInfo damage)
    {
    }

    /// <summary>
    /// Called when the enemy dies, before it is removed from the world.
    /// </summary>
    public virtual void OnDeath()
    {
    }

    /// <summary>
    /// Called when this head is attached to its body.
    /// </summary>
    protected virtual void OnAttached()
    {
    }

    /// <summary>
    /// Called when the direction this head faces changes.
    /// </summary>
    protected virtual void OnFacingDirectionChanged()
    {
    }
}
