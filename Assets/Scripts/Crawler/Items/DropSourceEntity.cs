/// <summary>
/// Base class for entities that can drop item objects when they die.
/// It turns on the drop fields of <see cref="SaveableEntity"/>.
/// </summary>
public abstract class DropSourceEntity : SaveableEntity
{
    /// <inheritdoc/>
    protected override bool CanHaveDrops => true;
}
