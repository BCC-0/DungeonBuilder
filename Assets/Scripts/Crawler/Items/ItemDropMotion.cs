using UnityEngine;

/// <summary>
/// Animates an item drop that bounces up and falls down to the ground.
/// It does not use the Z axis. A fake height moves the sprite up, and gravity
/// pulls it back down. The drop keeps its landing position when it lands.
/// </summary>
public class ItemDropMotion : MonoBehaviour
{
    /// <summary>
    /// The gravity of the fake height, in world units per second squared.
    /// </summary>
    private const float Gravity = 12f;

    /// <summary>
    /// The part of the bounce force used as horizontal speed.
    /// </summary>
    private const float HorizontalDriftFactor = 0.35f;

    private Collider2D[] colliders;

    private Vector2 groundPosition;
    private Vector2 direction;
    private float horizontalSpeed;
    private float height;
    private float verticalVelocity;
    private float groundZ;
    private Vector2 landingPosition;
    private bool hasLandingPosition;

    /// <summary>
    /// Calculates where a drop will land after the bounce, using the same
    /// gravity and horizontal drift as the bounce motion.
    /// </summary>
    /// <param name="startPosition">The position where the bounce starts.</param>
    /// <param name="launchDirection">The horizontal direction to bounce in.</param>
    /// <param name="bounceForce">The upward speed of the bounce.</param>
    /// <returns>The calculated landing position.</returns>
    public static Vector2 CalculateLandingPosition(
        Vector2 startPosition,
        Vector2 launchDirection,
        float bounceForce)
    {
        Vector2 direction = launchDirection.sqrMagnitude > 0f
            ? launchDirection.normalized
            : Vector2.up;
        float flightTime = bounceForce > 0f
            ? bounceForce * 2f / Gravity
            : 0f;

        return startPosition +
            direction * bounceForce * HorizontalDriftFactor * flightTime;
    }

    /// <summary>
    /// Starts the bounce toward the given landing position and disables the
    /// colliders until the drop lands.
    /// </summary>
    /// <param name="launchDirection">The horizontal direction to bounce in.</param>
    /// <param name="bounceForce">The upward speed of the bounce.</param>
    /// <param name="landingPosition">The position where the drop must land.</param>
    public void Launch(
        Vector2 launchDirection,
        float bounceForce,
        Vector2 landingPosition)
    {
        this.groundPosition = new Vector2(
            this.transform.position.x,
            this.transform.position.y);
        this.groundZ = this.transform.position.z;
        this.landingPosition = landingPosition;
        this.hasLandingPosition = true;

        Vector2 landingOffset = landingPosition - this.groundPosition;
        float flightTime = bounceForce > 0f
            ? bounceForce * 2f / Gravity
            : 0f;

        this.direction = landingOffset.sqrMagnitude > 0f
            ? landingOffset.normalized
            : launchDirection.sqrMagnitude > 0f
            ? launchDirection.normalized
            : Vector2.up;
        this.horizontalSpeed = flightTime > 0f
            ? landingOffset.magnitude / flightTime
            : 0f;
        this.height = 0f;
        this.verticalVelocity = bounceForce;

        this.colliders = this.GetComponentsInChildren<Collider2D>(true);

        foreach (Collider2D collider in this.colliders)
        {
            collider.enabled = false;
        }
    }

    private void Update()
    {
        float deltaTime = Time.deltaTime;

        this.verticalVelocity -= Gravity * deltaTime;
        this.height += this.verticalVelocity * deltaTime;
        this.groundPosition += this.direction *
            this.horizontalSpeed * deltaTime;

        if (this.height <= 0f &&
            this.verticalVelocity < 0f)
        {
            this.Land();
            return;
        }

        this.transform.position = new Vector3(
            this.groundPosition.x,
            this.groundPosition.y + this.height,
            this.groundZ);
    }

    private void Land()
    {
        if (this.hasLandingPosition)
        {
            this.groundPosition = this.landingPosition;
        }

        this.transform.position = new Vector3(
            this.groundPosition.x,
            this.groundPosition.y,
            this.groundZ);

        if (this.colliders != null)
        {
            foreach (Collider2D collider in this.colliders)
            {
                if (collider != null)
                {
                    collider.enabled = true;
                }
            }
        }

        Destroy(this);
    }
}
