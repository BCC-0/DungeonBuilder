using UnityEngine;

/// <summary>
/// The pig enemy body. It walks around randomly and never targets the player.
/// When the player hits it with a melee weapon, it bounces off with its own
/// bounce strength.
/// </summary>
public class PigBody : EnemyBody
{
    [Header("Movement")]
    [SerializeField]
    [Tooltip("How long the pig keeps one random direction before it picks a new one, in seconds.")]
    private float randomWalkDuration = 1f;

    [SerializeField]
    [Tooltip("How long the pig stands still before it walks again, at least, in seconds.")]
    private float minIdleDuration = 2f;

    [SerializeField]
    [Tooltip("How long the pig stands still before it walks again, at most, in seconds.")]
    private float maxIdleDuration = 5f;

    [Header("Bounce")]
    [SerializeField]
    [Tooltip("How long the pig is pushed away before it walks again, in seconds.")]
    private float bounceDuration = 0.2f;

    [Header("Animation")]
    [SerializeField]
    private Animator bodyAnimator;

    private bool animationInitialized;
    private bool lastAnimationMoving;

    private Vector2 movement;
    private float randomWalkTimer;
    private float bounceTimer;

    /// <summary>
    /// Bounces the player that hit the pig with a melee weapon away with the
    /// knockback of the weapon itself. The pig does not receive that
    /// knockback, so it stays where it is. Other damage, such as
    /// projectiles, is left alone on both sides.
    /// </summary>
    /// <param name="damage">The damage that is about to be applied.</param>
    protected override void OnDamageReceived(ref DamageInfo damage)
    {
        if (!damage.Melee || damage.Team != Team.Player)
        {
            return;
        }

        if (damage.Source is IKnockbackable attacker)
        {
            attacker.ApplyKnockback(-damage.Direction, damage.Knockback);
        }

        damage = new DamageInfo(
            damage.Amount,
            damage.Direction,
            damage.Team,
            damage.Melee,
            damage.Source,
            0f,
            damage.Effects);
    }

    /// <summary>
    /// Pauses the walking while the physics push moves the pig away.
    /// </summary>
    /// <param name="direction">The direction the pig is pushed in.</param>
    /// <param name="force">The strength of the push.</param>
    protected override void OnKnockbackApplied(Vector2 direction, float force)
    {
        this.bounceTimer = this.bounceDuration;
    }

    /// <summary>
    /// The pig never reacts to the player, so it wanders even while the
    /// player is detected.
    /// </summary>
    protected override void UpdateMovement()
    {
        this.UpdateWander();
    }

    /// <summary>
    /// The pig wanders by walking in random cardinal directions, or standing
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
    /// Shows the walk or idle animation while a head moves the body, so the body
    /// walks instead of sliding around in its idle animation.
    /// </summary>
    /// <param name="direction">The direction the head moved the body in.</param>
    /// <param name="speed">The speed the head moved the body at.</param>
    protected override void OnHeadMovementApplied(Vector2 direction, float speed)
    {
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
    /// Moves the rigidbody one step, unless the physics push of the bounce
    /// is still moving the pig.
    /// </summary>
    private void ApplyMovement()
    {
        if (this.Rb == null)
        {
            return;
        }

        if (this.bounceTimer > 0f)
        {
            this.bounceTimer -= Time.fixedDeltaTime;

            if (this.bounceTimer <= 0f)
            {
                this.Rb.linearVelocity = Vector2.zero;
            }

            return;
        }

        Vector2 nextPosition = this.Rb.position
            + (this.movement * this.WanderSpeed * Time.fixedDeltaTime);

        this.Rb.MovePosition(nextPosition);
    }

    /// <summary>
    /// Plays the walk or idle animation immediately on the first frame and
    /// whenever the pig starts or stops walking.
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
