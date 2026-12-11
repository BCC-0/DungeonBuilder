using UnityEngine;

/// <summary>
/// The dog enemy body. It walks to the closest other enemy within a few blocks,
/// so the head can buff that enemy, and wanders like the chicken while no other
/// enemy is near.
/// </summary>
public class DogBody : EnemyBody
{
    /// <summary>
    /// The distance within which the dog looks for the closest other enemy, in
    /// blocks. This is fixed, so the builder shows one consistent field set.
    /// </summary>
    private const float AllyRange = 3f;

    /// <summary>
    /// The distance the dog keeps from the enemy it walks to, in blocks, so the
    /// two do not walk into each other.
    /// </summary>
    private const float StopDistance = 1f;

    /// <summary>
    /// How far the dog may pass the stop distance before it walks again, so it
    /// does not stutter on the edge of that distance.
    /// </summary>
    private const float DistanceTolerance = 0.2f;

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

    /// <summary>
    /// Walks to the closest other enemy. Also used while the player is
    /// detected, because the dog never targets the player.
    /// </summary>
    protected override void UpdateMovement()
    {
        this.UpdateWalking();
    }

    /// <summary>
    /// Walks to the closest other enemy, and wanders when there is none.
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
    /// Walks towards the closest other enemy within the ally range, and
    /// wanders otherwise.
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
            this.MoveRandomly();
            return;
        }

        // Make sure the random walk picks a fresh direction next time.
        this.randomWalkTimer = 0f;

        Vector2 toAlly = (Vector2)ally.transform.position - this.Rb.position;

        if (toAlly.magnitude > StopDistance + DistanceTolerance)
        {
            this.MoveAlongOneAxis(toAlly);
        }
        else
        {
            // Close enough to the enemy the dog walks to.
            this.movement = Vector2.zero;
            this.IsMoving = false;
        }

        this.ApplyMovement(this.MoveSpeed);
    }

    /// <summary>
    /// Gets the closest other enemy within the ally range, or null when none is
    /// near.
    /// </summary>
    /// <returns>The closest other enemy, or null.</returns>
    private EnemyBody FindClosestAlly()
    {
        EnemyBody closest = null;
        float closestDistance = AllyRange;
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

            if (distance > closestDistance)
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
