using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Releases the consumed item drops of an entity and makes each one bounce to
/// a new landing position. Entities that can have drops call this through
/// <see cref="SaveableEntity.DropItems"/>.
/// </summary>
public static class ItemDropSpawner
{
    /// <summary>
    /// The radius of the circle probe that checks if a tile center is clear.
    /// </summary>
    private const float TileProbeRadius = 0.3f;

    /// <summary>
    /// Releases the consumed item drops of an entity, moves them to that entity
    /// and makes each one bounce to a new landing position.
    /// </summary>
    /// <param name="source">The entity that drops the items.</param>
    /// <param name="drops">The drops of the entity.</param>
    /// <param name="bounceForceMin">The minimum bounce force of a drop.</param>
    /// <param name="bounceForceMax">The maximum bounce force of a drop.</param>
    /// <param name="angleMin">The minimum angle of a drop direction, in degrees.</param>
    /// <param name="angleMax">The maximum angle of a drop direction, in degrees.</param>
    public static void DropItems(
        SaveableEntity source,
        List<ItemObject> drops,
        float bounceForceMin,
        float bounceForceMax,
        float angleMin,
        float angleMax)
    {
        if (source == null || drops == null)
        {
            return;
        }

        SaveableTilemap tilemap = Object.FindAnyObjectByType<SaveableTilemap>();

        foreach (ItemObject drop in drops)
        {
            if (drop == null)
            {
                continue;
            }

            drop.ReleaseConsumedBy(source);

            drop.transform.position = new Vector3(
                source.transform.position.x,
                source.transform.position.y,
                drop.transform.position.z);
            Physics2D.SyncTransforms();

            float angle = UnityEngine.Random.Range(
                Mathf.Min(angleMin, angleMax),
                Mathf.Max(angleMin, angleMax));
            float force = UnityEngine.Random.Range(
                Mathf.Min(bounceForceMin, bounceForceMax),
                Mathf.Max(bounceForceMin, bounceForceMax));

            Vector2 direction =
                Quaternion.Euler(0f, 0f, angle) * Vector2.right;
            Vector2 startPosition = new Vector2(
                source.transform.position.x,
                source.transform.position.y);
            Vector2 landingPosition =
                ItemDropMotion.CalculateLandingPosition(
                    startPosition,
                    direction,
                    force);
            landingPosition = StopAtFirstBlocker(
                startPosition,
                landingPosition,
                source.transform,
                drop,
                out bool pathBlocked);

            bool hasTilemap = tilemap != null &&
                tilemap.IsLoaded &&
                tilemap.Tilemap != null;
            bool landingValid = hasTilemap &&
                !pathBlocked &&
                IsOnTile(
                    tilemap,
                    landingPosition + GetDropColliderOffset(drop)) &&
                !IsBlockedAt(
                    landingPosition,
                    source.transform,
                    drop);

            if (!landingValid)
            {
                if (hasTilemap &&
                    FindNearestFreeTileCenter(
                        tilemap,
                        startPosition,
                        source.transform,
                        drop,
                        true,
                        out Vector2 freeTileCenter))
                {
                    landingPosition = freeTileCenter;
                }
                else if (hasTilemap &&
                    FindNearestFreeTileCenter(
                        tilemap,
                        startPosition,
                        source.transform,
                        drop,
                        false,
                        out Vector2 nearFreeTileCenter))
                {
                    landingPosition = nearFreeTileCenter;
                }
                else
                {
                    continue;
                }
            }

            ItemDropMotion motion =
                drop.gameObject.AddComponent<ItemDropMotion>();

            motion.Launch(direction, force, landingPosition);
        }
    }

    /// <summary>
    /// Gets the offset from the drop's root position to the center of its
    /// collider.
    /// </summary>
    /// <param name="drop">The item being dropped.</param>
    /// <returns>The offset from the drop root to its collider center.</returns>
    private static Vector2 GetDropColliderOffset(ItemObject drop)
    {
        Collider2D dropCollider =
            drop.GetComponentInChildren<Collider2D>(true);

        if (dropCollider == null)
        {
            return Vector2.zero;
        }

        return (Vector2)dropCollider.bounds.center -
            new Vector2(
                drop.transform.position.x,
                drop.transform.position.y);
    }

    /// <summary>
    /// Finds the nearest tile that has no solid collider on it. When a clear
    /// path is required, the tile must also be reachable in a straight line
    /// without touching a solid collider. The returned position places the
    /// drop so that its collider center is on the tile center.
    /// </summary>
    /// <param name="tilemap">The tilemap that holds the tiles.</param>
    /// <param name="worldPosition">The position to search from.</param>
    /// <param name="source">The entity that dropped the item.</param>
    /// <param name="drop">The item being dropped.</param>
    /// <param name="requireClearPath">True to skip tiles whose path from the position hits a solid collider.</param>
    /// <param name="tileCenter">The drop root position that puts the collider center on the nearest free tile.</param>
    /// <returns>True when a matching free tile exists; otherwise false.</returns>
    private static bool FindNearestFreeTileCenter(
        SaveableTilemap tilemap,
        Vector2 worldPosition,
        Transform source,
        ItemObject drop,
        bool requireClearPath,
        out Vector2 tileCenter)
    {
        tileCenter = default(Vector2);
        bool found = false;
        float bestDistance = float.PositiveInfinity;
        Vector2 colliderOffset = GetDropColliderOffset(drop);

        foreach (Vector2 center in tilemap.GetTileCenters())
        {
            if (IsTileCenterBlocked(center, source, drop))
            {
                continue;
            }

            Vector2 candidate = center - colliderOffset;

            if (requireClearPath)
            {
                StopAtFirstBlocker(
                    worldPosition,
                    candidate,
                    source,
                    drop,
                    out bool blocked);

                if (blocked)
                {
                    continue;
                }
            }

            float distance = (candidate - worldPosition).sqrMagnitude;

            if (distance < bestDistance)
            {
                bestDistance = distance;
                tileCenter = candidate;
                found = true;
            }
        }

        return found;
    }

    /// <summary>
    /// Checks whether the center of a tile is clear of solid colliders, using a
    /// small circle probe that does not depend on the drop's own collider size.
    /// </summary>
    /// <param name="tileCenter">The tile center to check.</param>
    /// <param name="source">The entity that dropped the item.</param>
    /// <param name="drop">The item being dropped.</param>
    /// <returns>True when a solid collider is at the tile center; otherwise false.</returns>
    private static bool IsTileCenterBlocked(
        Vector2 tileCenter,
        Transform source,
        ItemObject drop)
    {
        Collider2D[] overlaps = Physics2D.OverlapCircleAll(
            tileCenter,
            TileProbeRadius);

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
    /// Stops the bounce before the first solid collider in the path.
    /// Uses the drop's own collider size, ignores triggers, and ignores the
    /// source entity and the drop itself.
    /// </summary>
    /// <param name="startPosition">The position where the bounce starts.</param>
    /// <param name="landingPosition">The calculated landing position.</param>
    /// <param name="source">The entity that dropped the item.</param>
    /// <param name="drop">The item being dropped.</param>
    /// <param name="blocked">True when a blocker was found in the path; otherwise false.</param>
    /// <returns>The landing position before the first blocker, or the original landing position when the path is clear.</returns>
    private static Vector2 StopAtFirstBlocker(
        Vector2 startPosition,
        Vector2 landingPosition,
        Transform source,
        ItemObject drop,
        out bool blocked)
    {
        blocked = false;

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

        blocked = true;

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
    /// Triggers, colliders on rigidbodies (moving entities), the source entity
    /// and the drop itself are ignored.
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
            blocker.attachedRigidbody != null ||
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
