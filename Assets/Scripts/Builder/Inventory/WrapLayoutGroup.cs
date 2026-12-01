using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Lays children out from left to right and wraps them
/// onto a new row when they no longer fit.
/// </summary>
public class WrapLayoutGroup : LayoutGroup
{
    [SerializeField]
    private float spacing = 10f;

    [SerializeField]
    private float rowSpacing = 10f;

    [SerializeField]
    [Tooltip("The maximum amount of children on one row. Zero wraps by the width of the rect instead.")]
    private int maxPerRow;

    [SerializeField]
    [Tooltip("Stacks new rows above the first row instead of below it.")]
    private bool growUpward;

    private readonly List<float> rowHeights = new List<float>();
    private readonly List<int> childRows = new List<int>();

    private float basePositionY;
    private float lastOffset;

    /// <summary>
    /// Remembers where the group sits before it starts growing, so the bottom
    /// row can be kept in that place.
    /// </summary>
    protected override void Awake()
    {
        base.Awake();
        this.basePositionY = this.rectTransform.anchoredPosition.y;
    }

    /// <summary>
    /// Sets the layout dirty until this layout is needed.
    /// </summary>
    protected override void OnEnable()
    {
        base.OnEnable();
        this.SetWrapDirty();
    }

    /// <summary>
    /// Calculates the horizontal width.
    /// </summary>
    public override void CalculateLayoutInputHorizontal()
    {
        base.CalculateLayoutInputHorizontal();

        float width = this.rectTransform.rect.width;
        float requiredWidth = 0f;

        foreach (RectTransform child in this.rectChildren)
        {
            requiredWidth = Mathf.Max(
                requiredWidth,
                child.rect.width);
        }

        this.SetLayoutInputForAxis(
            requiredWidth + this.padding.horizontal,
            requiredWidth + this.padding.horizontal,
            -1,
            0);
    }

    /// <summary>
    /// Calculates the vertical width.
    /// </summary>
    public override void CalculateLayoutInputVertical()
    {
        float availableWidth =
            this.rectTransform.rect.width - this.padding.horizontal;

        this.CollectRows(availableWidth);

        float totalHeight = this.GetContentHeight() + this.padding.vertical;

        this.SetLayoutInputForAxis(
            totalHeight,
            totalHeight,
            -1,
            1);
    }

    /// <summary>
    /// Sets the layout horizontally.
    /// </summary>
    public override void SetLayoutHorizontal()
    {
        this.LayoutChildren();
    }

    /// <summary>
    /// Sets the layout vertically.
    /// </summary>
    public override void SetLayoutVertical()
    {
        this.LayoutChildren();
        this.KeepBottomRowInPlace();
    }

    /// <summary>
    /// Splits the children into rows and records the row of every child and
    /// the height of every row.
    /// </summary>
    /// <param name="availableWidth">The width the children have to fit in.</param>
    private void CollectRows(float availableWidth)
    {
        this.rowHeights.Clear();
        this.childRows.Clear();

        float currentRowWidth = 0f;
        float currentRowHeight = 0f;
        int column = 0;

        foreach (RectTransform child in this.rectChildren)
        {
            float childWidth = child.rect.width;
            float childHeight = child.rect.height;

            bool rowFull = this.maxPerRow > 0 && column >= this.maxPerRow;

            float nextWidth = currentRowWidth > 0f
                ? currentRowWidth + this.spacing + childWidth
                : childWidth;

            if (rowFull ||
                (currentRowWidth > 0f && nextWidth > availableWidth))
            {
                this.rowHeights.Add(currentRowHeight);

                currentRowWidth = childWidth;
                currentRowHeight = childHeight;
                column = 0;
            }
            else
            {
                currentRowWidth = nextWidth;
                currentRowHeight = Mathf.Max(
                    currentRowHeight,
                    childHeight);
            }

            this.childRows.Add(this.rowHeights.Count);
            column++;
        }

        if (this.rectChildren.Count > 0)
        {
            this.rowHeights.Add(currentRowHeight);
        }
    }

    /// <summary>
    /// Gets the height of all rows, including the space between them.
    /// </summary>
    /// <returns>The height of all rows.</returns>
    private float GetContentHeight()
    {
        float totalHeight = 0f;

        foreach (float rowHeight in this.rowHeights)
        {
            totalHeight += rowHeight;
        }

        if (this.rowHeights.Count > 1)
        {
            totalHeight += this.rowSpacing * (this.rowHeights.Count - 1);
        }

        return totalHeight;
    }

    /// <summary>
    /// Places every child on its row.
    /// </summary>
    private void LayoutChildren()
    {
        float availableWidth =
            this.rectTransform.rect.width - this.padding.horizontal;

        this.CollectRows(availableWidth);

        if (this.rectChildren.Count == 0)
        {
            return;
        }

        float rowTop = this.growUpward
            ? this.padding.top + this.GetContentHeight()
            : this.padding.top;

        int row = 0;
        float x = this.padding.left;
        float y = this.growUpward
            ? rowTop - this.rowHeights[0]
            : rowTop;

        for (int i = 0; i < this.rectChildren.Count; i++)
        {
            RectTransform child = this.rectChildren[i];

            if (this.childRows[i] != row)
            {
                rowTop += this.growUpward
                    ? -(this.rowHeights[row] + this.rowSpacing)
                    : this.rowHeights[row] + this.rowSpacing;

                row = this.childRows[i];

                x = this.padding.left;
                y = this.growUpward
                    ? rowTop - this.rowHeights[row]
                    : rowTop;
            }

            // Only the position is driven, so the size of a child stays editable
            // in the inspector instead of being overwritten by the layout.
            this.SetChildAlongAxis(
                child,
                0,
                x);

            this.SetChildAlongAxis(
                child,
                1,
                y);

            x += child.rect.width + this.spacing;
        }
    }

    /// <summary>
    /// Moves the group up by the height that the rows above the bottom row
    /// add, so the bottom row keeps its place while the group grows upward.
    /// </summary>
    private void KeepBottomRowInPlace()
    {
        RectTransform rect = this.rectTransform;

        if (!this.growUpward ||
            !Mathf.Approximately(rect.anchorMin.y, rect.anchorMax.y))
        {
            return;
        }

        // A position the layout did not write was set by the user or by another
        // script, so it becomes the new place to grow from.
        float currentY = rect.anchoredPosition.y;

        if (!Mathf.Approximately(
                currentY,
                this.basePositionY + this.lastOffset))
        {
            this.basePositionY = currentY - this.lastOffset;
        }

        float offset = 0f;

        if (this.rowHeights.Count > 0)
        {
            // The height of the group with only the bottom row is the height
            // it is authored at, so only the rows above it are cancelled.
            float bottomRowHeight =
                this.rowHeights[0] + this.padding.vertical;

            float height = this.GetContentHeight() + this.padding.vertical;

            offset = rect.pivot.y * (height - bottomRowHeight);
        }

        this.lastOffset = offset;

        this.SetAnchoredPositionY(this.basePositionY + offset);
    }

    /// <summary>
    /// Sets the vertical anchored position, unless it already has that value.
    /// </summary>
    /// <param name="y">The vertical anchored position.</param>
    private void SetAnchoredPositionY(float y)
    {
        RectTransform rect = this.rectTransform;

        if (!Mathf.Approximately(rect.anchoredPosition.y, y))
        {
            rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, y);
        }
    }

    /// <summary>
    /// Sets the layout dirty.
    /// </summary>
    private void SetWrapDirty()
    {
        if (!this.IsActive())
        {
            return;
        }

        LayoutRebuilder.MarkLayoutForRebuild(this.rectTransform);
    }
}
