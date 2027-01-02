using UnityEngine;

/// <summary>
/// Builder entity for a chest. Shows the preview sprite that matches the key
/// setting and the puzzle elements that trigger this chest.
/// </summary>
public class BuilderChestEntity : BuilderEntity
{
    private Chest chestSource;

    /// <inheritdoc/>
    protected override void InitializeFromSource(SaveableEntity source)
    {
        this.chestSource = (Chest)source;
        base.InitializeFromSource(source);
    }

    /// <inheritdoc/>
    protected override void OnInitialized()
    {
        this.RefreshChestVisual();
    }

    /// <inheritdoc/>
    protected override void OnBuilderLateUpdate()
    {
        this.RefreshChestVisual();
    }

    /// <summary>
    /// Updates the chest preview for the key setting and the puzzle elements
    /// that trigger this chest.
    /// </summary>
    private void RefreshChestVisual()
    {
        if (this.chestSource == null)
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

        bool wired =
            !requiresKey &&
            this.IsTriggeredByPuzzleElement();

        Sprite sprite =
            this.chestSource.GetPreviewSprite(
                requiresKey,
                wired);

        if (sprite != null &&
            renderer.sprite != sprite)
        {
            renderer.sprite = sprite;
        }
    }

    /// <summary>
    /// Finds out whether any puzzle element in the builder triggers this chest.
    /// </summary>
    /// <returns>True when a puzzle element triggers this chest.</returns>
    private bool IsTriggeredByPuzzleElement()
    {
        foreach (BuilderEntity entity in BuilderRegistry.GetAll())
        {
            if (entity is BuilderPuzzleElementEntity puzzleElement &&
                puzzleElement.Triggers(this))
            {
                return true;
            }
        }

        return false;
    }
}
