using UnityEngine;

/// <summary>
/// The ram enemy body. While the head attacks it holds still for the attack
/// start animation and then charges at the charge speed of the head to the spot
/// the target stood on; otherwise it wanders around like the pig. Its woolly body slows
/// the player down on contact with the movement speed down status effect, and a
/// hit ends the charge and pushes the ram back.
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
    [SaveField(0, 300, displayName: "slow time (s)", description: "How long the slow lasts after the player touches the ram, in seconds. Zero lasts until the effect is removed, like the potion.")]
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
    /// Wanders while the head does not move the ram itself. Only called while
    /// the body detects the player.
    /// </summary>
    protected override void UpdateMovement()
    {
        this.UpdateWalking();
    }

    /// <summary>
    /// Also wanders while the body itself does not detect the player, because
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
    /// Moves the ram where its head wants it to go, keeping the knockback pause
    /// and the walk animation of the body.
    /// </summary>
    /// <param name="direction">The direction to move in.</param>
    /// <param name="speed">The speed to move at.</param>
    protected override void ApplyHeadMovement(Vector2 direction, float speed)
    {
        speed = this.ApplyMovementEffects(speed);

        this.movement = direction;
        this.IsMoving = speed > 0f;

        if (direction != Vector2.zero)
        {
            this.FacingDirection = ToCardinalDirection(direction);
        }

        this.ApplyMovement(speed);
        this.UpdateAnimation();
    }

    /// <summary>
    /// Slows the player that touches the woolly body.
    /// </summary>
    /// <param name="player">The player that touches the ram.</param>
    protected override void OnPlayerContact(CrawlerPlayerData player)
    {
        this.TrySlow(player);

        base.OnPlayerContact(player);
    }

    /// <summary>
    /// Wanders while the head does not move the ram itself.
    /// </summary>
    private void UpdateWalking()
    {
        if (!this.CanMove)
        {
            this.StandStill();
            return;
        }

        this.MoveRandomly();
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
        this.ApplyMovement(this.WanderSpeed);
        this.UpdateAnimation();
    }

    /// <summary>
    /// Stops the body and shows the idle animation, which happens while a
    /// status effect prevents movement or while the attack start animation
    /// plays.
    /// </summary>
    private void StandStill()
    {
        this.movement = Vector2.zero;
        this.randomWalkTimer = 0f;
        this.IsMoving = false;
        this.ApplyMovement(0f);
        this.UpdateAnimation();
    }

    /// <summary>
    /// Moves the rigidbody one step, unless the physics push of the knockback
    /// is still moving the ram.
    /// </summary>
    /// <param name="speed">The speed to move at.</param>
    private void ApplyMovement(float speed)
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
            + (this.movement * speed * Time.fixedDeltaTime);

        this.Rb.MovePosition(nextPosition);
    }

    /// <summary>
    /// Keeps the walk playback speed in step with the attack speed while the
    /// ram charges, and plays the walk or idle animation immediately on the
    /// first frame and whenever the ram starts or stops walking.
    /// </summary>
    private void UpdateAnimation()
    {
        if (this.bodyAnimator == null)
        {
            return;
        }

        if (this.Head is RamHead ramHead && ramHead.IsCharging)
        {
            this.bodyAnimator.speed = ramHead.ChargeAnimationSpeed;
        }
        else
        {
            this.bodyAnimator.speed = 1f;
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
    /// <param name="player">The player that touches the ram.</param>
    private void TrySlow(CrawlerPlayerData player)
    {
        if (player == null || this.slowEffect == null || Time.time < this.nextSlowTime)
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
