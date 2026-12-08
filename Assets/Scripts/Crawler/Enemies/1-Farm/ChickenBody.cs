using UnityEngine;

/// <summary>
/// The chicken enemy body behaviour.
/// </summary>
public class ChickenBody : EnemyBody
{
    [Header("Movement")]
    [SerializeField]
    [SaveField(min: 1, max: 15, displayName: "distance", description: "The distance this enemy tries to be from the player.")]
    private int minDistance = 3;

    private float distanceTolerance = 0.2f;
    private float randomWalkDuration = 1f;

    [SerializeField]
    [Tooltip("How long the chicken stands still before it walks again while it does not target the player, at least, in seconds.")]
    private float minIdleDuration = 2f;

    [SerializeField]
    [Tooltip("How long the chicken stands still before it walks again while it does not target the player, at most, in seconds.")]
    private float maxIdleDuration = 5f;

    [Header("Knockback")]
    [SerializeField]
    private float knockbackDuration = 0.2f;

    [Header("Animation")]
    [SerializeField]
    private Animator bodyAnimator;

    private bool lastAnimationMoving;
    private bool animationInitialized;

    private Vector2 movement;
    private float randomWalkTimer;
    private float knockbackTimer;


    /// <summary>
    /// Pauses the walking after knockback is applied.
    /// </summary>
    /// <param name="direction">The direction to push in.</param>
    /// <param name="force">The strength of the push.</param>
    protected override void OnKnockbackApplied(
        Vector2 direction,
        float force)
    {
        this.knockbackTimer = this.knockbackDuration;
    }

    /// <summary>
    /// Gets the animator.
    /// </summary>
    protected override void Awake()
    {
        base.Awake();
    }

    /// <summary>
    /// The chicken body tries to walk towards a minimum distance from the player and attack from there.
    /// Only called while the player is detected.
    /// </summary>
    protected override void UpdateMovement()
    {
        if (!this.CanMove)
        {
            this.StandStill();
            return;
        }

        Transform playerTransform = this.PlayerTransform;

        if (playerTransform == null || this.Rb == null)
        {
            // No player to react to: stand still.
            this.movement = Vector2.zero;
            this.IsMoving = false;
            this.UpdateAnimation();
            return;
        }

        // Make sure the random walk picks a fresh direction next time.
        this.randomWalkTimer = 0f;

        Vector2 toPlayer = (Vector2)playerTransform.position - this.Rb.position;
        float distance = toPlayer.magnitude;

        if (distance > this.minDistance + this.distanceTolerance)
        {
            // Too far away: approach the player.
            this.MoveAlongOneAxis(toPlayer);
        }
        else if (distance < this.minDistance - this.distanceTolerance)
        {
            // Too close: move away from the player.
            this.MoveAlongOneAxis(-toPlayer);
        }
        else
        {
            // Close enough to the preferred distance.
            this.movement = Vector2.zero;
            this.IsMoving = false;
        }

        this.ApplyMovement(this.MoveSpeed);
        this.UpdateAnimation();
    }

    /// <summary>
    /// The chicken wanders by walking in random cardinal directions,
    /// or standing still, while the player is not detected.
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
    /// Stops the body and shows the idle animation, which is what happens
    /// while a status effect prevents movement.
    /// </summary>
    private void StandStill()
    {
        this.movement = Vector2.zero;
        this.randomWalkTimer = 0f;
        this.IsMoving = false;
        this.ApplyMovement(this.MoveSpeed);
        this.UpdateAnimation();
    }

    /// <summary>
    /// Switches the body animation when the visible direction changes.
    /// The delay itself is handled by the base class.
    /// </summary>
    protected override void OnVisibleDirectionChanged()
    {
        if (this.bodyAnimator == null)
        {
            return;
        }

        this.PlayAnimation();
    }

    /// <summary>
    /// Shows the walk or idle animation while a head moves the body, so the body
    /// walks instead of sliding around in its idle animation.
    /// </summary>
    /// <param name="direction">The direction the head moved the body in.</param>
    /// <param name="speed">The speed the head moved the body at.</param>
    protected override void OnHeadMovementApplied(Vector2 direction, float speed)
    {
        this.UpdateAnimation();
    }

    private void MoveAlongOneAxis(Vector2 direction)
    {
        if (Mathf.Abs(direction.x) > Mathf.Abs(direction.y))
        {
            this.movement = new Vector2(Mathf.Sign(direction.x), 0f);
            this.FacingDirection = direction.x >= 0
                ? Direction.Right
                : Direction.Left;
        }
        else
        {
            this.movement = new Vector2(0f, Mathf.Sign(direction.y));
            this.FacingDirection = direction.y >= 0
                ? Direction.Up
                : Direction.Down;
        }

        this.IsMoving = this.movement != Vector2.zero;
    }

    private void MoveRandomly()
    {
        this.randomWalkTimer -= Time.fixedDeltaTime;

        if (this.randomWalkTimer <= 0f)
        {
            if (this.movement == Vector2.zero)
            {
                // Pick a random cardinal direction and walk it for a moment.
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
                // Stand still again for a while before the next walk.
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
    /// Moves the rigidbody one step, unless the physics push of the knockback
    /// is still moving the chicken.
    /// </summary>
    /// <param name="speed">The speed to move at.</param>
    private void ApplyMovement(float speed)
    {
        if (this.Rb == null)
        {
            return;
        }

        // While knocked back, the physics push moves the chicken instead.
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

    private void UpdateAnimation()
    {
        if (this.bodyAnimator == null)
        {
            return;
        }

        // Initialize the animation immediately.
        if (!this.animationInitialized)
        {
            this.PlayAnimation();
            return;
        }

        // Walking/idle transitions remain immediate.
        if (this.IsMoving != this.lastAnimationMoving)
        {
            this.PlayAnimation();
        }
    }

    private void PlayAnimation()
    {
        string stateName =
            (this.IsMoving ? "Walk" : "Idle") + this.VisibleDirection;

        this.bodyAnimator.Play(stateName);

        this.lastAnimationMoving = this.IsMoving;
        this.animationInitialized = true;
    }
}
