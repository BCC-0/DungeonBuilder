using UnityEngine;

/// <summary>
/// The cow enemy body. It walks around at its own speed and is as solid as a
/// wall: the player is pushed out of it, because the player and the enemies do
/// not collide in the physics settings.
/// </summary>
public class CowBody : EnemyBody
{
    /// <summary>
    /// How far the player is pushed past the edge of the body, in world units,
    /// so it does not end up exactly on the edge.
    /// </summary>
    private const float WallGap = 0.01f;

    /// <summary>
    /// The colliders that are read by the overlap check for the player.
    /// </summary>
    private readonly Collider2D[] contactBuffer = new Collider2D[8];

    [Header("Wander")]
    [SerializeField]
    [Tooltip("How long the cow keeps one random direction before it picks a new one, in seconds.")]
    private float randomWalkDuration = 1f;

    [SerializeField]
    [Tooltip("How long the cow stands still before it walks again, at least, in seconds.")]
    private float minIdleDuration = 2f;

    [SerializeField]
    [Tooltip("How long the cow stands still before it walks again, at most, in seconds.")]
    private float maxIdleDuration = 5f;

    [Header("Animation")]
    [SerializeField]
    private Animator bodyAnimator;

    private bool animationInitialized;
    private bool lastAnimationMoving;

    private Collider2D solidCollider;
    private ContactFilter2D solidContactFilter;

    private Vector2 movement;
    private float randomWalkTimer;

    /// <summary>
    /// The cow never targets the player, so it wanders even while the player
    /// is detected.
    /// </summary>
    protected override void UpdateMovement()
    {
        this.UpdateWander();
    }

    /// <summary>
    /// The cow wanders by walking in random cardinal directions, or standing
    /// still.
    /// </summary>
    protected override void UpdateWander()
    {
        if (!this.CanMove)
        {
            this.StandStill();
            return;
        }

        this.MoveRandomly();
    }

    /// <summary>
    /// Switches the body animation when the visible direction changes.
    /// </summary>
    protected override void OnVisibleDirectionChanged()
    {
        this.PlayAnimation();
    }

    /// <summary>
    /// Pushes the player out of the body, so it cannot walk through the cow.
    /// </summary>
    /// <param name="player">The player that touches the body.</param>
    protected override void OnPlayerContact(CrawlerPlayerData player)
    {
        this.PushPlayerOut(player);

        base.OnPlayerContact(player);
    }

    /// <summary>
    /// Gets the collider of the body and the filter of the overlap check for
    /// the player.
    /// </summary>
    protected override void Awake()
    {
        base.Awake();

        this.solidCollider = this.GetComponent<Collider2D>();
        this.solidContactFilter = default(ContactFilter2D);
        this.solidContactFilter.useTriggers = true;
    }

    /// <summary>
    /// Gets the push that moves the player out of the body along the axis the
    /// two overlap the least.
    /// </summary>
    /// <param name="bodyBounds">The bounds of the body.</param>
    /// <param name="playerBounds">The bounds of the player.</param>
    /// <param name="pushOut">The offset that moves the player out of the body.</param>
    /// <returns>True when the two overlap and the player has to be moved.</returns>
    private static bool TryGetPushOut(
        Bounds bodyBounds,
        Bounds playerBounds,
        out Vector2 pushOut)
    {
        pushOut = Vector2.zero;

        float overlapX = Mathf.Min(bodyBounds.max.x, playerBounds.max.x) -
            Mathf.Max(bodyBounds.min.x, playerBounds.min.x);

        float overlapY = Mathf.Min(bodyBounds.max.y, playerBounds.max.y) -
            Mathf.Max(bodyBounds.min.y, playerBounds.min.y);

        if (overlapX <= 0f || overlapY <= 0f)
        {
            return false;
        }

        if (overlapX < overlapY)
        {
            float direction = playerBounds.center.x >= bodyBounds.center.x
                ? 1f
                : -1f;

            pushOut = new Vector2(direction * (overlapX + WallGap), 0f);
            return true;
        }

        float verticalDirection = playerBounds.center.y >= bodyBounds.center.y
            ? 1f
            : -1f;

        pushOut = new Vector2(0f, verticalDirection * (overlapY + WallGap));
        return true;
    }

    /// <summary>
    /// Stops the body and shows the idle animation, which happens while a
    /// status effect prevents movement.
    /// </summary>
    private void StandStill()
    {
        this.movement = Vector2.zero;
        this.randomWalkTimer = 0f;
        this.IsMoving = false;
        this.ApplyMovement();
        this.UpdateAnimation();
    }

    /// <summary>
    /// Picks a new random cardinal direction, or standing still, when its
    /// timer expires, and walks that way until the next pick.
    /// </summary>
    private void MoveRandomly()
    {
        this.randomWalkTimer -= Time.fixedDeltaTime;

        if (this.randomWalkTimer <= 0f)
        {
            if (this.movement == Vector2.zero)
            {
                int choice = Random.Range(0, 4);

                this.movement = choice switch
                {
                    0 => Vector2.up,
                    1 => Vector2.down,
                    2 => Vector2.left,
                    _ => Vector2.right
                };

                this.FacingDirection = ToCardinalDirection(this.movement);
                this.randomWalkTimer = this.randomWalkDuration;
            }
            else
            {
                this.movement = Vector2.zero;
                this.randomWalkTimer = Random.Range(
                    Mathf.Min(this.minIdleDuration, this.maxIdleDuration),
                    Mathf.Max(this.minIdleDuration, this.maxIdleDuration));
            }
        }

        this.IsMoving = this.movement != Vector2.zero;
        this.ApplyMovement();
        this.UpdateAnimation();
    }

    /// <summary>
    /// Moves the rigidbody one step.
    /// </summary>
    private void ApplyMovement()
    {
        if (this.Rb == null)
        {
            return;
        }

        this.Rb.MovePosition(this.Rb.position +
            (this.movement * this.WanderSpeed * Time.fixedDeltaTime));
    }

    /// <summary>
    /// Moves the player out of the body when the two overlap.
    /// </summary>
    /// <param name="player">The player that touches the body.</param>
    private void PushPlayerOut(CrawlerPlayerData player)
    {
        if (player == null || this.solidCollider == null)
        {
            return;
        }

        Rigidbody2D playerBody = player.GetComponent<Rigidbody2D>();

        if (playerBody == null)
        {
            return;
        }

        int count = this.solidCollider.Overlap(this.solidContactFilter, this.contactBuffer);

        for (int index = 0; index < count; index++)
        {
            Collider2D other = this.contactBuffer[index];

            // The equipped weapon is a trigger under the player, so using its
            // bounds would push the player out at the reach of the weapon.
            if (other == null ||
                other.GetComponentInParent<WeaponHitbox>() != null ||
                other.GetComponentInParent<CrawlerPlayerData>() != player)
            {
                continue;
            }

            if (TryGetPushOut(
                this.solidCollider.bounds,
                other.bounds,
                out Vector2 pushOut))
            {
                playerBody.MovePosition(playerBody.position + pushOut);
            }

            return;
        }
    }

    /// <summary>
    /// Plays the walk or idle animation immediately on the first frame and
    /// whenever the cow starts or stops walking.
    /// </summary>
    private void UpdateAnimation()
    {
        if (!this.animationInitialized ||
            this.IsMoving != this.lastAnimationMoving)
        {
            this.PlayAnimation();
        }
    }

    /// <summary>
    /// Plays the walk or idle animation of the visible direction.
    /// </summary>
    private void PlayAnimation()
    {
        if (this.bodyAnimator == null)
        {
            return;
        }

        this.animationInitialized = true;
        this.lastAnimationMoving = this.IsMoving;

        this.bodyAnimator.Play(
            (this.IsMoving ? "Walk" : "Idle") + this.VisibleDirection);
    }
}
