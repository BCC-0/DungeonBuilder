using UnityEngine;

/// <summary>
/// A button that the player presses by interacting. It stays pressed and
/// triggers its triggered objects for the press duration. A duration of zero
/// keeps it pressed forever.
/// </summary>
public class PuzzleButton : PuzzleElement, IInteractable
{
    [SaveField(0, 300, displayName: "press duration (s)", description: "How long the button stays pressed after it is pressed, in seconds. Zero stays pressed forever.")]
    [SerializeField]
    private float pressDuration = 5f;

    [SerializeField]
    private Sprite pressedSprite;

    private bool isPressed;
    private float remainingPressTime;
    private Sprite releasedSprite;

    /// <summary>
    /// Gets a value indicating whether the button is pressed.
    /// </summary>
    public bool IsPressed => this.isPressed;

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
        this.Press();
    }

    /// <summary>
    /// Presses the button and restarts its timer.
    /// </summary>
    public void Press()
    {
        bool wasPressed = this.isPressed;
        this.isPressed = true;
        this.remainingPressTime = Mathf.Max(0f, this.pressDuration);
        this.ApplyVisualState();

        if (!wasPressed)
        {
            this.SetTriggered(true);
        }
    }

    /// <inheritdoc/>
    protected override void Awake()
    {
        base.Awake();

        if (this.SpriteRenderer != null)
        {
            this.releasedSprite = this.SpriteRenderer.sprite;
        }
    }

    private void Update()
    {
        if (!this.isPressed || this.pressDuration <= 0f)
        {
            return;
        }

        this.remainingPressTime -= Time.deltaTime;

        if (this.remainingPressTime > 0f)
        {
            return;
        }

        this.isPressed = false;
        this.ApplyVisualState();
        this.SetTriggered(false);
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

        Sprite sprite = this.isPressed ? this.pressedSprite : this.releasedSprite;

        if (sprite != null)
        {
            this.SpriteRenderer.sprite = sprite;
        }
    }
}
