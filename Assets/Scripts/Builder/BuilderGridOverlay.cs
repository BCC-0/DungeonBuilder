using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Draws the builder grid over the camera view. Each cell is outlined with a
/// line that is one pixel wide at the game pixel scale. The middle lines at
/// x = 0 and y = 0 use their own colour.
/// </summary>
public class BuilderGridOverlay : MonoBehaviour
{
    /// <summary>
    /// The number of pixels in one grid cell.
    /// </summary>
    public const float PixelsPerCell = 16f;

    private const string GridSortingLayer = "UI";
    private const int GridSortingOrder = 0;
    private const int AxisSortingOrder = 1;

    private readonly List<SpriteRenderer> linePool = new List<SpriteRenderer>();

    private Camera cam;
    private Color gridColor;
    private Color axisColor;

    private Texture2D lineTexture;
    private Sprite lineSprite;

    /// <summary>
    /// Creates the line sprite and fills the view with the grid.
    /// </summary>
    /// <param name="camera">The camera that looks at the builder view.</param>
    /// <param name="gridColor">The colour of the cell lines.</param>
    /// <param name="axisColor">The colour of the middle lines at x = 0 and y = 0.</param>
    public void Initialize(Camera camera, Color gridColor, Color axisColor)
    {
        this.cam = camera;
        this.gridColor = gridColor;
        this.axisColor = axisColor;

        this.lineSprite = this.CreateLineSprite(out this.lineTexture);

        this.Refresh();
    }

    private void LateUpdate()
    {
        if (this.cam == null)
        {
            this.cam = Camera.main;
        }

        this.Refresh();
    }

    private void OnDestroy()
    {
        Destroy(this.lineSprite);
        Destroy(this.lineTexture);
    }

    /// <summary>
    /// Places the grid lines over the part of the map that the camera shows.
    /// </summary>
    private void Refresh()
    {
        if (this.cam == null || this.lineSprite == null)
        {
            return;
        }

        Vector3 corner = this.cam.ViewportToWorldPoint(new Vector3(0f, 0f, 0f));
        Vector3 opposite = this.cam.ViewportToWorldPoint(new Vector3(1f, 1f, 0f));

        int minX = Mathf.FloorToInt(Mathf.Min(corner.x, opposite.x));
        int minY = Mathf.FloorToInt(Mathf.Min(corner.y, opposite.y));
        int maxX = Mathf.CeilToInt(Mathf.Max(corner.x, opposite.x));
        int maxY = Mathf.CeilToInt(Mathf.Max(corner.y, opposite.y));

        float width = maxX - minX;
        float height = maxY - minY;
        float centerX = (minX + maxX) * 0.5f;
        float centerY = (minY + maxY) * 0.5f;

        int usedLines = 0;

        for (int x = minX; x <= maxX; x++)
        {
            SpriteRenderer renderer = this.GetLineRenderer(usedLines++);

            renderer.transform.position = new Vector3(
                x - 0.5f,
                centerY,
                0f);
            renderer.transform.localScale = new Vector3(
                1f,
                height * PixelsPerCell,
                1f);
            this.SetLineStyle(renderer, x == 0);
        }

        for (int y = minY; y <= maxY; y++)
        {
            SpriteRenderer renderer = this.GetLineRenderer(usedLines++);

            renderer.transform.position = new Vector3(
                centerX - 0.5f,
                y,
                0f);
            renderer.transform.localScale = new Vector3(
                (width + 1f) * PixelsPerCell,
                1f,
                1f);
            this.SetLineStyle(renderer, y == 0);
        }

        for (int i = usedLines; i < this.linePool.Count; i++)
        {
            this.linePool[i].enabled = false;
        }
    }

    private void SetLineStyle(SpriteRenderer renderer, bool isAxis)
    {
        renderer.color = isAxis ? this.axisColor : this.gridColor;
        renderer.sortingOrder = isAxis ? AxisSortingOrder : GridSortingOrder;
    }

    private SpriteRenderer GetLineRenderer(int index)
    {
        while (this.linePool.Count <= index)
        {
            GameObject child = new GameObject("GridLine");
            child.transform.SetParent(this.transform, false);

            SpriteRenderer renderer = child.AddComponent<SpriteRenderer>();
            renderer.sprite = this.lineSprite;
            renderer.sortingLayerName = GridSortingLayer;

            this.linePool.Add(renderer);
        }

        SpriteRenderer lineRenderer = this.linePool[index];
        lineRenderer.enabled = true;

        return lineRenderer;
    }

    /// <summary>
    /// Makes a sprite of one pixel for the grid lines.
    /// </summary>
    private Sprite CreateLineSprite(out Texture2D texture)
    {
        texture = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        texture.filterMode = FilterMode.Point;
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.SetPixel(0, 0, Color.white);
        texture.Apply();

        return Sprite.Create(
            texture,
            new Rect(0f, 0f, 1f, 1f),
            new Vector2(0.5f, 0.5f),
            PixelsPerCell,
            0u,
            SpriteMeshType.FullRect);
    }
}
