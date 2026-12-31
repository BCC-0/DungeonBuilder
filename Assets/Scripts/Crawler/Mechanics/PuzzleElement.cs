using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Base class for puzzle elements that trigger other entities.
/// </summary>
public abstract class PuzzleElement : SaveableEntity
{
    [SaveField(
        referenceMode: ReferenceMode.Shared,
        minReferences: 0,
        maxReferences: -1,
        displayName: "triggered objects",
        description: "The entities this element triggers. An empty list does nothing.")]
    [SerializeField]
    private List<TriggerableEntity> triggeredObjects = new List<TriggerableEntity>();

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
