using System.Reflection;
using UnityEngine;

/// <summary>
/// Builder entity for an enemy body. Shows the consumed head on a child object
/// at the down anchor position.
/// </summary>
public class BuilderEnemyEntity : BuilderEntity
{
    /// <summary>
    /// The renderer that draws the consumed head on an enemy body. It lives on
    /// a child object that is created in code.
    /// </summary>
    private SpriteRenderer headSpriteRenderer;

    private Vector3 headDownPosition;

    /// <summary>
    /// Gets the local position of the head when the body faces down.
    /// </summary>
    public Vector3 HeadDownPosition => this.headDownPosition;

    /// <inheritdoc/>
    protected override Transform SelectionOutlineSkipRoot =>
        this.headSpriteRenderer != null
            ? this.headSpriteRenderer.transform
            : null;

    /// <summary>
    /// Gets the consumed head that belongs to this enemy body.
    /// </summary>
    /// <returns>The consumed head, or null when there is none.</returns>
    public BuilderEntity GetConsumedHead()
    {
        return this.FindConsumedHead();
    }

    /// <inheritdoc/>
    protected override void InitializeFromSource(SaveableEntity source)
    {
        EnemyBody enemyBody = (EnemyBody)source;
        this.headDownPosition = enemyBody.HeadDownPosition;

        if (this.headSpriteRenderer == null)
        {
            GameObject headObject = new GameObject("HeadRenderer");
            headObject.transform.SetParent(this.transform, false);
            headObject.transform.localPosition = this.headDownPosition;

            this.headSpriteRenderer =
                headObject.AddComponent<SpriteRenderer>();

            this.headSpriteRenderer.enabled = false;
        }

        base.InitializeFromSource(source);
    }

    /// <inheritdoc/>
    protected override void OnBuilderLateUpdate()
    {
        this.UpdateHeadRenderer();
    }

    /// <inheritdoc/>
    protected override void OnWorldPresenceChanged(bool exists)
    {
        if (!exists)
        {
            if (this.headSpriteRenderer != null)
            {
                this.headSpriteRenderer.enabled = false;
            }

            return;
        }

        this.UpdateHeadRenderer();
    }

    /// <inheritdoc/>
    protected override void OnBuilderDestroy()
    {
        BuilderEntity head = this.FindConsumedHead();

        if (head != null)
        {
            Destroy(head.gameObject);
        }
    }

    /// <summary>
    /// Finds the head builder entity that this enemy body consumes.
    /// </summary>
    /// <returns>The consumed head, or null when there is none.</returns>
    private BuilderEntity FindConsumedHead()
    {
        foreach (RuntimeEditableValue editable in
                 this.RuntimeEditableFields.Values)
        {
            FieldInfo field = editable?.Field;

            if (field == null ||
                !typeof(EnemyHead).IsAssignableFrom(field.FieldType))
            {
                continue;
            }

            SaveFieldAttribute attribute =
                field.GetCustomAttribute<SaveFieldAttribute>();

            if (attribute == null ||
                attribute.ReferenceMode != ReferenceMode.Consuming)
            {
                continue;
            }

            BuilderEntity head = editable.Value as BuilderEntity;

            if (head != null)
            {
                return head;
            }
        }

        return null;
    }

    /// <summary>
    /// Draws the consumed head on the child object at the down anchor
    /// position, one sorting order above this entity's own sprite, or hides
    /// it when no head is consumed or this body is consumed itself.
    /// </summary>
    private void UpdateHeadRenderer()
    {
        if (this.headSpriteRenderer == null)
        {
            return;
        }

        if (this.ConsumedBy != null)
        {
            this.headSpriteRenderer.enabled = false;
            this.HideHeadOutline();
            this.HideSelectionOutline();
            return;
        }

        BuilderEntity head = this.FindConsumedHead();

        SpriteRenderer headSource =
            head != null
                ? head.GetComponent<SpriteRenderer>()
                : null;

        if (headSource == null ||
            headSource.sprite == null)
        {
            this.headSpriteRenderer.enabled = false;
            this.HideHeadOutline();
            return;
        }

        SpriteRenderer bodyRenderer =
            this.GetComponent<SpriteRenderer>();

        this.headSpriteRenderer.transform.localPosition =
            this.headDownPosition;

        this.headSpriteRenderer.sprite = headSource.sprite;
        this.headSpriteRenderer.color = headSource.color;

        if (bodyRenderer != null)
        {
            this.headSpriteRenderer.sortingLayerID =
                bodyRenderer.sortingLayerID;

            this.headSpriteRenderer.sortingOrder =
                bodyRenderer.sortingOrder + 1;
        }
        else
        {
            this.headSpriteRenderer.sortingLayerID =
                headSource.sortingLayerID;

            this.headSpriteRenderer.sortingOrder =
                headSource.sortingOrder;
        }

        this.headSpriteRenderer.enabled = true;
    }

    private void HideHeadOutline()
    {
        EntitySelectionOutline outline =
            this.headSpriteRenderer
                .GetComponentInChildren<EntitySelectionOutline>(true);

        if (outline != null)
        {
            outline.HideSelection();
        }
    }
}
