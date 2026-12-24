using UnityEngine;

/// <summary>
/// A floating book that wins the level when the player touches it.
/// </summary>
public class WinBook : SaveableEntity
{
    [Header("Floating")]
    [SerializeField]
    private Transform visualRoot;

    [SerializeField]
    private float bobHeight = 0.1f;

    [SerializeField]
    private float bobSpeed = 3f;

    private float bobTime;

    /// <summary>
    /// Wins the level when the player enters the book.
    /// </summary>
    /// <param name="other">The collider that entered the book.</param>
    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!this.ExistsInWorld)
        {
            return;
        }

        CrawlerPlayerHandler player =
            other.GetComponentInParent<CrawlerPlayerHandler>();

        if (player != null)
        {
            player.Win();
        }
    }

    /// <summary>
    /// Moves the book sprite up and down around its placed position.
    /// </summary>
    private void LateUpdate()
    {
        if (this.visualRoot == null || !this.ExistsInWorld)
        {
            return;
        }

        this.bobTime += Time.deltaTime * this.bobSpeed;

        this.visualRoot.localPosition = new Vector3(
            0f,
            Mathf.Sin(this.bobTime) * this.bobHeight,
            0f);
    }
}
