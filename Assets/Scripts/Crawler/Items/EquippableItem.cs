using UnityEngine;

/// <summary>
/// Base class for items that can be equipped by the player, such as weapons and tools.
/// Contains shared logic for cooldowns and animations.
/// </summary>
public abstract class EquippableItem : Item
{
    [Header("Equippable Item Settings")]
    [SerializeField]
    [RuntimeEditable(min: 1f, max: 3f, priority: 5, displayName: "Attack speed", description: "The amount of attacks this item can make per second.")]
    private float attackSpeed = 2f;

    [Header("Directional Animations")]
    [SerializeField]
    private AnimationClip useUp;
    [SerializeField]
    private AnimationClip useDown;
    [SerializeField]
    private AnimationClip useLeft;
    [SerializeField]
    private AnimationClip useRight;

    private GameObject spawnedInstance;

    /// <summary>
    /// Gets the amount of attacks this item can make per second.
    /// </summary>
    public float AttackSpeed => this.attackSpeed;

    /// <summary>
    /// Gets the currently spawned instance of this equippable item.
    /// </summary>
    public GameObject SpawnedInstance => this.spawnedInstance;

    /// <summary>
    /// Equips and instantiates the item prefab under the specified parent placeholder.
    /// </summary>
    /// <param name="weaponPlaceholder">The transform to instantiate the item under.</param>
    public virtual void Equip(Transform weaponPlaceholder)
    {
        if (this.Prefab != null && weaponPlaceholder != null)
        {
            if (this.spawnedInstance != null)
            {
                Destroy(this.spawnedInstance);
            }

            this.spawnedInstance = Instantiate(this.Prefab, weaponPlaceholder);
            this.spawnedInstance.transform.localPosition = Vector3.zero;
            this.spawnedInstance.transform.localRotation = Quaternion.identity;
        }
    }

    /// <summary>
    /// Unequips and destroys the spawned item instance.
    /// </summary>
    public virtual void Unequip()
    {
        if (this.spawnedInstance != null)
        {
            Object.Destroy(this.spawnedInstance);
            this.spawnedInstance = null;
        }
    }

    /// <summary>
    /// Returns the correct animation clip for the given direction.
    /// </summary>
    /// <param name="direction">The direction of the clip we want.</param>
    /// <returns>The corresponding animation clip.</returns>
    public AnimationClip GetAnimation(Vector2 direction)
    {
        if (Mathf.Abs(direction.x) > Mathf.Abs(direction.y))
        {
            return direction.x > 0 ? this.useRight : this.useLeft;
        }

        return direction.y > 0 ? this.useUp : this.useDown;
    }

    /// <summary>
    /// Called when the player tries to use the item.
    /// Handles cooldown logic automatically and calls the derived PerformAction.
    /// </summary>
    /// <param name="playerHandler">The player handler to use the item.</param>
    /// <param name="playerData">The player data to use the item.</param>
    public override void Use(CrawlerPlayerHandler playerHandler, CrawlerPlayerData playerData)
    {
        if (!this.CanUse(playerData))
        {
            return;
        }

        Vector2 direction = playerHandler.LastFacingDirection;
        AnimationClip clip = this.GetAnimation(direction);
        float interval = this.GetAttackInterval(playerData);

        playerHandler.PlayUseAnimation(clip, interval);
        playerHandler.PausePlayerMovement(interval);
        playerData.SetLastUseTime(Time.time);
        this.PerformAction(direction, playerHandler);
    }

    /// <summary>
    /// Determines whether the item can currently be used.
    /// Default implementation checks cooldown.
    /// </summary>
    /// <param name="playerData">The player to use the item.</param>
    /// <returns>Whether the item can be used.</returns>
    public bool CanUse(CrawlerPlayerData playerData)
    {
        float lastUse = playerData.LastUseTime + this.GetAttackInterval(playerData);
        return Time.time >= lastUse;
    }

    /// <summary>
    /// Initializes an item that can be used.
    /// </summary>
    public abstract void Initialize();

    /// <summary>
    /// Performs the item action.
    /// Must be implemented by subclasses.
    /// </summary>
    protected abstract void PerformAction();

    /// <summary>
    /// Performs the item action using the player's facing direction.
    /// </summary>
    /// <param name="direction">The direction to attack in.</param>
    /// <param name="playerHandler">The playerhandler that attacks.</param>
    protected virtual void PerformAction(Vector2 direction, CrawlerPlayerHandler playerHandler)
    {
        this.PerformAction();
    }

    /// <summary>
    /// Gets the time between two uses of this item, including the attack speed
    /// status effects of the player.
    /// </summary>
    /// <param name="playerData">The player that uses the item.</param>
    /// <returns>The time between two uses in seconds.</returns>
    private float GetAttackInterval(CrawlerPlayerData playerData)
    {
        float interval = 1f / Mathf.Max(0.1f, this.attackSpeed);
        return interval * playerData.StatusEffects.AttackSpeedMultiplier;
    }
}