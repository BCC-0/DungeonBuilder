using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// A pressure plate that triggers while the rigidbody of an entity is on it.
/// Projectiles do not trigger it. When nothing is on it, it removes its
/// trigger again.
/// </summary>
public class PressurePlate : PuzzleElement
{
    private readonly HashSet<Collider2D> collidersOnPlate = new HashSet<Collider2D>();

    [SerializeField]
    private Sprite pressedSprite;

    private Sprite releasedSprite;

    /// <summary>
    /// Gets a value indicating whether an entity is on the plate.
    /// </summary>
    public bool IsPressed => this.collidersOnPlate.Count > 0;

    /// <inheritdoc/>
    protected override void Awake()
    {
        base.Awake();

        if (this.SpriteRenderer != null)
        {
            this.releasedSprite = this.SpriteRenderer.sprite;
        }
    }

    /// <summary>
    /// Checks whether a collider belongs to an entity. Entities have a
    /// rigidbody with a <see cref="SaveableEntity"/> on the same object.
    /// Projectiles have a rigidbody but no saveable entity.
    /// </summary>
    /// <param name="other">The collider to check.</param>
    /// <returns>True when the collider belongs to an entity.</returns>
    private static bool IsEntityCollider(Collider2D other)
    {
        if (other == null)
        {
            return false;
        }

        Rigidbody2D body = other.attachedRigidbody;

        return body != null && body.GetComponent<SaveableEntity>() != null;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!IsEntityCollider(other) || !this.collidersOnPlate.Add(other))
        {
            return;
        }

        if (this.collidersOnPlate.Count == 1)
        {
            this.SetTriggered(true);
            this.ApplyVisualState();
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (!this.collidersOnPlate.Remove(other))
        {
            return;
        }

        if (this.collidersOnPlate.Count == 0)
        {
            this.SetTriggered(false);
            this.ApplyVisualState();
        }
    }

    private void OnDisable()
    {
        if (this.collidersOnPlate.Count == 0)
        {
            return;
        }

        this.collidersOnPlate.Clear();
        this.SetTriggered(false);
        this.ApplyVisualState();
    }

    /// <summary>
    /// Shows the sprite for the current pressed or released state.
    /// </summary>
    private void ApplyVisualState()
    {
        if (this.SpriteRenderer == null)
        {
            return;
        }

        Sprite sprite = this.IsPressed ? this.pressedSprite : this.releasedSprite;

        if (sprite != null)
        {
            this.SpriteRenderer.sprite = sprite;
        }
    }
}
