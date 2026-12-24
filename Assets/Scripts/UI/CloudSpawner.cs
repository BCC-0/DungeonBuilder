using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Spawns cloud images on a canvas parent and moves them right to left one
/// pixel at a time. A cloud pixel that sits over the dark colour of the
/// background image gets darker, so the dark part follows the line in the
/// background as the cloud moves.
/// </summary>
public class CloudSpawner : MonoBehaviour
{
    private const float LightningOnTime = 0.06f;
    private const float LightningOffTime = 0.04f;

    private readonly List<Cloud> clouds = new List<Cloud>();
    private readonly List<Sprite> usableSprites = new List<Sprite>();

    [Header("Clouds")]
    [SerializeField]
    [Tooltip("Sprites a cloud can use. Enable Read/Write in the import settings of every cloud sprite.")]
    private Sprite[] cloudSprites;

    [SerializeField]
    [Tooltip("Background UI Image that has the line. Enable Read/Write in its import settings. The script takes its pixel grid from this image.")]
    private Image backgroundImage;

    [SerializeField]
    [Tooltip("Sky colour on the light side of the line.")]
    private Color lightSideColor = new Color(0.35f, 0.78f, 0.72f, 1f);

    [SerializeField]
    [Tooltip("Sky colour on the dark side of the line. Cloud pixels over this colour get darker.")]
    private Color darkSideColor = new Color(0.36f, 0.31f, 0.78f, 1f);

    [SerializeField]
    [Tooltip("Colour multiplied into the cloud pixels on the dark side. Lower values make a darker shadow.")]
    private Color shadowTint = new Color(0.55f, 0.55f, 0.65f, 1f);

    [Header("Movement")]
    [SerializeField]
    [Tooltip("Cloud speed in pixels per second, using the pixel size of the background.")]
    private float pixelsPerSecond = 10f;

    [SerializeField]
    [Tooltip("Shortest wait in seconds between two clouds.")]
    private float minSpawnDelay = 3f;

    [SerializeField]
    [Tooltip("Longest wait in seconds between two clouds.")]
    private float maxSpawnDelay = 8f;

    [SerializeField]
    [Range(0f, 1f)]
    [Tooltip("Chance per pixel a cloud moves to also go one pixel up or down. 0 turns bobbing off.")]
    private float bobChance = 0.01f;

    [SerializeField]
    [Range(0f, 1f)]
    [Tooltip("Lowest cloud position as a fraction of this object's height. 0 is the bottom.")]
    private float minHeight = 0.45f;

    [SerializeField]
    [Range(0f, 1f)]
    [Tooltip("Highest cloud position as a fraction of this object's height. 1 is the top.")]
    private float maxHeight = 0.85f;

    [Header("Easter Eggs")]
    [SerializeField]
    [Tooltip("Optional. Background image that flashes during lightning. Leave empty to flash the background image.")]
    private Image lightningBackgroundImage;

    [SerializeField]
    [Range(0f, 1f)]
    [Tooltip("Strength of the white flash over the background during lightning.")]
    private float lightningFlashAlpha = 0.3f;

    [SerializeField]
    [Tooltip("Seconds the lightning flash and bolt last.")]
    private float lightningDuration = 0.35f;

    [SerializeField]
    [Tooltip("Seconds a clicked cloud takes to fade away.")]
    private float fadeDuration = 0.5f;

    private Color32 lightSide;
    private Color32 darkSide;
    private Color32[] backgroundPixels;
    private RectTransform backgroundRectTransform;
    private RectTransform parentRectTransform;
    private Rect backgroundRect;
    private Rect backgroundSpriteRect;
    private Vector2 backgroundBottomLeft;
    private int backgroundTextureWidth;
    private int backgroundTextureHeight;
    private float pixelSize;
    private float nextSpawnTime;
    private bool ready;
    private Image flashImage;

    /// <summary>
    /// What a cloud is doing right now.
    /// </summary>
    private enum CloudState
    {
        /// <summary>
        /// The cloud floats from right to left.
        /// </summary>
        Floating,

        /// <summary>
        /// The cloud flashes and makes a lightning bolt.
        /// </summary>
        Lightning,

        /// <summary>
        /// The cloud fades out and then goes away.
        /// </summary>
        Fading,
    }

    private static Color32[] ReadSpritePixels(Sprite sprite, int width, int height)
    {
        Color32[] texturePixels = sprite.texture.GetPixels32();
        Color32[] result = new Color32[width * height];
        int textureWidth = sprite.texture.width;
        int offsetX = Mathf.RoundToInt(sprite.textureRect.x);
        int offsetY = Mathf.RoundToInt(sprite.textureRect.y);

        for (int y = 0; y < height; y++)
        {
            int sourceRow = ((offsetY + y) * textureWidth) + offsetX;
            int targetRow = y * width;

            for (int x = 0; x < width; x++)
            {
                result[targetRow + x] = texturePixels[sourceRow + x];
            }
        }

        return result;
    }

    private static Color32 Multiply(Color32 source, Color tint)
    {
        return new Color32(
            (byte)Mathf.RoundToInt(source.r * tint.r),
            (byte)Mathf.RoundToInt(source.g * tint.g),
            (byte)Mathf.RoundToInt(source.b * tint.b),
            source.a);
    }

    private static int DistanceSquared(Color32 first, Color32 second)
    {
        int red = first.r - second.r;
        int green = first.g - second.g;
        int blue = first.b - second.b;

        return (red * red) + (green * green) + (blue * blue);
    }

    private static Color32[] CreateFlashPixels(Color32[] source)
    {
        Color32[] result = new Color32[source.Length];

        for (int i = 0; i < source.Length; i++)
        {
            result[i] = new Color32(255, 255, 255, source[i].a);
        }

        return result;
    }

    private void Start()
    {
        this.parentRectTransform = this.transform as RectTransform;

        if (this.parentRectTransform == null)
        {
            Debug.LogWarning("CloudSpawner: Add CloudSpawner to a UI object with a RectTransform.", this);
            return;
        }

        if (this.cloudSprites != null)
        {
            for (int i = 0; i < this.cloudSprites.Length; i++)
            {
                Sprite sprite = this.cloudSprites[i];

                if (sprite == null ||
                    sprite.texture == null)
                {
                    continue;
                }

                if (!sprite.texture.isReadable)
                {
                    Debug.LogWarning(
                        $"CloudSpawner: Enable Read/Write in the import settings of cloud sprite '{sprite.name}'.",
                        this);

                    continue;
                }

                this.usableSprites.Add(sprite);
            }
        }

        if (this.usableSprites.Count == 0)
        {
            Debug.LogWarning("CloudSpawner: No readable cloud sprites are assigned.", this);
            return;
        }

        if (!this.TryReadBackground())
        {
            return;
        }

        this.CreateFlashOverlay();
        this.lightSide = this.lightSideColor;
        this.darkSide = this.darkSideColor;
        this.ready = true;
        this.nextSpawnTime = 0f;
    }

    private void Update()
    {
        if (!this.ready)
        {
            return;
        }

        float deltaTime = Time.deltaTime;
        this.nextSpawnTime -= deltaTime;

        if (this.nextSpawnTime <= 0f)
        {
            this.SpawnCloud();
            this.nextSpawnTime = Random.Range(this.minSpawnDelay, this.maxSpawnDelay);
        }

        this.MoveClouds(deltaTime);
    }

    private bool TryReadBackground()
    {
        if (this.backgroundImage == null ||
            this.backgroundImage.sprite == null)
        {
            Debug.LogWarning("CloudSpawner: No background image is assigned.", this);
            return false;
        }

        Texture2D texture = this.backgroundImage.sprite.texture;

        if (texture == null ||
            !texture.isReadable)
        {
            Debug.LogWarning(
                "CloudSpawner: Enable Read/Write in the import settings of the background sprite.",
                this);

            return false;
        }

        Rect spriteRect = this.backgroundImage.sprite.textureRect;
        Rect rect = this.backgroundImage.rectTransform.rect;

        if (spriteRect.width <= 0f ||
            rect.width <= 0f)
        {
            Debug.LogWarning("CloudSpawner: The background image has no size.", this);
            return false;
        }

        this.backgroundRectTransform = this.backgroundImage.rectTransform;
        this.backgroundRect = rect;
        this.backgroundSpriteRect = spriteRect;
        this.backgroundPixels = texture.GetPixels32();
        this.backgroundTextureWidth = texture.width;
        this.backgroundTextureHeight = texture.height;

        // One background art pixel is this many canvas units wide.
        this.pixelSize = rect.width / spriteRect.width;

        Vector3 bottomLeftWorld = this.backgroundRectTransform.TransformPoint(
            new Vector3(rect.xMin, rect.yMin, 0f));
        this.backgroundBottomLeft = this.parentRectTransform.InverseTransformPoint(bottomLeftWorld);

        return true;
    }

    private void SpawnCloud()
    {
        Sprite sprite = this.usableSprites[Random.Range(0, this.usableSprites.Count)];
        Rect textureRect = sprite.textureRect;
        int width = Mathf.RoundToInt(textureRect.width);
        int height = Mathf.RoundToInt(textureRect.height);

        if (width <= 0 ||
            height <= 0)
        {
            return;
        }

        Rect parentRect = this.parentRectTransform.rect;
        int rightColumn = Mathf.CeilToInt(
            (parentRect.xMax - this.backgroundBottomLeft.x) / this.pixelSize);
        int column = rightColumn - width;

        float lowY = parentRect.yMin + (parentRect.height * this.minHeight);
        float highY = parentRect.yMin + (parentRect.height * this.maxHeight);
        float spawnY = Random.Range(lowY, highY);
        int row = Mathf.RoundToInt(
            (spawnY - this.backgroundBottomLeft.y) / this.pixelSize);

        GameObject cloudObject = new GameObject("Cloud", typeof(RectTransform));
        RectTransform rect = (RectTransform)cloudObject.transform;
        rect.SetParent(this.parentRectTransform, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.zero;
        rect.pivot = Vector2.zero;
        rect.sizeDelta = new Vector2(width * this.pixelSize, height * this.pixelSize);

        Image image = cloudObject.AddComponent<Image>();
        image.raycastTarget = true;
        image.alphaHitTestMinimumThreshold = 0.5f;
        image.preserveAspect = false;
        image.type = Image.Type.Simple;

        Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
        texture.filterMode = FilterMode.Point;
        texture.wrapMode = TextureWrapMode.Clamp;

        Sprite cloudSprite = Sprite.Create(
            texture,
            new Rect(0f, 0f, width, height),
            new Vector2(0.5f, 0.5f),
            16f);
        image.sprite = cloudSprite;

        Color32[] source = ReadSpritePixels(sprite, width, height);

        Cloud cloud = new Cloud
        {
            Rect = rect,
            Image = image,
            Texture = texture,
            Sprite = cloudSprite,
            Source = source,
            FlashPixels = CreateFlashPixels(source),
            Pixels = new Color32[width * height],
            Width = width,
            Height = height,
            Column = column,
            Row = row,
            Distance = 0f,
        };

        CloudClickTarget clickTarget = cloudObject.AddComponent<CloudClickTarget>();
        clickTarget.Initialize(eventData => this.HandleCloudClick(cloud, eventData));

        this.clouds.Add(cloud);
        rect.anchoredPosition = this.GetCloudPosition(cloud);
        this.UpdateCloudShadow(cloud);
    }

    private void MoveClouds(float deltaTime)
    {
        for (int i = this.clouds.Count - 1; i >= 0; i--)
        {
            Cloud cloud = this.clouds[i];

            if (cloud.State == CloudState.Lightning)
            {
                this.UpdateLightning(cloud, deltaTime);
                continue;
            }

            if (cloud.State == CloudState.Fading)
            {
                this.UpdateFade(cloud, deltaTime);

                if (cloud.EffectTime <= 0f)
                {
                    this.clouds.RemoveAt(i);
                    Destroy(cloud.Rect.gameObject);
                    Destroy(cloud.Sprite);
                    Destroy(cloud.Texture);
                }

                continue;
            }

            cloud.Distance += this.pixelsPerSecond * deltaTime;

            int steps = Mathf.FloorToInt(cloud.Distance);

            if (steps <= 0)
            {
                continue;
            }

            cloud.Distance -= steps;
            cloud.Column -= steps;

            for (int step = 0; step < steps; step++)
            {
                if (Random.value < this.bobChance)
                {
                    if (cloud.BobDirection == 0)
                    {
                        cloud.BobDirection = Random.value < 0.5f ? 1 : -1;
                    }

                    cloud.Row += cloud.BobDirection;
                }
            }

            if (this.IsOffScreen(cloud))
            {
                this.clouds.RemoveAt(i);
                Destroy(cloud.Rect.gameObject);
                Destroy(cloud.Sprite);
                Destroy(cloud.Texture);
                continue;
            }

            cloud.Rect.anchoredPosition = this.GetCloudPosition(cloud);
            this.UpdateCloudShadow(cloud);
        }
    }

    private bool IsOffScreen(Cloud cloud)
    {
        float rightEdge = this.backgroundBottomLeft.x +
            ((cloud.Column + cloud.Width) * this.pixelSize);

        return rightEdge <= this.parentRectTransform.rect.xMin;
    }

    private Vector2 GetCloudPosition(Cloud cloud)
    {
        Rect parentRect = this.parentRectTransform.rect;
        float x = this.backgroundBottomLeft.x + (cloud.Column * this.pixelSize);
        float y = this.backgroundBottomLeft.y + (cloud.Row * this.pixelSize);

        return new Vector2(x - parentRect.xMin, y - parentRect.yMin);
    }

    private void UpdateCloudShadow(Cloud cloud)
    {
        RectTransform cloudRect = cloud.Rect;
        Vector3 origin = this.backgroundRectTransform.InverseTransformPoint(
            cloudRect.TransformPoint(Vector3.zero));
        Vector3 stepX = this.backgroundRectTransform.InverseTransformVector(
            cloudRect.TransformVector(new Vector3(this.pixelSize, 0f, 0f)));
        Vector3 stepY = this.backgroundRectTransform.InverseTransformVector(
            cloudRect.TransformVector(new Vector3(0f, this.pixelSize, 0f)));

        for (int y = 0; y < cloud.Height; y++)
        {
            for (int x = 0; x < cloud.Width; x++)
            {
                int index = (y * cloud.Width) + x;
                Color32 source = cloud.Source[index];

                if (source.a == 0)
                {
                    cloud.Pixels[index] = source;
                    continue;
                }

                float sampleX = origin.x +
                    ((x + 0.5f) * stepX.x) +
                    ((y + 0.5f) * stepY.x);
                float sampleY = origin.y +
                    ((x + 0.5f) * stepX.y) +
                    ((y + 0.5f) * stepY.y);
                float u = (sampleX - this.backgroundRect.xMin) / this.backgroundRect.width;
                float v = (sampleY - this.backgroundRect.yMin) / this.backgroundRect.height;

                cloud.Pixels[index] = this.IsDarkSide(u, v)
                    ? Multiply(source, this.shadowTint)
                    : source;
            }
        }

        cloud.Texture.SetPixels32(cloud.Pixels);
        cloud.Texture.Apply(false);
    }

    private bool IsDarkSide(float u, float v)
    {
        if (u < 0f || u >= 1f ||
            v < 0f || v >= 1f)
        {
            return false;
        }

        int textureX = Mathf.FloorToInt(
            this.backgroundSpriteRect.x + (u * this.backgroundSpriteRect.width));
        int textureY = Mathf.FloorToInt(
            this.backgroundSpriteRect.y + (v * this.backgroundSpriteRect.height));

        if (textureX < 0 || textureX >= this.backgroundTextureWidth ||
            textureY < 0 || textureY >= this.backgroundTextureHeight)
        {
            return false;
        }

        Color32 pixel = this.backgroundPixels[
            (textureY * this.backgroundTextureWidth) + textureX];

        return DistanceSquared(pixel, this.darkSide) <
            DistanceSquared(pixel, this.lightSide);
    }

    private void HandleCloudClick(Cloud cloud, PointerEventData eventData)
    {
        if (cloud.State != CloudState.Floating)
        {
            return;
        }

        cloud.Image.raycastTarget = false;

        if (this.IsPointerOnDarkSide(eventData))
        {
            this.StartLightning(cloud);
        }
        else
        {
            this.StartFade(cloud);
        }
    }

    private bool IsPointerOnDarkSide(PointerEventData eventData)
    {
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
            this.backgroundRectTransform,
            eventData.position,
            eventData.pressEventCamera,
            out Vector2 localPoint))
        {
            return false;
        }

        float u = (localPoint.x - this.backgroundRect.xMin) / this.backgroundRect.width;
        float v = (localPoint.y - this.backgroundRect.yMin) / this.backgroundRect.height;

        return this.IsDarkSide(u, v);
    }

    private void StartFade(Cloud cloud)
    {
        cloud.State = CloudState.Fading;
        cloud.EffectTime = Mathf.Max(this.fadeDuration, 0.0001f);
    }

    private void StartLightning(Cloud cloud)
    {
        cloud.State = CloudState.Lightning;
        cloud.EffectTime = Mathf.Max(this.lightningDuration, 0.0001f);
        cloud.FlashTimer = 0f;
        cloud.FlashOn = false;
    }

    private void UpdateLightning(Cloud cloud, float deltaTime)
    {
        cloud.EffectTime -= deltaTime;
        cloud.FlashTimer -= deltaTime;

        if (cloud.EffectTime <= 0f)
        {
            this.SetCloudFlash(cloud, false);
            this.DestroyBolt(cloud);
            this.SetBackgroundFlash(false);
            cloud.State = CloudState.Floating;
            cloud.Image.raycastTarget = true;
            return;
        }

        if (cloud.FlashTimer > 0f)
        {
            return;
        }

        cloud.FlashOn = !cloud.FlashOn;
        cloud.FlashTimer = cloud.FlashOn ? LightningOnTime : LightningOffTime;

        if (cloud.FlashOn)
        {
            this.CreateBolt(cloud);
        }
        else
        {
            this.DestroyBolt(cloud);
        }

        this.SetCloudFlash(cloud, cloud.FlashOn);
        this.SetBackgroundFlash(cloud.FlashOn);
    }

    private void UpdateFade(Cloud cloud, float deltaTime)
    {
        cloud.EffectTime -= deltaTime;
        float duration = Mathf.Max(this.fadeDuration, 0.0001f);
        float alpha = Mathf.Clamp01(cloud.EffectTime / duration);
        cloud.Image.color = new Color(1f, 1f, 1f, alpha);
    }

    private void SetCloudFlash(Cloud cloud, bool flash)
    {
        cloud.Texture.SetPixels32(flash ? cloud.FlashPixels : cloud.Pixels);
        cloud.Texture.Apply(false);
    }

    private void SetBackgroundFlash(bool flash)
    {
        if (this.flashImage == null)
        {
            return;
        }

        this.flashImage.color = new Color(1f, 1f, 1f, flash ? this.lightningFlashAlpha : 0f);
    }

    private void CreateFlashOverlay()
    {
        Image target = this.lightningBackgroundImage != null
            ? this.lightningBackgroundImage
            : this.backgroundImage;

        GameObject flashObject = new GameObject("Lightning Flash", typeof(RectTransform));
        RectTransform rect = (RectTransform)flashObject.transform;
        rect.SetParent(target.rectTransform, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        this.flashImage = flashObject.AddComponent<Image>();
        this.flashImage.raycastTarget = false;
        this.flashImage.color = new Color(1f, 1f, 1f, 0f);
    }

    private void CreateBolt(Cloud cloud)
    {
        this.DestroyBolt(cloud);

        Rect parentRect = this.parentRectTransform.rect;
        int startColumn = cloud.Column + (cloud.Width / 2);
        int startRow = cloud.Row + (cloud.Height / 2);
        int endRow = Mathf.FloorToInt(
            (this.GetScreenBottom() - this.backgroundBottomLeft.y) / this.pixelSize);
        int height = startRow - endRow;

        if (height <= 1)
        {
            return;
        }

        int endColumn = startColumn + Random.Range(-6, 7);
        List<Vector2Int> points = new List<Vector2Int>();
        int x = startColumn;

        for (int row = startRow; row >= endRow; row--)
        {
            points.Add(new Vector2Int(x, row));

            if (row == endRow)
            {
                break;
            }

            float progress = (float)(startRow - row) / height;
            int targetX = Mathf.RoundToInt(Mathf.Lerp(startColumn, endColumn, progress));
            x += Random.Range(-1, 2);

            if (Random.value < 0.2f)
            {
                x += Random.Range(-1, 2);
            }

            if (x < targetX)
            {
                x++;
            }
            else if (x > targetX)
            {
                x--;
            }
        }

        int branchCount = Random.Range(1, 3);

        for (int branch = 0; branch < branchCount; branch++)
        {
            int startIndex = Random.Range(height / 4, (height * 3) / 4);
            Vector2Int point = points[startIndex];
            int branchLength = Mathf.Min(
                Random.Range(height / 5, height / 2),
                point.y - endRow);

            if (branchLength <= 0)
            {
                continue;
            }

            int direction = Random.value < 0.5f ? -1 : 1;
            int branchX = point.x;

            for (int step = 0; step < branchLength; step++)
            {
                branchX += direction * Random.Range(0, 2);
                points.Add(new Vector2Int(branchX, point.y - step));
            }
        }

        int minX = points[0].x;
        int maxX = points[0].x;
        int minY = points[0].y;
        int maxY = points[0].y;

        for (int i = 1; i < points.Count; i++)
        {
            minX = Mathf.Min(minX, points[i].x);
            maxX = Mathf.Max(maxX, points[i].x);
            minY = Mathf.Min(minY, points[i].y);
            maxY = Mathf.Max(maxY, points[i].y);
        }

        int width = (maxX - minX) + 3;
        int boltHeight = (maxY - minY) + 3;
        Color32[] pixels = new Color32[width * boltHeight];
        Color32 white = new Color32(255, 255, 255, 255);

        for (int i = 0; i < points.Count; i++)
        {
            int pixelX = points[i].x - minX + 1;
            int pixelY = points[i].y - minY + 1;
            pixels[(pixelY * width) + pixelX] = white;
        }

        Texture2D texture = new Texture2D(width, boltHeight, TextureFormat.RGBA32, false);
        texture.filterMode = FilterMode.Point;
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.SetPixels32(pixels);
        texture.Apply(false);

        Sprite sprite = Sprite.Create(
            texture,
            new Rect(0f, 0f, width, boltHeight),
            new Vector2(0.5f, 0.5f),
            16f);

        GameObject boltObject = new GameObject("Lightning", typeof(RectTransform));
        RectTransform rect = (RectTransform)boltObject.transform;
        rect.SetParent(this.parentRectTransform, false);
        rect.SetSiblingIndex(cloud.Rect.GetSiblingIndex());
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.zero;
        rect.pivot = Vector2.zero;
        rect.sizeDelta = new Vector2(width * this.pixelSize, boltHeight * this.pixelSize);
        rect.anchoredPosition = new Vector2(
            (this.backgroundBottomLeft.x + ((minX - 1) * this.pixelSize)) - parentRect.xMin,
            (this.backgroundBottomLeft.y + ((minY - 1) * this.pixelSize)) - parentRect.yMin);

        Image image = boltObject.AddComponent<Image>();
        image.sprite = sprite;
        image.raycastTarget = false;
        image.preserveAspect = false;
        image.type = Image.Type.Simple;

        cloud.BoltObject = boltObject;
        cloud.BoltSprite = sprite;
        cloud.BoltTexture = texture;
    }

    private float GetScreenBottom()
    {
        Canvas canvas = this.GetComponentInParent<Canvas>();
        RectTransform canvasRect = canvas != null
            ? canvas.rootCanvas.transform as RectTransform
            : null;

        if (canvasRect == null)
        {
            return this.parentRectTransform.rect.yMin;
        }

        Vector3 bottomWorld = canvasRect.TransformPoint(
            new Vector3(canvasRect.rect.xMin, canvasRect.rect.yMin, 0f));

        return this.parentRectTransform.InverseTransformPoint(bottomWorld).y;
    }

    private void DestroyBolt(Cloud cloud)
    {
        if (cloud.BoltObject != null)
        {
            Destroy(cloud.BoltObject);
            cloud.BoltObject = null;
        }

        if (cloud.BoltSprite != null)
        {
            Destroy(cloud.BoltSprite);
            cloud.BoltSprite = null;
        }

        if (cloud.BoltTexture != null)
        {
            Destroy(cloud.BoltTexture);
            cloud.BoltTexture = null;
        }
    }

    private sealed class Cloud
    {
        public RectTransform Rect { get; set; }

        public Image Image { get; set; }

        public Texture2D Texture { get; set; }

        public Sprite Sprite { get; set; }

        public Color32[] Source { get; set; }

        public Color32[] FlashPixels { get; set; }

        public Color32[] Pixels { get; set; }

        public int Width { get; set; }

        public int Height { get; set; }

        public int Column { get; set; }

        public int Row { get; set; }

        public int BobDirection { get; set; }

        public float Distance { get; set; }

        public CloudState State { get; set; }

        public float EffectTime { get; set; }

        public float FlashTimer { get; set; }

        public bool FlashOn { get; set; }

        public GameObject BoltObject { get; set; }

        public Sprite BoltSprite { get; set; }

        public Texture2D BoltTexture { get; set; }
    }
}
