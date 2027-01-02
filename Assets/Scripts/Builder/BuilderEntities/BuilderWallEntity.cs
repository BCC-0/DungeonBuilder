using UnityEngine;

/// <summary>
/// Builder entity for a wall. Keeps the wall registered in the builder wall
/// grid and picks its overlay sprite from the neighbouring walls.
/// </summary>
public class BuilderWallEntity : BuilderEntity
{
    private SpriteRenderer wallOverlayRenderer;
    private float wallCellSize = 1f;
    private Vector2Int wallCell;
    private bool wallRegistered;
    private bool initialized;
    private bool rotateWallBase;
    private SpriteRenderer wallBaseRenderer;

    private Sprite wallCornerSprite;
    private Sprite wallInnerCornerSprite;
    private Sprite wallBaseSprite;

    /// <summary>
    /// Gets the renderer that draws the overlay sprite.
    /// </summary>
    public SpriteRenderer OverlayRenderer => this.wallOverlayRenderer;

    /// <summary>
    /// Immediately refreshes this builder wall's grid registration after its
    /// position changes. This only updates the builder wall grid.
    /// </summary>
    public override void RefreshPosition()
    {
        this.UpdateWallCell();
    }

    /// <inheritdoc/>
    protected override void InitializeFromSource(SaveableEntity source)
    {
        Wall wallSource = (Wall)source;
        this.wallCellSize = wallSource.CellSize;
        this.rotateWallBase = wallSource.RotateSpriteWithOverlay;
        this.wallCornerSprite = wallSource.CornerSprite;
        this.wallInnerCornerSprite = wallSource.InnerCornerSprite;

        if (this.wallOverlayRenderer == null)
        {
            SpriteRenderer prefabOverlay = wallSource.OverlayRenderer;

            if (prefabOverlay == null)
            {
                Debug.LogWarning(
                    $"BuilderEntity '{this.PrefabID}' has no overlay " +
                    $"renderer on its Wall.");
            }
            else
            {
                GameObject overlayObject =
                    Instantiate(
                        prefabOverlay.gameObject,
                        this.transform);

                overlayObject.name = prefabOverlay.gameObject.name;

                overlayObject.transform.localPosition =
                    prefabOverlay.transform.localPosition;

                overlayObject.transform.localRotation =
                    prefabOverlay.transform.localRotation;

                overlayObject.transform.localScale =
                    prefabOverlay.transform.localScale;

                foreach (MonoBehaviour mb in
                         overlayObject.GetComponentsInChildren<MonoBehaviour>(true))
                {
                    mb.enabled = false;
                }

                this.wallOverlayRenderer =
                    overlayObject.GetComponent<SpriteRenderer>();

                this.wallOverlayRenderer.enabled = true;
                this.wallOverlayRenderer.sprite = null;
            }
        }

        base.InitializeFromSource(source);
        this.initialized = true;
    }

    /// <inheritdoc/>
    protected override void OnBuilderEnable()
    {
        if (!this.initialized)
        {
            return;
        }

        this.UpdateWallCell();
    }

    /// <inheritdoc/>
    protected override void OnBuilderDisable()
    {
        this.UnregisterWall();
    }

    /// <inheritdoc/>
    protected override void OnBuilderLateUpdate()
    {
        this.UpdateWallCell();
    }

    /// <inheritdoc/>
    protected override void OnRuntimeEditableValueChanged(
        string fieldName,
        RuntimeEditableValue editableValue,
        object value,
        bool fitsFieldType)
    {
        this.RefreshWallSprite();
    }

    /// <inheritdoc/>
    protected override void OnWorldPresenceChanged(bool exists)
    {
        if (!exists ||
            !this.rotateWallBase ||
            this.wallBaseRenderer == null)
        {
            return;
        }

        SpriteRenderer rootRenderer = this.GetComponent<SpriteRenderer>();

        if (rootRenderer != null)
        {
            rootRenderer.enabled = false;
        }
    }

    /// <inheritdoc/>
    protected override void OnBuilderDestroy()
    {
        if (this.wallRegistered)
        {
            WallGrid.Builder.Unregister(this.wallCell, this);
            WallGrid.Builder.RefreshNeighbours(this.wallCell);
        }
    }

    /// <summary>
    /// Keeps this wall registered in the grid cell it is standing in, and
    /// updates the sprite of this wall and its neighbours when the cell changes.
    /// </summary>
    private void UpdateWallCell()
    {
        if (this.ConsumedBy != null)
        {
            this.UnregisterWall();
            return;
        }

        Vector2Int cell =
            WallGrid.ToCell(
                this.transform.position,
                this.wallCellSize);

        if (this.wallRegistered &&
            cell == this.wallCell)
        {
            return;
        }

        if (this.wallRegistered)
        {
            WallGrid.Builder.Unregister(this.wallCell, this);
            WallGrid.Builder.RefreshNeighbours(this.wallCell);
        }

        this.wallCell = cell;
        this.wallRegistered = true;

        WallGrid.Builder.Register(
            this.wallCell,
            this,
            this.RefreshWallSprite);

        this.RefreshWallSprite();

        WallGrid.Builder.RefreshNeighbours(this.wallCell);
    }

    /// <summary>
    /// Picks the overlay sprite and its rotation from the neighbouring walls
    /// and the chosen orientation.
    /// </summary>
    private void RefreshWallSprite()
    {
        WallSpriteSet spriteSet = WallSpriteSet.Instance;

        if (!this.wallRegistered ||
            spriteSet == null ||
            this.wallOverlayRenderer == null)
        {
            return;
        }

        WallOrientation orientation = this.GetWallOrientation();
        WallConnections connections = WallGrid.Builder.GetConnections(this.wallCell);
        WallCorners corners = WallGrid.Builder.GetCorners(this.wallCell);

        if (!spriteSet.TryGetOverlay(
                connections,
                corners,
                orientation,
                out Sprite sprite,
                out Quaternion rotation))
        {
            this.wallOverlayRenderer.sprite = null;
            return;
        }

        this.wallOverlayRenderer.sprite = sprite;
        this.wallOverlayRenderer.transform.localRotation = rotation;
        this.ApplyWallBaseRotation(
            spriteSet,
            orientation,
            rotation,
            connections,
            corners);
    }

    /// <summary>
    /// Rotates the base sprite together with the overlay when the wall prefab
    /// asks for it. On an outer or inner corner the matching corner sprite is
    /// used instead of the base sprite, when one is set. Inner corner sprites
    /// are used directly, without an additional 180-degree rotation. The
    /// sprite is moved to a child object the first time, so the root transform
    /// that is saved stays untouched.
    /// </summary>
    /// <param name="spriteSet">The sprites that pick the rotations.</param>
    /// <param name="orientation">The orientation chosen for this wall.</param>
    /// <param name="overlayRotation">The rotation that was chosen for the overlay.</param>
    /// <param name="connections">The sides that connect to another wall.</param>
    /// <param name="corners">The diagonals that contain a wall.</param>
    private void ApplyWallBaseRotation(
        WallSpriteSet spriteSet,
        WallOrientation orientation,
        Quaternion overlayRotation,
        WallConnections connections,
        WallCorners corners)
    {
        if (!this.rotateWallBase)
        {
            return;
        }

        SpriteRenderer rootRenderer =
            this.GetComponent<SpriteRenderer>();

        if (rootRenderer == null)
        {
            return;
        }

        if (this.wallBaseRenderer == null)
        {
            GameObject baseObject = new GameObject("WallBase");
            baseObject.transform.SetParent(this.transform, false);

            this.wallBaseRenderer =
                baseObject.AddComponent<SpriteRenderer>();

            this.wallBaseSprite = rootRenderer.sprite;
            this.wallBaseRenderer.color = rootRenderer.color;
            this.wallBaseRenderer.sortingLayerID = rootRenderer.sortingLayerID;
            this.wallBaseRenderer.sortingOrder = rootRenderer.sortingOrder;

            rootRenderer.enabled = false;
        }

        Quaternion rotation = overlayRotation;
        Sprite chosenSprite = this.wallBaseSprite;

        if (spriteSet.TryGetCornerRotation(
                connections,
                corners,
                orientation,
                out WallCornerKind kind,
                out Quaternion cornerRotation))
        {
            rotation = cornerRotation;

            if (kind == WallCornerKind.Outer &&
                this.wallCornerSprite != null)
            {
                chosenSprite = this.wallCornerSprite;
            }
            else if (kind == WallCornerKind.Inner &&
                     this.wallInnerCornerSprite != null)
            {
                chosenSprite = this.wallInnerCornerSprite;
            }
        }

        this.wallBaseRenderer.sprite = chosenSprite;

        Vector3 center =
            this.wallBaseRenderer.sprite != null
            ? this.wallBaseRenderer.sprite.bounds.center
            : Vector3.zero;

        this.wallBaseRenderer.transform.localRotation = rotation;
        this.wallBaseRenderer.transform.localPosition = center - (rotation * center);
    }

    /// <summary>
    /// Gets the orientation the player chose for this wall.
    /// </summary>
    /// <returns>The chosen orientation, or Down when none is set.</returns>
    private WallOrientation GetWallOrientation()
    {
        object value =
            this.GetRuntimeEditableValue(Wall.OrientationFieldName);

        return value is WallOrientation orientation
            ? orientation
            : WallOrientation.Down;
    }

    private void UnregisterWall()
    {
        if (!this.wallRegistered)
        {
            return;
        }

        WallGrid.Builder.Unregister(this.wallCell, this);
        WallGrid.Builder.RefreshNeighbours(this.wallCell);
        this.wallRegistered = false;
    }
}
