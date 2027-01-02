using UnityEngine;

/// <summary>
/// Builder entity for a door. Shows the preview sprite that matches the chosen
/// orientation and key setting.
/// </summary>
public class BuilderDoorEntity : BuilderEntity
{
    private Door doorSource;

    /// <inheritdoc/>
    protected override void InitializeFromSource(SaveableEntity source)
    {
        this.doorSource = (Door)source;
        base.InitializeFromSource(source);
    }

    /// <inheritdoc/>
    protected override void OnInitialized()
    {
        this.RefreshDoorVisual();
    }

    /// <inheritdoc/>
    protected override void OnRuntimeEditableValueChanged(
        string fieldName,
        RuntimeEditableValue editableValue,
        object value,
        bool fitsFieldType)
    {
        this.RefreshDoorVisual();
    }

    /// <inheritdoc/>
    protected override void OnAfterRead()
    {
        this.RefreshDoorVisual();
    }

    /// <summary>
    /// Gets the orientation the player chose for this door.
    /// </summary>
    /// <returns>The chosen orientation, or Up when none is set.</returns>
    private WallOrientation GetDoorOrientation()
    {
        object value =
            this.GetRuntimeEditableValue(Door.OrientationFieldName);

        return value is WallOrientation orientation
            ? orientation
            : WallOrientation.Up;
    }

    /// <summary>
    /// Updates the door preview for the chosen orientation and key setting.
    /// </summary>
    private void RefreshDoorVisual()
    {
        if (this.doorSource == null)
        {
            return;
        }

        SpriteRenderer renderer = this.GetComponent<SpriteRenderer>();

        if (renderer == null)
        {
            return;
        }

        bool requiresKey = true;

        object keyValue =
            this.GetRuntimeEditableValue(
                UnlockableEntity.RequiresKeyFieldName);

        if (keyValue is bool needsKey)
        {
            requiresKey = needsKey;
        }

        Sprite sprite =
            this.doorSource.GetPreviewSprite(
                this.GetDoorOrientation(),
                requiresKey);

        if (sprite != null)
        {
            renderer.sprite = sprite;
        }
    }
}
