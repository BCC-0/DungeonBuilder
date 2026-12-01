using UnityEngine;

/// <summary>
/// Darkens the world around the player while a status effect limits how far
/// the player can see.
/// </summary>
public class BlindnessOverlay : MonoBehaviour
{
    [SerializeField]
    [Tooltip("How wide the fade is, as a fraction of the visible radius.")]
    private float fadeFraction = 0.5f;

    private Camera worldCamera;
    private CrawlerPlayerData player;
    private Canvas canvas;
    private VisionMask mask;
    private float centerOffset;

    /// <summary>
    /// Creates the overlay as the first child of the canvas, so it is drawn
    /// over the world but under the rest of the interface.
    /// </summary>
    /// <param name="worldCamera">The camera that looks at the world.</param>
    /// <param name="player">The player whose view is limited.</param>
    /// <param name="canvas">The canvas to add the overlay to.</param>
    /// <param name="centerOffset">How far above the player the circle is centred.</param>
    /// <returns>The created overlay.</returns>
    public static BlindnessOverlay Create(
        Camera worldCamera,
        CrawlerPlayerData player,
        Canvas canvas,
        float centerOffset)
    {
        GameObject overlayObject = new GameObject(
            "BlindnessOverlay",
            typeof(RectTransform));

        overlayObject.transform.SetParent(canvas.transform, false);
        overlayObject.transform.SetAsFirstSibling();

        RectTransform overlayRect =
            (RectTransform)overlayObject.transform;

        overlayRect.anchorMin = new Vector2(0.5f, 0.5f);
        overlayRect.anchorMax = new Vector2(0.5f, 0.5f);
        overlayRect.pivot = new Vector2(0.5f, 0.5f);
        overlayRect.sizeDelta = Vector2.zero;

        BlindnessOverlay overlay =
            overlayObject.AddComponent<BlindnessOverlay>();

        overlay.worldCamera = worldCamera;
        overlay.player = player;
        overlay.canvas = canvas;
        overlay.centerOffset = centerOffset;

        overlay.mask = overlayObject.AddComponent<VisionMask>();
        overlay.mask.color = Color.black;
        overlay.mask.raycastTarget = false;
        overlay.mask.enabled = false;

        return overlay;
    }

    /// <summary>
    /// Destroys the overlay.
    /// </summary>
    public void Destroy()
    {
        Object.Destroy(this.gameObject);
    }

    private void Update()
    {
        if (this.mask == null ||
            this.player == null ||
            this.canvas == null)
        {
            return;
        }

        float radius = this.GetVisibleRadius();

        if (radius <= 0f)
        {
            this.mask.enabled = false;
            return;
        }

        Camera projectionCamera = this.GetProjectionCamera();

        if (projectionCamera == null)
        {
            this.mask.enabled = false;
            return;
        }

        Vector3 playerPosition = this.player.transform.position +
            (Vector3.up * this.centerOffset);

        Vector2 centerScreen = projectionCamera.WorldToScreenPoint(
            playerPosition);

        Vector2 edgeScreen = projectionCamera.WorldToScreenPoint(
            playerPosition + (Vector3.right * radius));

        RectTransform canvasRect = (RectTransform)this.canvas.transform;

        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                canvasRect,
                centerScreen,
                projectionCamera,
                out Vector2 localCenter))
        {
            this.mask.enabled = false;
            return;
        }

        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            canvasRect,
            edgeScreen,
            projectionCamera,
            out Vector2 localEdge);

        ((RectTransform)this.transform).localPosition = localCenter;

        float visibleRadius = Vector2.Distance(localCenter, localEdge);
        float fadeRadius =
            visibleRadius * (1f + Mathf.Max(0f, this.fadeFraction));

        float coverageRadius = this.GetCoverageRadius(
            canvasRect,
            localCenter,
            fadeRadius);

        this.mask.enabled = true;
        this.mask.SetRadii(visibleRadius, fadeRadius, coverageRadius);
    }

    /// <summary>
    /// Gets the camera that the canvas is drawn with, so screen points and
    /// canvas points line up.
    /// </summary>
    /// <returns>The camera to project with.</returns>
    private Camera GetProjectionCamera()
    {
        if (this.canvas.renderMode != RenderMode.ScreenSpaceOverlay &&
            this.canvas.worldCamera != null)
        {
            return this.canvas.worldCamera;
        }

        return this.worldCamera;
    }

    /// <summary>
    /// Gets the radius the player can see, in world units. Zero means nothing
    /// limits the view, or the player does not need the overlay.
    /// </summary>
    /// <returns>The visible radius in world units.</returns>
    private float GetVisibleRadius()
    {
        if (this.player.StatusEffects == null ||
            this.player.CurrentHealth <= 0 ||
            this.player.IsInventoryOpen)
        {
            return 0f;
        }

        return this.player.StatusEffects.VisionRadius;
    }

    /// <summary>
    /// Gets the radius that reaches the farthest corner of the canvas, so the
    /// black covers the whole screen.
    /// </summary>
    /// <param name="canvasRect">The rect of the canvas.</param>
    /// <param name="localCenter">Where the visible circle is on the canvas.</param>
    /// <param name="fadeRadius">The radius where the black is solid.</param>
    /// <returns>The radius to cover the canvas.</returns>
    private float GetCoverageRadius(
        RectTransform canvasRect,
        Vector2 localCenter,
        float fadeRadius)
    {
        Rect rect = canvasRect.rect;

        Vector2 toCorner = new Vector2(
            Mathf.Abs(localCenter.x - rect.center.x) + (rect.width * 0.5f),
            Mathf.Abs(localCenter.y - rect.center.y) + (rect.height * 0.5f));

        return Mathf.Max(fadeRadius, toCorner.magnitude) + 1f;
    }
}
