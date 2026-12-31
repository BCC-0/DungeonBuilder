using UnityEngine;

/// <summary>
/// The base class for weapon items.
/// Weapons are equippable items that deal damage and can attack enemies.
/// </summary>
public abstract class Weapon : EquippableItem
{
    [Header("Weapon Stats")]
    [SerializeField]
    [RuntimeEditable(min: 1f, max: 3f, priority: 5, displayName: "Attack speed", description: "The amount of attacks this item can make per second.")]
    private float attackSpeed = 2f;

    [SerializeField]
    [RuntimeEditable(min: 1, 100, priority: 10, displayName: "Damage", description: "The damage this weapon deals.")]
    private float baseDamage = 20f;

    [SerializeField]
    [RuntimeEditable(min: 1f, max: 10f, priority: 20, displayName: "Knockback", description: "The knockback this weapon deals.")]
    private float knockbackForce = 5.5f;

    [Header("Status Effects")]
    [SerializeField]
    private StatusEffectApplication[] onHitEffects;

    /// <summary>
    /// Gets the amount of attacks this weapon can make per second.
    /// </summary>
    public float AttackSpeed => this.attackSpeed;

    /// <summary>
    /// Gets the base damage of this weapon.
    /// </summary>
    public float BaseDamage => this.baseDamage;

    /// <summary>
    /// Gets the knockback force of this weapon.
    /// </summary>
    public float KnockbackForce => this.knockbackForce;

    /// <summary>
    /// Tool action, can check first if it is allowed here.
    /// </summary>
    protected override void PerformAction()
    {
        this.PerformAttack(Vector2.down, null);
    }

    /// <summary>
    /// Performs the weapon action using the player's facing direction.
    /// </summary>
    /// <param name="direction">The direction of the attack.</param>
    /// <param name="playerHandler">The player handler.</param>
    protected override void PerformAction(Vector2 direction, CrawlerPlayerHandler playerHandler)
    {
        this.PerformAttack(direction, playerHandler);
    }

    /// <summary>
    /// Executes the weapon-specific attack logic.
    /// Must be implemented in implementations.
    /// </summary>
    /// <param name="direction">The direction of the attack.</param>
    /// <param name="playerHandler">The player handler.</param>
    protected abstract void PerformAttack(Vector2 direction, CrawlerPlayerHandler playerHandler);

    /// <summary>
    /// Creates the damage info for an attack with this weapon.
    /// </summary>
    /// <param name="direction">The direction of the attack.</param>
    /// <param name="playerHandler">The player that attacks, for its status effects.</param>
    /// <returns>The damage info for this attack.</returns>
    protected DamageInfo CreateDamage(Vector2 direction, CrawlerPlayerHandler playerHandler)
    {
        float multiplier = playerHandler != null
            ? playerHandler.DamageMultiplier
            : 1f;

        return new DamageInfo(
            this.baseDamage * multiplier,
            direction,
            Team.Player,
            true,
            playerHandler != null ? (object)playerHandler : this,
            this.knockbackForce,
            this.onHitEffects);
    }

    /// <summary>
    /// Gets the time between two attacks of this weapon, including the attack
    /// speed status effects of the player.
    /// </summary>
    /// <param name="playerData">The player that uses the weapon.</param>
    /// <returns>The time between two attacks in seconds.</returns>
    protected override float GetAttackInterval(CrawlerPlayerData playerData)
    {
        float interval = 1f / Mathf.Max(0.1f, this.attackSpeed);
        return interval * playerData.StatusEffects.AttackSpeedMultiplier;
    }
}