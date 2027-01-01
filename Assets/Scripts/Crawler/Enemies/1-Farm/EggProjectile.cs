using System.Collections;
using UnityEngine;

/// <summary>
/// An egg shot by a chicken. It flies in a straight line, damages the player
/// on contact and plays its break effects when destroyed.
/// </summary>
public class EggProjectile : MonoBehaviour
{
    /// <summary>
    /// How long a new egg ignores a wall it moves away from, in seconds.
    /// </summary>
    private const float WallIgnoreDuration = 0.1f;

    [SerializeField]
    private Rigidbody2D rb;

    [SerializeField]
    private Collider2D eggCollider;

    [SerializeField]
    private Renderer eggRenderer;

    [SerializeField]
    private ParticleSystem eggBreakEffect;

    [SerializeField]
    private ParticleSystem eggYolkEffect;

    [SerializeField]
    private float lifetime = 5f;

    private EnemyBody owner;
    private bool destroying;
    private float wallIgnoreEndTime;

    /// <summary>
    /// Launches the egg.
    /// </summary>
    /// <param name="shooter">The enemy that shot the egg, so its damage multiplier applies.</param>
    /// <param name="direction">The direction to fly in.</param>
    /// <param name="speed">The speed of the egg.</param>
    /// <param name="damageAmount">The damage before scaling by the shooter.</param>
    /// <param name="knockback">The knockback the egg should have.</param>
    public void Initialize(EnemyBody shooter, Vector2 direction, float speed, float damageAmount, float knockback)
    {
        this.owner = shooter;
        this.wallIgnoreEndTime = Time.time + WallIgnoreDuration;
        this.rb.linearVelocity = direction * speed;
        DamageSource damage = this.GetComponent<DamageSource>();
        damage.Amount = damageAmount * shooter.DamageMultiplier;
        damage.Knockback = knockback;
    }

    /// <summary>
    /// Initializes the projectile components and starts the lifetime timer.
    /// </summary>
    private void Awake()
    {
        if (this.rb == null)
        {
            this.rb = this.GetComponent<Rigidbody2D>();
        }

        if (this.eggCollider == null)
        {
            this.eggCollider = this.GetComponent<Collider2D>();
        }

        if (this.eggRenderer == null)
        {
            this.eggRenderer = this.GetComponent<Renderer>();
        }

        this.StartCoroutine(this.LifetimeRoutine());
    }

    /// <summary>
    /// Starts the egg destruction sequence when it collides with another object.
    /// </summary>
    /// <param name="collision">The collision involving the egg.</param>
    private void OnTriggerEnter2D(Collider2D collision)
    {
        int layer = collision.gameObject.layer;

        if (layer == LayerMask.NameToLayer("Player"))
        {
            this.DestroyEgg();
            return;
        }

        if (layer != LayerMask.NameToLayer("Wall"))
        {
            return;
        }

        if (Time.time < this.wallIgnoreEndTime &&
            !this.IsMovingIntoWall(collision))
        {
            return;
        }

        this.DestroyEgg();
    }

    private void OnTriggerStay2D(Collider2D collision)
    {
        if (collision.gameObject.layer != LayerMask.NameToLayer("Wall") ||
            Time.time < this.wallIgnoreEndTime)
        {
            return;
        }

        this.DestroyEgg();
    }

    private bool IsMovingIntoWall(Collider2D wall)
    {
        if (this.rb == null)
        {
            return true;
        }

        Vector2 toWall = (Vector2)wall.bounds.center - this.rb.position;
        return Vector2.Dot(this.rb.linearVelocity, toWall) > 0f;
    }

    /// <summary>
    /// Disables the egg's physical interactions and rendering, then plays its destruction effects.
    /// </summary>
    private void DestroyEgg()
    {
        if (this.destroying)
        {
            return;
        }

        this.destroying = true;

        if (this.eggCollider != null)
        {
            this.eggCollider.enabled = false;
        }

        if (this.rb != null)
        {
            this.rb.linearVelocity = Vector2.zero;
            this.rb.simulated = false;
        }

        if (this.eggRenderer != null)
        {
            this.eggRenderer.enabled = false;
        }

        this.StartCoroutine(this.PlayDestroyEffects());
    }

    /// <summary>
    /// Plays both particle effects and destroys the egg after they finish.
    /// </summary>
    /// <returns>An enumerator for the destruction effect coroutine.</returns>
    private IEnumerator PlayDestroyEffects()
    {
        if (this.eggBreakEffect != null)
        {
            this.eggBreakEffect.Play();
        }

        if (this.eggYolkEffect != null)
        {
            this.eggYolkEffect.Play();
        }

        while ((this.eggBreakEffect != null && this.eggBreakEffect.IsAlive()) ||
               (this.eggYolkEffect != null && this.eggYolkEffect.IsAlive()))
        {
            yield return null;
        }

        Destroy(this.gameObject);
    }

    /// <summary>
    /// Starts the egg destruction sequence when its lifetime expires.
    /// </summary>
    /// <returns>An enumerator for the lifetime coroutine.</returns>
    private IEnumerator LifetimeRoutine()
    {
        yield return new WaitForSeconds(this.lifetime);

        this.DestroyEgg();
    }
}