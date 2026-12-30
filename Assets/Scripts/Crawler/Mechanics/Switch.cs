using UnityEngine;

/// <summary>
/// A switch that the player flips by interacting. While it is on, it triggers
/// its triggered objects. While it is off, it removes its trigger.
/// </summary>
public class Switch : PuzzleElement, IInteractable
{
    [SerializeField]
    private Sprite offSprite;

    [SerializeField]
    private Sprite onSprite;

    private bool isOn;

    /// <summary>
    /// Gets a value indicating whether the switch is on.
    /// </summary>
    public bool IsOn => this.isOn;

    /// <inheritdoc/>
    public SpriteRenderer HighlightRenderer => this.SpriteRenderer;

    /// <inheritdoc/>
    public bool CanInteract(CrawlerPlayerHandler player)
    {
        return player != null;
    }

    /// <inheritdoc/>
    public void Interact(CrawlerPlayerHandler player)
    {
        this.Toggle();
    }

    /// <summary>
    /// Flips the switch and updates its triggered objects.
    /// </summary>
    public void Toggle()
    {
        this.isOn = !this.isOn;
        this.ApplyVisualState();
        this.SetTriggered(this.isOn);
    }

    /// <inheritdoc/>
    public override void OnFinishMapLoad()
    {
        base.OnFinishMapLoad();
        this.ApplyVisualState();
    }

    /// <summary>
    /// Shows the sprite for the current on or off state.
    /// </summary>
    private void ApplyVisualState()
    {
        if (this.SpriteRenderer == null)
        {
            return;
        }

        Sprite sprite = this.isOn ? this.onSprite : this.offSprite;

        if (sprite != null)
        {
            this.SpriteRenderer.sprite = sprite;
        }
    }
}
