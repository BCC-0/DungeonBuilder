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

    /// <summary>
    /// Starts the bounce in the given horizontal direction and disables the
    /// colliders until the drop lands.
    /// </summary>
    /// <param name="launchDirection">The horizontal direction to bounce in.</param>
    /// <param name="bounceForce">The upward speed of the bounce.</param>
    public void Launch(Vector2 launchDirection, float bounceForce)
    {
        this.groundPosition = this.transform.position;
        this.groundZ = this.transform.position.z;
        this.direction = launchDirection.sqrMagnitude > 0f
            ? launchDirection.normalized
            : Vector2.up;
        this.horizontalSpeed = bounceForce * HorizontalDriftFactor;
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
