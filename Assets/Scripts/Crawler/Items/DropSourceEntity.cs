using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Base class for entities that can drop consumed item objects when they die
/// or open. Extend this class and call <see cref="DropItems"/> to reuse the
/// drop list, the builder fields and the bounce animation.
/// </summary>
public abstract class DropSourceEntity : SaveableEntity
{
    /// <summary>
    /// The name of the field that stores the drops of this entity.
    /// </summary>
    public const string DeathDropsFieldName = nameof(deathDrops);

    [Header("Drops")]
    [SaveField(
        referenceMode: ReferenceMode.Consuming,
        minReferences: 0,
        maxReferences: -1,
        priority: 8,
        displayName: "drops",
        description: "Items this entity drops when it dies or opens. Can be empty.")]
    [SerializeField]
    private List<ItemObject> deathDrops = new List<ItemObject>();

    [SerializeField]
    [Tooltip("Minimum bounce force of a dropped item. Higher values bounce higher and travel further.")]
    private float dropBounceForceMin = 3f;

    [SerializeField]
    [Tooltip("Maximum bounce force of a dropped item. Higher values bounce higher and travel further.")]
    private float dropBounceForceMax = 5f;

    [SerializeField]
    [Tooltip("Minimum angle of a drop direction, in degrees. 0 points right and 90 points up.")]
    private float dropAngleMin = 0f;

    [SerializeField]
    [Tooltip("Maximum angle of a drop direction, in degrees. 0 points right and 90 points up.")]
    private float dropAngleMax = 360f;

    /// <summary>
    /// Releases the consumed item drops of this entity, moves them to this
    /// entity and makes each one bounce to a new landing position.
    /// </summary>
    protected void DropItems()
    {
        if (this.deathDrops == null)
        {
            return;
        }

        SaveableTilemap tilemap = FindAnyObjectByType<SaveableTilemap>();

        foreach (ItemObject drop in this.deathDrops)
        {
            if (drop == null)
            {
                continue;
            }

            drop.ReleaseConsumedBy(this);

            drop.transform.position = new Vector3(
                this.transform.position.x,
                this.transform.position.y,
                drop.transform.position.z);

            float angle = UnityEngine.Random.Range(
                Mathf.Min(this.dropAngleMin, this.dropAngleMax),
                Mathf.Max(this.dropAngleMin, this.dropAngleMax));
            float force = UnityEngine.Random.Range(
                Mathf.Min(this.dropBounceForceMin, this.dropBounceForceMax),
                Mathf.Max(this.dropBounceForceMin, this.dropBounceForceMax));

            Vector2 direction =
                Quaternion.Euler(0f, 0f, angle) * Vector2.right;
            Vector2 startPosition = new Vector2(
                this.transform.position.x,
                this.transform.position.y);
            Vector2 landingPosition =
                ItemDropMotion.CalculateLandingPosition(
                    startPosition,
                    direction,
                    force);
            landingPosition = StopAtFirstBlocker(
                startPosition,
                landingPosition,
                this.transform,
                drop);
            bool landingBlocked = IsBlockedAt(
                landingPosition,
                this.transform,
                drop);

            if (tilemap != null &&
                tilemap.IsLoaded &&
                tilemap.Tilemap != null &&
                (landingBlocked ||
                 !IsOnTile(tilemap, landingPosition)) &&
                tilemap.TryGetNearestTileCenter(
                    startPosition,
                    out Vector2 nearestTileCenter))
            {
                Vector2 clampedFallback = StopAtFirstBlocker(
                    startPosition,
                    nearestTileCenter,
                    this.transform,
                    drop);

                landingPosition =
                    IsOnTile(tilemap, clampedFallback) &&
                    !IsBlockedAt(
                        clampedFallback,
                        this.transform,
                        drop)
                    ? clampedFallback
                    : nearestTileCenter;
            }

            ItemDropMotion motion =
                drop.gameObject.AddComponent<ItemDropMotion>();

            motion.Launch(direction, force, landingPosition);
        }
    }

    /// <summary>
    /// Stops the bounce before the first solid collider in the path.
    /// Uses the drop's own collider size, ignores triggers, and ignores the
    /// source entity and the drop itself.
    /// </summary>
    /// <param name="startPosition">The position where the bounce starts.</param>
    /// <param name="landingPosition">The calculated landing position.</param>
    /// <param name="source">The entity that dropped the item.</param>
    /// <param name="drop">The item being dropped.</param>
    /// <returns>The landing position before the first blocker, or the original landing position when the path is clear.</returns>
    private static Vector2 StopAtFirstBlocker(
        Vector2 startPosition,
        Vector2 landingPosition,
        Transform source,
        ItemObject drop)
    {
        Collider2D dropCollider =
            drop.GetComponentInChildren<Collider2D>(true);
        Vector2 colliderOffset = Vector2.zero;
        float radius = 0f;

        if (dropCollider != null)
        {
            Bounds bounds = dropCollider.bounds;
            colliderOffset =
                (Vector2)bounds.center - startPosition;
            radius = Mathf.Min(bounds.extents.x, bounds.extents.y);
        }

        Vector2 pathStart = startPosition + colliderOffset;
        Vector2 pathEnd = landingPosition + colliderOffset;
        Vector2 delta = pathEnd - pathStart;
        float distance = delta.magnitude;

        if (distance <= 0f)
        {
            return landingPosition;
        }

        Vector2 pathDirection = delta / distance;
        RaycastHit2D[] hits = radius > 0f
            ? Physics2D.CircleCastAll(
                pathStart,
                radius,
                pathDirection,
                distance)
            : Physics2D.LinecastAll(pathStart, pathEnd);
        float nearestDistance = float.PositiveInfinity;

        foreach (RaycastHit2D hit in hits)
        {
            if (IsIgnoredBlocker(
                hit.collider,
                source,
                drop.transform))
            {
                continue;
            }

            if (hit.distance < nearestDistance)
            {
                nearestDistance = hit.distance;
            }
        }

        if (float.IsPositiveInfinity(nearestDistance))
        {
            return landingPosition;
        }

        return pathStart +
            (pathDirection * nearestDistance) -
            colliderOffset;
    }

    /// <summary>
    /// Checks whether the drop's collider overlaps a solid collider at a position.
    /// </summary>
    /// <param name="landingPosition">The position to check.</param>
    /// <param name="source">The entity that dropped the item.</param>
    /// <param name="drop">The item being dropped.</param>
    /// <returns>True when the drop overlaps a solid collider; otherwise false.</returns>
    private static bool IsBlockedAt(
        Vector2 landingPosition,
        Transform source,
        ItemObject drop)
    {
        Collider2D dropCollider =
            drop.GetComponentInChildren<Collider2D>(true);

        if (dropCollider == null)
        {
            return false;
        }

        Bounds bounds = dropCollider.bounds;
        Vector2 startPosition = new Vector2(
            drop.transform.position.x,
            drop.transform.position.y);
        Vector2 colliderOffset =
            (Vector2)bounds.center - startPosition;
        float radius = Mathf.Min(
            bounds.extents.x,
            bounds.extents.y);

        if (radius <= 0f)
        {
            return false;
        }

        Collider2D[] overlaps = Physics2D.OverlapCircleAll(
            landingPosition + colliderOffset,
            radius);

        foreach (Collider2D overlap in overlaps)
        {
            if (!IsIgnoredBlocker(
                overlap,
                source,
                drop.transform))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Checks whether a collider must be ignored by the drop blocker checks.
    /// Triggers, the source entity and the drop itself are ignored.
    /// </summary>
    /// <param name="blocker">The collider to check.</param>
    /// <param name="source">The entity that dropped the item.</param>
    /// <param name="drop">The transform of the item being dropped.</param>
    /// <returns>True when the collider must be ignored; otherwise false.</returns>
    private static bool IsIgnoredBlocker(
        Collider2D blocker,
        Transform source,
        Transform drop)
    {
        return blocker == null ||
            blocker.isTrigger ||
            blocker.transform == source ||
            blocker.transform.IsChildOf(source) ||
            blocker.transform == drop ||
            blocker.transform.IsChildOf(drop);
    }

    /// <summary>
    /// Checks whether a world position is on a tile.
    /// </summary>
    /// <param name="tilemap">The tilemap to check.</param>
    /// <param name="worldPosition">The world position to check.</param>
    /// <returns>True if the position is on a tile; otherwise false.</returns>
    private static bool IsOnTile(
        SaveableTilemap tilemap,
        Vector2 worldPosition)
    {
        Vector3Int cell = tilemap.Tilemap.WorldToCell(
            new Vector3(worldPosition.x, worldPosition.y, 0f));

        return tilemap.GetTileData(new Vector2Int(cell.x, cell.y)) != null;
    }
}
