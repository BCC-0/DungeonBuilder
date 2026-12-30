using UnityEngine;

/// <summary>
/// Base class for entities that a puzzle element can trigger.
/// The puzzle element holds the references, so one entity can be triggered
/// by several puzzle elements. Every entity counts its active sources and is
/// triggered while at least one source is active.
/// </summary>
public abstract class TriggerableEntity : SaveableEntity
{
    /// <summary>
    /// Sets whether the given source triggers this entity.
    /// Must be implemented by subclasses.
    /// </summary>
    /// <param name="source">The puzzle element that changed its state.</param>
    /// <param name="triggered">True when the source triggers this entity.</param>
    public abstract void SetTriggered(object source, bool triggered);
}
