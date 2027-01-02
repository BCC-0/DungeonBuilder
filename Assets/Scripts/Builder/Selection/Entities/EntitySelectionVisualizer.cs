using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.EventSystems.EventTrigger;

/// <summary>
/// Applies outline visuals to the currently selected entities.
/// </summary>
public class EntitySelectionVisualizer : MonoBehaviour
{
    private readonly List<SaveableEntity> highlightedEntities = new List<SaveableEntity>();

    /// <summary>
    /// Clears existing outlines and re-applies them based on the current
    /// contents of <see cref="MapEditorManager.SelectedEntities"/>.
    /// </summary>
    /// <summary>
    /// Clears existing outlines and re-applies them based on the current
    /// reference or entity selection.
    /// </summary>
    public void Refresh()
    {
        this.Clear();

        foreach (SaveableEntity entity in MapEditorManager.Instance.SelectedEntities)
        {
            if (entity == null ||
                !entity.gameObject.activeInHierarchy)
            {
                continue;
            }

            // Preserve existing highlighting for consumed references.
            // For other references, highlight the entity currently being focused.
            SaveableEntity visualizedEntity =
                entity.ConsumedBy != null
                    ? this.GetConsumerInWorld(entity)
                        : entity.GetWorldRepresentative();

            if (visualizedEntity == null ||
                this.highlightedEntities.Contains(visualizedEntity))
            {
                continue;
            }

            this.SetEntityOutline(visualizedEntity, true);
            this.highlightedEntities.Add(visualizedEntity);

            if (visualizedEntity is BuilderEnemyEntity enemyEntity)
            {
                BuilderEntity head = enemyEntity.GetConsumedHead();

                if (head != null)
                {
                    this.SetHeadOutline(enemyEntity, head, true);
                }
            }
        }
    }

    /// <summary>
    /// Clears all current outlines without applying new ones.
    /// </summary>
    public void Clear()
    {
        foreach (SaveableEntity entity in this.highlightedEntities)
        {
            if (entity == null)
            {
                continue;
            }

            this.SetEntityOutline(entity, false);

            if (entity is BuilderEnemyEntity body)
            {
                this.HideHeadOutlines(body);
            }
        }

        this.highlightedEntities.Clear();
    }

    /// <summary>
    /// Enables or disables the outline on a single entity.
    /// </summary>
    /// <param name="entity">The entity to outline.</param>
    /// <param name="enabled">Whether the outline should be visible.</param>
    private void SetEntityOutline(SaveableEntity entity, bool enabled)
    {
        EntitySelectionOutline outline = this.FindOwnOutline(entity);
        if (outline != null)
        {
            if (enabled)
            {
                outline.ShowSelection();
                return;
            }

            outline.HideSelection();
        }
    }

    /// <summary>
    /// Finds the entity's own outline, ignoring any outline that was
    /// re-parented under the body's HeadRenderer.
    /// </summary>
    /// <param name="entity">The entity to find the outline for.</param>
    /// <returns>The entity's own outline, or null when there is none.</returns>
    private EntitySelectionOutline FindOwnOutline(SaveableEntity entity)
    {
        foreach (EntitySelectionOutline candidate in
                 entity.GetComponentsInChildren<EntitySelectionOutline>(true))
        {
            if (candidate.transform.parent != null &&
                candidate.transform.parent.name == "HeadRenderer")
            {
                continue;
            }

            return candidate;
        }

        return null;
    }

    /// <summary>
    /// Enables or disables the selection outline on a consumed head. A copy of
    /// the current head's outline is parented to the body's HeadRenderer, so it
    /// follows the head and always shows the silhouette of the current head.
    /// </summary>
    /// <param name="body">The enemy body displaying the head.</param>
    /// <param name="head">The consumed head.</param>
    /// <param name="enabled">Whether the outline should be visible.</param>
    private void SetHeadOutline(BuilderEnemyEntity body, BuilderEntity head, bool enabled)
    {
        Transform headRenderer = body.transform.Find("HeadRenderer");

        if (headRenderer == null)
        {
            return;
        }

        foreach (EntitySelectionOutline old in
                 headRenderer.GetComponentsInChildren<EntitySelectionOutline>(true))
        {
            old.HideSelection();
            Destroy(old.gameObject);
        }

        if (!enabled)
        {
            return;
        }

        EntitySelectionOutline source =
            head.GetComponentInChildren<EntitySelectionOutline>(true);

        if (source == null)
        {
            return;
        }

        GameObject copy = Instantiate(source.gameObject, headRenderer, false);
        copy.transform.localPosition = Vector3.zero;
        copy.SetActive(true);

        EntitySelectionOutline outline = copy.GetComponent<EntitySelectionOutline>();

        if (outline != null)
        {
            outline.ShowSelection();
        }
    }

    private SaveableEntity GetConsumerInWorld(SaveableEntity entity)
    {
        SaveableEntity current = entity;
        int safety = 32;

        while (current.ConsumedBy != null && safety-- > 0)
        {
            current = current.ConsumedBy;
        }

        SaveableEntity representative = current.GetWorldRepresentative();

        return representative != null ? representative : current;
    }

    private void HideHeadOutlines(BuilderEnemyEntity body)
    {
        Transform headRenderer = body.transform.Find("HeadRenderer");

        if (headRenderer == null)
        {
            return;
        }

        foreach (EntitySelectionOutline outline in
                 headRenderer.GetComponentsInChildren<EntitySelectionOutline>(true))
        {
            outline.HideSelection();
        }
    }
}