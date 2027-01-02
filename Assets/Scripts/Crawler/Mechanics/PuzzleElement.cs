using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Base class for puzzle elements that trigger other entities.
/// </summary>
public abstract class PuzzleElement : SaveableEntity
{
    /// <summary>
    /// The name under which the triggered objects list is stored in the builder
    /// entity.
    /// </summary>
    public const string TriggeredObjectsFieldName = nameof(triggeredObjects);

    [SaveField(
        referenceMode: ReferenceMode.Shared,
        minReferences: 0,
        maxReferences: -1,
        displayName: "triggered objects",
        description: "The entities this element triggers. An empty list does nothing.")]
    [SerializeField]
    private List<TriggerableEntity> triggeredObjects = new List<TriggerableEntity>();

    /// <summary>
    /// Checks whether this element triggers the given object.
    /// </summary>
    /// <param name="target">The object to check.</param>
    /// <returns>True when the target is in the triggered objects list.</returns>
    public bool Triggers(TriggerableEntity target)
    {
        return target != null && this.triggeredObjects.Contains(target);
    }

    /// <summary>
    /// Sets whether this element triggers its triggered objects.
    /// </summary>
    /// <param name="triggered">True when the element is on.</param>
    protected void SetTriggered(bool triggered)
    {
        foreach (TriggerableEntity target in this.triggeredObjects)
        {
            if (target != null)
            {
                target.SetTriggered(this, triggered);
            }
        }
    }
}
