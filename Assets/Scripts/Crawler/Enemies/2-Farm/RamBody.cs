using UnityEngine;

/// <summary>
/// The ram enemy body. While the head attacks it charges towards the player at
/// the attacking speed of the head, and otherwise it wanders around like the
/// pig. Its woolly body slows the player down on contact with the movement
/// speed down status effect.
/// </summary>
public class RamBody : EnemyBody
{
    private const float SlowRefreshInterval = 0.25f;

    [Header("Wander")]
    [SerializeField]
    [Tooltip("How long the ram keeps one random direction before it picks a new one, in seconds.")]
    private float randomWalkDuration = 1f;

    [SerializeField]
    [Tooltip("How long the ram stands still before it walks again, at least, in seconds.")]
    private float minIdleDuration = 2f;

    [SerializeField]
    [Tooltip("How long the ram stands still before it walks again, at most, in seconds.")]
    private float maxIdleDuration = 5f;

    [Header("Wool")]
    [SerializeField]
    [Tooltip("The effect applied to the player on contact, normally Movement Speed Down.")]
    private StatusEffectDefinition slowEffect;

    [SerializeField]
    [SaveField(displayName: "slow amount", description: "The level of the movement speed down effect the player gets on contact, from I to V.")]
    private StatusEffectLevel slowAmount = StatusEffectLevel.I;

    [SerializeField]
    [Min(0f)]
    [SaveField(0f, 300f, displayName: "slow time", description: "How long the slow lasts after the player touches the ram, in seconds. Zero lasts until the effect is removed, like the potion.")]
    private float slowTime = 5f;

    [Header("Knockback")]
    [SerializeField]
    [Tooltip("How long the ram is pushed away before it walks again, in seconds.")]
    private float knockbackDuration = 0.2f;

    [Header("Animation")]
    [SerializeField]
    private Animator bodyAnimator;

    private bool animationInitialized;
    private bool lastAnimationMoving;

    private Vector2 movement;
    private float randomWalkTimer;
    private float knockbackTimer;
    private float nextSlowTime;

    /// <summary>
    /// Gets the head of this body as a ram head, or null when another head is
    /// attached.
    /// </summary>
    private RamHead Ram => this.Head as RamHead;

    /// <summary>
    /// Gets the speed of the current step: the attacking speed of the head
    /// while it attacks, and the normal move speed otherwise. Both follow the
    /// movement speed status effects.
    /// </summary>
    private float CurrentSpeed
    {
        get
        {
            RamHead head = this.Ram;

            if (head == null || !head.IsAttacking)
            {
                return this.MoveSpeed;
            }

            if (this.StatusEffects != null && this.StatusEffects.PreventsMovement)
            {
                return 0f;
            }

            return this.StatusEffects != null
                ? head.AttackingSpeed * this.StatusEffects.MoveSpeedMultiplier
                : head.AttackingSpeed;
        }
    }

    /// <summary>
    /// Charges towards the player while the head attacks, and wanders
    /// otherwise. Only called while the body detects the player.
    /// </summary>
    protected override void UpdateMovement()
    {
        this.UpdateWalking();
    }

    /// <summary>
    /// Also charges while the body itself does not detect the player, because
    /// the eyesight of the head decides when the ram attacks.
    /// </summary>
    protected override void UpdateWander()
    {
        this.UpdateWalking();
    }

    /// <summary>
    /// Pauses the walking while the physics push moves the ram away.
    /// </summary>
    /// <param name="direction">The direction the ram is pushed in.</param>
    /// <param name="force">The strength of the push.</param>
    protected override void OnKnockbackApplied(Vector2 direction, float force)
    {
        this.knockbackTimer = this.knockbackDuration;
    }

    /// <summary>
    /// Switches the body animation when the visible direction changes.
    /// </summary>
    protected override void OnVisibleDirectionChanged()
    {
        this.PlayAnimation();
    }

    /// <summary>
    /// Slows the player that touches the woolly body.
    /// </summary>
    /// <param name="collision">The collision with the player.</param>
    private void OnCollisionEnter2D(Collision2D collision)
    {
        this.TrySlow(collision.collider);
    }

    /// <summary>
    /// Keeps the slow refreshed while the player stays in contact with the
    /// woolly body.
    /// </summary>
    /// <param name="collision">The collision with the player.</param>
    private void OnCollisionStay2D(Collision2D collision)
    {
        this.TrySlow(collision.collider);
    }

    /// <summary>
    /// Charges or wanders, depending on whether the head attacks.
    /// </summary>
    private void UpdateWalking()
    {
        if (!this.CanMove)
        {
            this.StandStill();
            return;
        }

        if (this.Ram != null && this.Ram.IsAttacking)
        {
            this.ChargePlayer();
        }
        else
        {
            this.MoveRandomly();
        }
    }

    /// <summary>
    /// Walks towards the player along one axis, with the attacking speed of
    /// the head, which is the attack of the ram.
    /// </summary>
    private void ChargePlayer()
    {
        Transform playerTransform = this.PlayerTransform;

        if (playerTransform == null || this.Rb == null)
        {
            this.StandStill();
            return;
        }

        Vector2 toPlayer = (Vector2)playerTransform.position - this.Rb.position;

        this.randomWalkTimer = 0f;
        this.MoveAlongOneAxis(toPlayer);
        this.ApplyMovement();
        this.UpdateAnimation();
    }

    /// <summary>
    /// Picks the cardinal direction of the given vector and walks that way.
    /// </summary>
    /// <param name="direction">The direction to walk in.</param>
    private void MoveAlongOneAxis(Vector2 direction)
    {
        if (Mathf.Abs(direction.x) > Mathf.Abs(direction.y))
        {
            this.movement = direction.x >= 0f ? Vector2.right : Vector2.left;
            this.FacingDirection = direction.x >= 0f ? Direction.Right : Direction.Left;
        }
        else
        {
            this.movement = direction.y >= 0f ? Vector2.up : Vector2.down;
            this.FacingDirection = direction.y >= 0f ? Direction.Up : Direction.Down;
        }

        this.IsMoving = this.movement != Vector2.zero;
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

                if (this.movement == Vector2.up)
                {
                    this.FacingDirection = Direction.Up;
                }
                else if (this.movement == Vector2.down)
                {
                    this.FacingDirection = Direction.Down;
                }
                else if (this.movement == Vector2.left)
                {
                    this.FacingDirection = Direction.Left;
                }
                else
                {
                    this.FacingDirection = Direction.Right;
                }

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
    /// Moves the rigidbody one step, unless the physics push of the knockback
    /// is still moving the ram.
    /// </summary>
    private void ApplyMovement()
    {
        if (this.Rb == null)
        {
            return;
        }

        if (this.knockbackTimer > 0f)
        {
            this.knockbackTimer -= Time.fixedDeltaTime;

            if (this.knockbackTimer <= 0f)
            {
                this.Rb.linearVelocity = Vector2.zero;
            }

            return;
        }

        Vector2 nextPosition = this.Rb.position
            + (this.movement * this.CurrentSpeed * Time.fixedDeltaTime);

        this.Rb.MovePosition(nextPosition);
    }

    /// <summary>
    /// Plays the walk or idle animation immediately on the first frame and
    /// whenever the ram starts or stops walking.
    /// </summary>
    private void UpdateAnimation()
    {
        if (this.bodyAnimator == null)
        {
            return;
        }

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

    /// <summary>
    /// Applies the slow to the player, at most once per refresh interval, so
    /// the effect does not expire while the player keeps touching the ram.
    /// </summary>
    /// <param name="collider">The collider that touched the ram.</param>
    private void TrySlow(Collider2D collider)
    {
        if (this.slowEffect == null || Time.time < this.nextSlowTime)
        {
            return;
        }

        CrawlerPlayerData player = collider.GetComponentInParent<CrawlerPlayerData>();

        if (player == null)
        {
            return;
        }

        this.nextSlowTime = Time.time + SlowRefreshInterval;

        player.ApplyStatusEffect(
            this.slowEffect,
            this.slowTime,
            (int)this.slowAmount);
    }
}
