using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Shows the hover popup after the cursor rested on a UI element for a while.
/// Add one to the builder scene and assign the popup prefab.
/// </summary>
public class HoverTooltipManager : MonoBehaviour
{
    [SerializeField]
    [Tooltip("The popup prefab with the HoverTooltip component on its root.")]
    private HoverTooltip tooltipPrefab;

    [SerializeField]
    [Tooltip("Optional. The popup is parented here. Defaults to this object.")]
    private Transform tooltipParent;

    [SerializeField]
    [Tooltip("Seconds the cursor has to rest on an element before the popup shows.")]
    private float hoverDelay = 0.6f;

    private HoverTooltip tooltip;
    private HoverInfoTarget hoveredTarget;
    private HoverInfoTarget tapTarget;
    private float hoverTime;
    private bool isShown;
    private string shownName = string.Empty;
    private string shownDescription = string.Empty;
    private Vector2 lastPointerPosition;

    /// <summary>
    /// Gets the hover tooltip manager of the current scene.
    /// </summary>
    public static HoverTooltipManager Instance { get; private set; }

    /// <summary>
    /// Gets a value indicating whether a finger is on the screen. Only a touch
    /// shows the popup by tapping, because a mouse already shows it by resting
    /// on the element.
    /// </summary>
    private static bool IsTouchPressing =>
        Touchscreen.current != null &&
        Touchscreen.current.primaryTouch.press.isPressed;

    /// <summary>
    /// Starts the hover delay for a UI element.
    /// </summary>
    /// <param name="target">The element the cursor entered.</param>
    /// <param name="screenPosition">The cursor position in screen pixels.</param>
    public void BeginHover(HoverInfoTarget target, Vector2 screenPosition)
    {
        if (IsTouchPressing)
        {
            // A finger cannot rest on an element, so touch screens show the
            // popup by tapping it instead.
            return;
        }

        if (target == null ||
            !target.Info.HasContent)
        {
            return;
        }

        if (this.hoveredTarget != target)
        {
            this.Hide();
        }

        this.hoveredTarget = target;
        this.lastPointerPosition = screenPosition;
        this.hoverTime = 0f;
    }

    /// <summary>
    /// Hides the popup when the cursor leaves a UI element.
    /// </summary>
    /// <param name="target">The element the cursor left.</param>
    public void EndHover(HoverInfoTarget target)
    {
        if (this.hoveredTarget != target)
        {
            return;
        }

        // A tapped element keeps its popup, because a finger has no hover to
        // leave. The next tap outside the element hides it again.
        if (target == this.tapTarget)
        {
            return;
        }

        this.hoveredTarget = null;
        this.Hide();
    }

    /// <summary>
    /// Updates the popup when the info of the hovered element changed.
    /// </summary>
    /// <param name="target">The element whose info changed.</param>
    public void Refresh(HoverInfoTarget target)
    {
        if (this.hoveredTarget != target)
        {
            return;
        }

        HoverInfo info = target.Info;

        if (!info.HasContent)
        {
            this.hoveredTarget = null;
            this.Hide();
            return;
        }

        if (this.isShown)
        {
            this.Show(info);
        }
    }

    /// <summary>
    /// Shows the popup at once for an element that was tapped, so a touch
    /// screen does not have to rest a finger on it. The popup opens beside the
    /// element and stays until the player taps outside it.
    /// </summary>
    /// <param name="target">The element that was tapped.</param>
    public void Tap(HoverInfoTarget target)
    {
        if (!IsTouchPressing ||
            target == null ||
            !target.Info.HasContent)
        {
            return;
        }

        this.tapTarget = target;
        this.hoveredTarget = target;
        this.lastPointerPosition = GetTopRightScreenPosition(target);

        this.Show(target.Info);
    }

    /// <summary>
    /// Counts the hover time and keeps the popup next to the cursor.
    /// </summary>
    private void Update()
    {
        this.UpdateTap();

        if (this.hoveredTarget == null)
        {
            if (this.isShown)
            {
                this.Hide();
            }

            return;
        }

        HoverInfo info = this.hoveredTarget.Info;

        if (!this.hoveredTarget.isActiveAndEnabled ||
            !info.HasContent)
        {
            this.EndHover(this.hoveredTarget);
            return;
        }

        if (!this.isShown)
        {
            this.hoverTime += Time.unscaledDeltaTime;

            if (this.hoverTime < this.hoverDelay)
            {
                return;
            }

            this.Show(info);
            return;
        }

        if (info.Name != this.shownName ||
            info.Description != this.shownDescription)
        {
            this.Show(info);
        }

        this.UpdatePosition();
    }

    /// <summary>
    /// Hides a tapped popup when the player taps outside its element. A tap on
    /// another element already showed that element's popup, so only taps
    /// outside the shown element hide it.
    /// </summary>
    private void UpdateTap()
    {
        HoverInfoTarget tapped = this.tapTarget;

        if (tapped == null)
        {
            return;
        }

        if (!tapped.isActiveAndEnabled)
        {
            this.Dismiss();
            return;
        }

        if (Touchscreen.current == null ||
            !Touchscreen.current.primaryTouch.press.wasPressedThisFrame)
        {
            return;
        }

        Vector2 position = Touchscreen.current.primaryTouch.position.ReadValue();

        if (!IsInside(tapped, position))
        {
            this.Dismiss();
        }
    }

    /// <summary>
    /// Checks whether a screen position lies on an element.
    /// </summary>
    /// <param name="target">The element to check.</param>
    /// <param name="screenPosition">The position in screen pixels.</param>
    /// <returns>True when the position is on the element.</returns>
    private static bool IsInside(HoverInfoTarget target, Vector2 screenPosition)
    {
        RectTransform rect = target.transform as RectTransform;

        if (rect == null)
        {
            return false;
        }

        Canvas canvas = rect.GetComponentInParent<Canvas>();

        Camera camera = canvas != null &&
                        canvas.renderMode != RenderMode.ScreenSpaceOverlay
            ? canvas.worldCamera
            : null;

        return RectTransformUtility.RectangleContainsScreenPoint(
            rect,
            screenPosition,
            camera);
    }

    /// <summary>
    /// Gets the top right corner of an element in screen pixels, so the popup
    /// opens beside the element that was tapped.
    /// </summary>
    /// <param name="target">The element to read.</param>
    /// <returns>The screen position of the element's top right corner.</returns>
    private static Vector2 GetTopRightScreenPosition(HoverInfoTarget target)
    {
        RectTransform rect = target.transform as RectTransform;
        Vector3[] corners = new Vector3[4];

        if (rect == null)
        {
            return Vector2.zero;
        }

        rect.GetWorldCorners(corners);

        Canvas canvas = rect.GetComponentInParent<Canvas>();

        Camera camera = canvas != null &&
                        canvas.renderMode != RenderMode.ScreenSpaceOverlay
            ? canvas.worldCamera
            : null;

        return RectTransformUtility.WorldToScreenPoint(camera, corners[2]);
    }

    /// <summary>
    /// Forgets the tapped element and hides the popup.
    /// </summary>
    private void Dismiss()
    {
        this.tapTarget = null;
        this.hoveredTarget = null;
        this.Hide();
    }

    /// <summary>
    /// Shows the popup with the given info.
    /// </summary>
    /// <param name="info">The info to show.</param>
    private void Show(HoverInfo info)
    {
        HoverTooltip popup = this.GetTooltip();

        if (popup == null)
        {
            return;
        }

        popup.SetVisible(true);
        popup.SetContent(info);

        this.isShown = true;
        this.shownName = info.Name;
        this.shownDescription = info.Description;

        this.UpdatePosition();
    }

    /// <summary>
    /// Hides the popup and forgets what it showed.
    /// </summary>
    private void Hide()
    {
        this.isShown = false;
        this.shownName = string.Empty;
        this.shownDescription = string.Empty;

        if (this.tooltip != null)
        {
            this.tooltip.SetVisible(false);
        }
    }

    /// <summary>
    /// Creates the popup on first use.
    /// </summary>
    /// <returns>The popup, or null when no prefab is assigned.</returns>
    private HoverTooltip GetTooltip()
    {
        if (this.tooltip != null)
        {
            return this.tooltip;
        }

        if (this.tooltipPrefab == null)
        {
            Debug.LogWarning(
                "HoverTooltipManager: No tooltip prefab is assigned.",
                this);

            return null;
        }

        Transform parent = this.tooltipParent != null
            ? this.tooltipParent
            : this.transform;

        this.tooltip = Instantiate(this.tooltipPrefab, parent);
        this.tooltip.name = this.tooltipPrefab.name;
        this.tooltip.gameObject.SetActive(false);

        return this.tooltip;
    }

    /// <summary>
    /// Places the popup next to the cursor, or keeps it beside the element that
    /// was tapped.
    /// </summary>
    private void UpdatePosition()
    {
        if (this.tooltip == null)
        {
            return;
        }

        if (this.tapTarget == null &&
            Mouse.current != null)
        {
            this.lastPointerPosition = Mouse.current.position.ReadValue();
        }

        this.tooltip.SetScreenPosition(this.lastPointerPosition);
    }

    private void Awake()
    {
        Instance = this;
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }

        if (this.tooltip != null)
        {
            Destroy(this.tooltip.gameObject);
        }
    }
}
