using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// One menu animal. It stands still most of the time, walks a few pixels now
/// and then, turns around at the edges of its parent and shows its own sprite.
/// </summary>
[RequireComponent(typeof(Image))]
public class MenuAnimalPrefab : MonoBehaviour
{
    /// <summary>
    /// The speed the animal walks at, in background pixels per second.
    /// </summary>
    [Header("Walking")]
    [SerializeField]
    [Tooltip("The speed the animal walks at, in background pixels per second.")]
    private float walkSpeed = 4f;

    /// <summary>
    /// How many canvas units one background pixel is.
    /// </summary>
    [SerializeField]
    [Tooltip("How many canvas units one background pixel is. The main menu background is 120 by 68 pixels shown at 1920 by 1088, so one pixel is 16 canvas units.")]
    private float canvasUnitsPerPixel = 16f;

    /// <summary>
    /// The most background pixels the animal walks in one walk.
    /// </summary>
    [SerializeField]
    [Tooltip("The most background pixels the animal walks in one walk. Each walk is at least 1 pixel.")]
    private int maxWalkPixels = 4;

    /// <summary>
    /// The shortest time the animal stands still, in seconds.
    /// </summary>
    [Header("Standing Still")]
    [SerializeField]
    [Tooltip("The shortest time the animal stands still before it walks again, in seconds.")]
    private float minIdleDuration = 2f;

    /// <summary>
    /// The longest time the animal stands still, in seconds.
    /// </summary>
    [SerializeField]
    [Tooltip("The longest time the animal stands still before it walks again, in seconds.")]
    private float maxIdleDuration = 6f;

    /// <summary>
    /// The sprite when the animal faces down.
    /// </summary>
    [Header("Sprites")]
    [SerializeField]
    [Tooltip("The sprite when the animal faces down.")]
    private Sprite downSprite;

    /// <summary>
    /// The sprite when the animal faces right.
    /// </summary>
    [SerializeField]
    [Tooltip("The sprite when the animal faces right.")]
    private Sprite rightSprite;

    /// <summary>
    /// The sprite when the animal faces up.
    /// </summary>
    [SerializeField]
    [Tooltip("The sprite when the animal faces up.")]
    private Sprite upSprite;

    /// <summary>
    /// The sprite when the animal faces left.
    /// </summary>
    [SerializeField]
    [Tooltip("The sprite when the animal faces left.")]
    private Sprite leftSprite;

    private RectTransform rectTransform;
    private RectTransform area;
    private Image image;
    private Vector2 movement;
    private float remainingWalkDistance;
    private Vector2 walkTarget;
    private float idleTimer;
    private bool isWalking;
    private EnemyBody.Direction direction;
    private EnemyBody.Direction displayedDirection;
    private bool spriteInitialized;

    /// <summary>
    /// Sets the parent whose rectangle the animal walks in and starts it in the
    /// idle state.
    /// </summary>
    /// <param name="parentArea">The rectangle the animal must stay inside.</param>
    public void Initialize(RectTransform parentArea)
    {
        this.area = parentArea;

        if (this.rectTransform == null)
        {
            this.rectTransform = this.GetComponent<RectTransform>();
        }

        this.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
        this.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);

        this.direction = EnemyBody.Direction.Down;
        this.BeginIdle();
        this.ShowSprite();
        this.PlaceRandomly();
    }

    /// <summary>
    /// Gets the components the animal uses.
    /// </summary>
    private void Awake()
    {
        this.rectTransform = this.GetComponent<RectTransform>();
        this.image = this.GetComponent<Image>();
    }

    /// <summary>
    /// Stands still or walks, then shows the current sprite.
    /// </summary>
    private void Update()
    {
        if (this.area == null)
        {
            return;
        }

        if (this.isWalking)
        {
            this.UpdateWalking();
        }
        else
        {
            this.idleTimer -= Time.deltaTime;

            if (this.idleTimer <= 0f)
            {
                this.BeginWalk();
            }
        }

        this.ShowSprite();
    }

    /// <summary>
    /// Moves the animal one step and returns to standing still on the aligned
    /// target position.
    /// </summary>
    private void UpdateWalking()
    {
        float unitsPerSecond = this.walkSpeed * this.canvasUnitsPerPixel;
        float step = Mathf.Min(
            unitsPerSecond * Time.deltaTime,
            this.remainingWalkDistance);

        this.remainingWalkDistance -= step;

        if (this.remainingWalkDistance <= 0f)
        {
            this.rectTransform.anchoredPosition = this.walkTarget;
            this.BeginIdle();

            return;
        }

        this.rectTransform.anchoredPosition += this.movement * step;
    }

    /// <summary>
    /// Picks a random cardinal direction and a walk of 1 to the maximum number
    /// of background pixels that fits inside the parent.
    /// </summary>
    private void BeginWalk()
    {
        int choice = Random.Range(0, 4);

        this.direction = choice switch
        {
            0 => EnemyBody.Direction.Down,
            1 => EnemyBody.Direction.Right,
            2 => EnemyBody.Direction.Up,
            _ => EnemyBody.Direction.Left
        };

        this.movement = this.direction switch
        {
            EnemyBody.Direction.Down => Vector2.down,
            EnemyBody.Direction.Right => Vector2.right,
            EnemyBody.Direction.Up => Vector2.up,
            _ => Vector2.left
        };

        this.ShowSprite();
        int availablePixels = this.GetAvailablePixels(this.direction);

        if (availablePixels <= 0)
        {
            this.BeginIdle();

            return;
        }

        int maxPixels = Mathf.Min(
            Mathf.Max(1, this.maxWalkPixels),
            availablePixels);
        int pixels = Random.Range(1, maxPixels + 1);
        float distance = pixels * this.canvasUnitsPerPixel;

        this.remainingWalkDistance = distance;
        this.walkTarget = this.rectTransform.anchoredPosition + (this.movement * distance);
        this.isWalking = true;
    }

    /// <summary>
    /// Stops the walk and picks a new random time to stand still.
    /// </summary>
    private void BeginIdle()
    {
        this.isWalking = false;
        this.remainingWalkDistance = 0f;
        this.idleTimer = Random.Range(
            Mathf.Min(this.minIdleDuration, this.maxIdleDuration),
            Mathf.Max(this.minIdleDuration, this.maxIdleDuration));
    }

    /// <summary>
    /// Places the animal on a random spot where the edges of its drawn sprite
    /// align with the pixel grid of its parent.
    /// </summary>
    private void PlaceRandomly()
    {
        Sprite sprite = this.image != null ? this.image.sprite : null;
        Vector2 displaySize = this.GetDisplaySize(sprite);
        Vector2 centerOffset = this.GetRectCenterOffset();
        float unit = this.canvasUnitsPerPixel;
        float halfWidth = this.area.rect.width * 0.5f;
        float halfHeight = this.area.rect.height * 0.5f;

        int maxX = Mathf.FloorToInt((this.area.rect.width - displaySize.x) / unit);
        int maxY = Mathf.FloorToInt((this.area.rect.height - displaySize.y) / unit);

        if (maxX < 0 || maxY < 0)
        {
            this.rectTransform.anchoredPosition = Vector2.zero;

            return;
        }

        float left = -halfWidth + (Random.Range(0, maxX + 1) * unit);
        float bottom = -halfHeight + (Random.Range(0, maxY + 1) * unit);

        this.rectTransform.anchoredPosition = new Vector2(
            left + (displaySize.x * 0.5f) - centerOffset.x,
            bottom + (displaySize.y * 0.5f) - centerOffset.y);
    }

    /// <summary>
    /// Gets how many whole background pixels the animal can walk in one
    /// direction before it reaches the edge of the parent.
    /// </summary>
    /// <param name="facing">The direction to walk in.</param>
    /// <returns>The number of whole background pixels that fit.</returns>
    private int GetAvailablePixels(EnemyBody.Direction facing)
    {
        Sprite sprite = this.image != null ? this.image.sprite : null;
        Vector2 displaySize = this.GetDisplaySize(sprite);
        Vector2 centerOffset = this.GetRectCenterOffset();
        Vector2 position = this.rectTransform.anchoredPosition;
        float unit = this.canvasUnitsPerPixel;
        float halfWidth = this.area.rect.width * 0.5f;
        float halfHeight = this.area.rect.height * 0.5f;
        float left = position.x + centerOffset.x - (displaySize.x * 0.5f);
        float bottom = position.y + centerOffset.y - (displaySize.y * 0.5f);
        float room;

        switch (facing)
        {
            case EnemyBody.Direction.Right:
                room = halfWidth - (left + displaySize.x);
                break;
            case EnemyBody.Direction.Left:
                room = left + halfWidth;
                break;
            case EnemyBody.Direction.Up:
                room = halfHeight - (bottom + displaySize.y);
                break;
            default:
                room = bottom + halfHeight;
                break;
        }

        return Mathf.Max(0, Mathf.FloorToInt((room / unit) + 0.001f));
    }

    /// <summary>
    /// Shows the sprite of the current direction when the direction changes and
    /// keeps the drawn sprite edges aligned with the pixel grid.
    /// </summary>
    private void ShowSprite()
    {
        if (this.image == null)
        {
            return;
        }

        if (this.spriteInitialized && this.displayedDirection == this.direction)
        {
            return;
        }

        Vector2 oldSize = this.GetDisplaySize(this.image.sprite);
        this.image.sprite = this.GetSprite(this.direction);
        Vector2 newSize = this.GetDisplaySize(this.image.sprite);

        this.spriteInitialized = true;
        this.displayedDirection = this.direction;

        Vector2 position = this.rectTransform.anchoredPosition;
        position.x += (newSize.x - oldSize.x) * 0.5f;
        position.y += (newSize.y - oldSize.y) * 0.5f;
        this.rectTransform.anchoredPosition = position;
        this.ClampToArea();
    }

    /// <summary>
    /// Gets the size of the sprite as it is drawn, in canvas units. With aspect
    /// preservation the sprite is fitted inside the rect and centered.
    /// </summary>
    /// <param name="sprite">The sprite that is drawn.</param>
    /// <returns>The drawn width and height of the sprite.</returns>
    private Vector2 GetDisplaySize(Sprite sprite)
    {
        Vector2 rectSize = this.rectTransform.rect.size;

        if (this.image == null || !this.image.preserveAspect || sprite == null)
        {
            return rectSize;
        }

        Rect spriteRect = sprite.rect;

        if (spriteRect.width <= 0f || spriteRect.height <= 0f)
        {
            return rectSize;
        }

        float scale = Mathf.Min(
            rectSize.x / spriteRect.width,
            rectSize.y / spriteRect.height);

        return new Vector2(
            spriteRect.width * scale,
            spriteRect.height * scale);
    }

    /// <summary>
    /// Gets the offset from the rect center to the drawn sprite center, in
    /// canvas units. The drawn sprite is centered in its rect.
    /// </summary>
    /// <returns>The offset from the rect center to the drawn sprite center.</returns>
    private Vector2 GetRectCenterOffset()
    {
        Vector2 size = this.rectTransform.rect.size;
        Vector2 pivot = this.rectTransform.pivot;

        return new Vector2(
            (0.5f - pivot.x) * size.x,
            (0.5f - pivot.y) * size.y);
    }

    /// <summary>
    /// Keeps the drawn sprite inside the rectangle of the parent.
    /// </summary>
    private void ClampToArea()
    {
        if (this.area == null)
        {
            return;
        }

        Sprite sprite = this.image != null ? this.image.sprite : null;
        Vector2 displaySize = this.GetDisplaySize(sprite);
        Vector2 centerOffset = this.GetRectCenterOffset();
        float halfWidth = this.area.rect.width * 0.5f;
        float halfHeight = this.area.rect.height * 0.5f;
        Vector2 position = this.rectTransform.anchoredPosition;
        float left = position.x + centerOffset.x - (displaySize.x * 0.5f);
        float bottom = position.y + centerOffset.y - (displaySize.y * 0.5f);
        float maxLeft = Mathf.Max(-halfWidth, halfWidth - displaySize.x);
        float maxBottom = Mathf.Max(-halfHeight, halfHeight - displaySize.y);
        float clampedLeft = Mathf.Clamp(left, -halfWidth, maxLeft);
        float clampedBottom = Mathf.Clamp(bottom, -halfHeight, maxBottom);

        position.x += clampedLeft - left;
        position.y += clampedBottom - bottom;
        this.rectTransform.anchoredPosition = position;
    }

    /// <summary>
    /// Gets the sprite assigned to one direction.
    /// </summary>
    /// <param name="facing">The direction to get the sprite for.</param>
    /// <returns>The sprite for that direction.</returns>
    private Sprite GetSprite(EnemyBody.Direction facing)
    {
        return facing switch
        {
            EnemyBody.Direction.Down => this.downSprite,
            EnemyBody.Direction.Right => this.rightSprite,
            EnemyBody.Direction.Up => this.upSprite,
            _ => this.leftSprite
        };
    }
}
