using System.Collections;

/// <summary>
/// Builder entity for puzzle elements that trigger other entities.
/// </summary>
public class BuilderPuzzleElementEntity : BuilderEntity
{
    /// <summary>
    /// Checks whether this builder entity is a puzzle element that triggers the
    /// given entity.
    /// </summary>
    /// <param name="target">The entity to check.</param>
    /// <returns>True when this builder entity triggers the target.</returns>
    public bool Triggers(SaveableEntity target)
    {
        if (target == null)
        {
            return false;
        }

        object value =
            this.GetRuntimeEditableValue(
                PuzzleElement.TriggeredObjectsFieldName);

        return value is IList targets &&
               targets.Contains(target);
    }
}
