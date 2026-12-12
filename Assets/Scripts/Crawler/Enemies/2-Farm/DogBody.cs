using UnityEngine;

/// <summary>
/// The dog enemy body. It wanders like the chicken while the closest other
/// enemy stays within the detection range of its body, and walks back into that
/// range when it leaves it, so the head can keep buffing the enemies around it.
/// </summary>
public class DogBody : EnemyBody
{
    /// <summary>
    /// How far the dog walks back into the range of the body before it wanders
    /// again, in blocks, so it does not stutter on the edge of the range.
    /// </summary>
    private const float RangeTolerance = 0.5f;

    [Header("Wander")]
    [SerializeField]
    [Tooltip("How long the dog keeps one random direction before it picks a new one, in seconds.")]
    private float randomWalkDuration = 1f;

    [SerializeField]
    [Tooltip("How long the dog stands still before it walks again, at least, in seconds.")]
    private float minIdleDuration = 2f;

    [SerializeField]
    [Tooltip("How long the dog stands still before it walks again, at most, in seconds.")]
    private float maxIdleDuration = 5f;

    [Header("Knockback")]
    [SerializeField]
    [Tooltip("How long the dog is pushed away before it walks again, in seconds.")]
    private float knockbackDuration = 0.2f;

    private Vector2 movement;
    private float randomWalkTimer;
    private float knockbackTimer;
    private bool isReturning;

    /// <summary>
    /// Wanders, or walks back into the range of the closest enemy. Also used
    /// while the player is detected, because the dog never targets the player.
    /// </summary>
    protected override void UpdateMovement()
    {
        this.UpdateWalking();
    }

    /// <summary>
    /// Wanders, or walks back into the range of the closest enemy.
    /// </summary>
    protected override void UpdateWander()
    {
        this.UpdateWalking();
    }

    /// <summary>
    /// Pauses the walking while the physics push moves the dog away.
    /// </summary>
    /// <param name="direction">The direction the dog is pushed in.</param>
    /// <param name="force">The strength of the push.</param>
    protected override void OnKnockbackApplied(Vector2 direction, float force)
    {
        this.knockbackTimer = this.knockbackDuration;
    }

    /// <summary>
    /// Wanders while the closest other enemy stays within the detection range
    /// of the body, and walks back into that range when it has left it.
    /// </summary>
    private void UpdateWalking()
    {
        if (!this.CanMove || this.Rb == null)
        {
            this.StandStill();
            return;
        }

        EnemyBody ally = this.FindClosestAlly();

        if (ally == null)
        {
            this.isReturning = false;
            this.MoveRandomly();
            return;
        }

        Vector2 toAlly = (Vector2)ally.transform.position - this.Rb.position;
        float range = this.DetectionRange;

        if (this.isReturning)
        {
            // Walk a little back into the range, so the dog does not stutter
            // on the edge of it.
            if (toAlly.magnitude <= range - RangeTolerance)
            {
                this.isReturning = false;
                this.randomWalkTimer = 0f;
            }
        }
        else if (toAlly.magnitude > range)
        {
            this.isReturning = true;
        }

        if (!this.isReturning)
        {
            this.MoveRandomly();
            return;
        }

        this.MoveAlongOneAxis(toAlly);
        this.ApplyMovement(this.MoveSpeed);
    }

    /// <summary>
    /// Gets the closest other enemy, or null when there is none.
    /// </summary>
    /// <returns>The closest other enemy, or null.</returns>
    private EnemyBody FindClosestAlly()
    {
        EnemyBody closest = null;
        float closestDistance = float.PositiveInfinity;
        Vector2 position = this.Origin;

        foreach (EnemyBody enemy in EnemyBody.ActiveEnemies)
        {
            if (enemy == null ||
                enemy == this ||
                !enemy.isActiveAndEnabled ||
                !enemy.ExistsInWorld)
            {
                continue;
            }

            float distance = Vector2.Distance(position, enemy.transform.position);

            if (distance >= closestDistance)
            {
                continue;
            }

            closest = enemy;
            closestDistance = distance;
        }

        return closest;
    }

    /// <summary>
    /// Sets one cardinal step towards the given direction, like the chicken.
    /// </summary>
    /// <param name="direction">The direction to walk in.</param>
    private void MoveAlongOneAxis(Vector2 direction)
    {
        if (Mathf.Abs(direction.x) > Mathf.Abs(direction.y))
        {
            this.movement = new Vector2(Mathf.Sign(direction.x), 0f);
        }
        else
        {
            this.movement = new Vector2(0f, Mathf.Sign(direction.y));
        }

        this.FacingDirection = ToCardinalDirection(this.movement);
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
        this.ApplyMovement(this.WanderSpeed);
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
        this.ApplyMovement(0f);
    }

    /// <summary>
    /// Moves the rigidbody one step, unless the physics push of the knockback
    /// is still moving the dog.
    /// </summary>
    /// <param name="speed">The speed to move at.</param>
    private void ApplyMovement(float speed)
    {
        if (this.Rb == null)
        {
            return;
        }

        // While knocked back, the physics push moves the dog instead.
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
}
