using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Base class for entities that can drop consumed item objects when they die
/// or open. Extend this class and call <see cref="DropItems"/> to reuse the
/// drop list, the builder fields and the bounce animation.
/// </summary>
public abstract class DropSourceEntity : SaveableEntity
{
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

            ItemDropMotion motion =
                drop.gameObject.AddComponent<ItemDropMotion>();

            motion.Launch(direction, force);
        }
    }
}
