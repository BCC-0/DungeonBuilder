using UnityEngine;

/// <summary>
/// Creates the builder entity type that matches the source entity of a prefab.
/// </summary>
public static class BuilderEntityFactory
{
    /// <summary>
    /// Adds the matching builder entity component to an object.
    /// </summary>
    /// <param name="target">The object that receives the component.</param>
    /// <param name="prefabID">The ID of the prefab the object stands for.</param>
    /// <returns>The added builder entity.</returns>
    public static BuilderEntity AddTo(GameObject target, string prefabID)
    {
        GameObject prefab = SaveRegistry.GetPrefab(prefabID);
        SaveableEntity source = prefab != null
            ? prefab.GetComponent<SaveableEntity>()
            : null;

        if (source is EnemyBody)
        {
            return target.AddComponent<BuilderEnemyEntity>();
        }

        if (source is Wall)
        {
            return target.AddComponent<BuilderWallEntity>();
        }

        if (source is Door)
        {
            return target.AddComponent<BuilderDoorEntity>();
        }

        if (source is Chest)
        {
            return target.AddComponent<BuilderChestEntity>();
        }

        if (source is ItemObject)
        {
            return target.AddComponent<BuilderItemEntity>();
        }

        if (source is PuzzleElement)
        {
            return target.AddComponent<BuilderPuzzleElementEntity>();
        }

        return target.AddComponent<BuilderGenericEntity>();
    }
}
