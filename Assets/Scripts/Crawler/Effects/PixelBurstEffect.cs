using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Spawns a short burst of small pixel blocks cut out of the sprites of an
/// entity that is about to disappear, so the enemy seems to fall apart into
/// its own pixels. Everything about the look can be tuned on the prefab.
/// </summary>
public class PixelBurstEffect : MonoBehaviour
{
    private static readonly Dictionary<
        (Texture2D Texture, int X, int Y, int Width, int Height, float PixelsPerUnit),
        Sprite> BlockSprites =
        new Dictionary<(Texture2D Texture, int X, int Y, int Width, int Height, float PixelsPerUnit), Sprite>();

    private readonly List<PixelBlock> blocks = new List<PixelBlock>();

    [Header("Appearance")]
    [SerializeField]
    [Tooltip("Size of a block in pixels. Use 2 to merge pixels into bigger, cheaper blocks.")]
    private int blockSize = 1;

    [SerializeField]
    [Tooltip("Maximum amount of blocks per sprite. Bigger sprites are sampled with bigger blocks.")]
    private int maxBlocksPerSprite = 256;

    [SerializeField]
    private Color tint = Color.white;

    [Header("Motion")]
    [SerializeField]
    private Vector2 startVelocity = new Vector2(0f, 4f);

    [SerializeField]
    private Vector2 velocitySpread = new Vector2(6f, 3f);

    [SerializeField]
    private float gravity = -20f;

    [SerializeField]
    private float drag = 0.5f;

    [SerializeField]
    private Vector2 spinSpeed = new Vector2(-540f, 540f);

    [Header("Lifetime")]
    [SerializeField]
    private float lifetime = 1.1f;

    [SerializeField]
    [Range(0f, 1f)]
    private float lifetimeVariation = 0.25f;

    [SerializeField]
    private AnimationCurve fadeCurve = new AnimationCurve(
        new Keyframe(0f, 1f),
        new Keyframe(0.7f, 1f),
        new Keyframe(1f, 0f));

    [SerializeField]
    private AnimationCurve scaleCurve = new AnimationCurve(
        new Keyframe(0f, 1f),
        new Keyframe(1f, 0.5f));

    [Header("Sorting")]
    [SerializeField]
    private int sortingOrderOffset = 1;

    private SortingGroup sortingGroup;
    private bool playing;

    /// <summary>
    /// Fills this effect with blocks taken from the current sprites of the
    /// given renderers. Call it right before the source objects are destroyed.
    /// </summary>
    /// <param name="renderers">The renderers whose sprites should burst.</param>
    public void Play(IReadOnlyList<SpriteRenderer> renderers)
    {
        if (renderers == null ||
            renderers.Count == 0)
        {
            return;
        }

        this.SetupSorting(renderers[0]);

        for (int i = 0; i < renderers.Count; i++)
        {
            SpriteRenderer source = renderers[i];

            if (source == null ||
                source.sprite == null)
            {
                continue;
            }

            this.SpawnBlocks(source);
        }

        if (this.blocks.Count == 0)
        {
            Destroy(this.gameObject);
            return;
        }

        this.playing = true;

        // Safety net in case the last block is never reached.
        Destroy(this.gameObject, this.GetLongestLifetime() + 0.1f);
    }

    private static Sprite CreateBlockSprite(
        Texture2D texture,
        Rect rect,
        float pixelsPerUnit)
    {
        (Texture2D Texture, int X, int Y, int Width, int Height, float PixelsPerUnit) key =
            (texture,
             Mathf.RoundToInt(rect.x),
             Mathf.RoundToInt(rect.y),
             Mathf.RoundToInt(rect.width),
             Mathf.RoundToInt(rect.height),
             pixelsPerUnit);

        if (BlockSprites.TryGetValue(key, out Sprite cached))
        {
            return cached;
        }

        Sprite block = Sprite.Create(
            texture,
            rect,
            new Vector2(0.5f, 0.5f),
            pixelsPerUnit,
            0,
            SpriteMeshType.FullRect);

        BlockSprites.Add(key, block);

        return block;
    }

    private void SetupSorting(SpriteRenderer source)
    {
        this.sortingGroup = this.GetComponent<SortingGroup>();

        if (this.sortingGroup == null)
        {
            this.sortingGroup = this.gameObject.AddComponent<SortingGroup>();
        }

        SortingGroup sourceGroup = source.GetComponentInParent<SortingGroup>();

        if (sourceGroup == null)
        {
            return;
        }

        this.sortingGroup.sortingLayerID = sourceGroup.sortingLayerID;
        this.sortingGroup.sortingOrder = sourceGroup.sortingOrder;
    }

    private void SpawnBlocks(SpriteRenderer source)
    {
        Sprite sprite = source.sprite;
        Texture2D texture = sprite.texture;

        if (texture == null)
        {
            return;
        }

        Rect spriteRect = sprite.textureRect;
        int rectWidth = Mathf.RoundToInt(spriteRect.width);
        int rectHeight = Mathf.RoundToInt(spriteRect.height);

        if (rectWidth <= 0 ||
            rectHeight <= 0)
        {
            return;
        }

        int size = Mathf.Max(1, this.blockSize);
        int columns = Mathf.CeilToInt(rectWidth / (float)size);
        int rows = Mathf.CeilToInt(rectHeight / (float)size);
        int step = this.GetStep(columns * rows);
        int blockPixels = size * step;

        Bounds spriteBounds = sprite.bounds;
        Vector3 worldScale = source.transform.lossyScale;
        float cellWidth = spriteBounds.size.x / columns;
        float cellHeight = spriteBounds.size.y / rows;

        for (int row = 0; row < rows; row += step)
        {
            for (int column = 0; column < columns; column += step)
            {
                int pixelX = Mathf.RoundToInt(spriteRect.x) + (column * size);
                int pixelY = Mathf.RoundToInt(spriteRect.y) + (row * size);
                int width = Mathf.Min(blockPixels, rectWidth - (column * size));
                int height = Mathf.Min(blockPixels, rectHeight - (row * size));

                if (width <= 0 ||
                    height <= 0)
                {
                    continue;
                }

                Rect blockRect = new Rect(pixelX, pixelY, width, height);
                Sprite blockSprite = CreateBlockSprite(texture, blockRect, sprite.pixelsPerUnit);

                float offsetX = (-0.5f + ((column + 0.5f) / columns)) * spriteBounds.size.x;

                if (source.flipX)
                {
                    offsetX = -offsetX;
                }

                float offsetY = (0.5f - ((row + 0.5f) / rows)) * spriteBounds.size.y;

                if (source.flipY)
                {
                    offsetY = -offsetY;
                }

                Vector3 localPosition = spriteBounds.center + new Vector3(offsetX, offsetY, 0f);
                Vector3 worldPosition = source.transform.TransformPoint(localPosition);

                float scaleX = cellWidth / blockSprite.bounds.size.x * Mathf.Abs(worldScale.x);
                float scaleY = cellHeight / blockSprite.bounds.size.y * Mathf.Abs(worldScale.y);

                float flipX = source.flipX ? -1f : 1f;
                float flipY = source.flipY ? -1f : 1f;

                this.CreateBlock(
                    blockSprite,
                    worldPosition,
                    new Vector3(scaleX * flipX, scaleY * flipY, 1f),
                    source.sortingOrder);
            }
        }
    }

    private void CreateBlock(
        Sprite blockSprite,
        Vector3 worldPosition,
        Vector3 scale,
        int sortingOrder)
    {
        GameObject blockObject = new GameObject("Pixel");
        blockObject.transform.SetParent(this.transform, false);
        blockObject.transform.position = worldPosition;
        blockObject.transform.localScale = scale;

        SpriteRenderer blockRenderer = blockObject.AddComponent<SpriteRenderer>();
        blockRenderer.sprite = blockSprite;
        blockRenderer.color = this.tint;
        blockRenderer.sortingOrder = sortingOrder + this.sortingOrderOffset;

        Vector2 velocity = this.startVelocity;
        velocity.x += Random.Range(-this.velocitySpread.x, this.velocitySpread.x);
        velocity.y += Random.Range(-this.velocitySpread.y, this.velocitySpread.y);

        float blockLifetime = this.lifetime *
            (1f + Random.Range(-this.lifetimeVariation, this.lifetimeVariation));

        this.blocks.Add(new PixelBlock
        {
            Renderer = blockRenderer,
            Velocity = velocity,
            Spin = Random.Range(this.spinSpeed.x, this.spinSpeed.y),
            Lifetime = Mathf.Max(0.05f, blockLifetime),
            Scale = scale,
        });
    }

    private int GetStep(int blockCount)
    {
        if (this.maxBlocksPerSprite <= 0 ||
            blockCount <= this.maxBlocksPerSprite)
        {
            return 1;
        }

        return Mathf.CeilToInt(Mathf.Sqrt(blockCount / (float)this.maxBlocksPerSprite));
    }

    private float GetLongestLifetime()
    {
        float longest = 0f;

        for (int i = 0; i < this.blocks.Count; i++)
        {
            longest = Mathf.Max(longest, this.blocks[i].Lifetime);
        }

        return longest;
    }

    private void Update()
    {
        if (!this.playing)
        {
            return;
        }

        float deltaTime = Time.deltaTime;
        bool anyAlive = false;

        for (int i = 0; i < this.blocks.Count; i++)
        {
            PixelBlock block = this.blocks[i];

            if (block.Renderer == null)
            {
                continue;
            }

            block.Age += deltaTime;

            float progress = Mathf.Clamp01(block.Age / block.Lifetime);

            if (progress >= 1f)
            {
                Destroy(block.Renderer.gameObject);
                block.Renderer = null;
                continue;
            }

            anyAlive = true;

            block.Velocity += new Vector2(0f, this.gravity * deltaTime);
            block.Velocity *= Mathf.Clamp01(1f - (this.drag * deltaTime));

            Transform blockTransform = block.Renderer.transform;
            blockTransform.position += (Vector3)(block.Velocity * deltaTime);
            blockTransform.Rotate(0f, 0f, block.Spin * deltaTime);
            blockTransform.localScale = block.Scale * this.scaleCurve.Evaluate(progress);

            Color color = this.tint;
            color.a *= this.fadeCurve.Evaluate(progress);
            block.Renderer.color = color;
        }

        if (!anyAlive)
        {
            this.playing = false;
            Destroy(this.gameObject);
        }
    }

    private sealed class PixelBlock
    {
        public SpriteRenderer Renderer { get; set; }

        public Vector2 Velocity { get; set; }

        public float Spin { get; set; }

        public float Lifetime { get; set; }

        public float Age { get; set; }

        public Vector3 Scale { get; set; }
    }
}
