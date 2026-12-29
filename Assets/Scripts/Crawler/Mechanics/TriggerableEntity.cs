using UnityEngine;

/// <summary>
/// Base class for entities that a puzzle element can trigger.
/// The puzzle element holds the references, so one entity can be triggered
/// by several puzzle elements.
/// </summary>
public abstract class TriggerableEntity : SaveableEntity
{
    /// <summary>
    /// Triggers this entity.
    /// Must be implemented by subclasses.
    /// </summary>
    public abstract void Trigger();
}
