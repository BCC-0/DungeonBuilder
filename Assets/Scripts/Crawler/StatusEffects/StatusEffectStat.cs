/// <summary>
/// The stats of a status effect that can have a different value on every level.
/// </summary>
public enum StatusEffectStat
{
    /// <summary>
    /// The multiplier on the damage the entity deals.
    /// </summary>
    DamageDealtMultiplier,

    /// <summary>
    /// The multiplier on the damage the entity takes.
    /// </summary>
    DamageTakenMultiplier,

    /// <summary>
    /// The multiplier on the time between the attacks of the entity.
    /// </summary>
    AttackSpeedMultiplier,

    /// <summary>
    /// The multiplier on the movement speed of the entity.
    /// </summary>
    MoveSpeedMultiplier,

    /// <summary>
    /// The multiplier on the detection range of the entity.
    /// </summary>
    VisionMultiplier,

    /// <summary>
    /// The damage per second the effect deals.
    /// </summary>
    DamagePerSecond,

    /// <summary>
    /// The fraction of the damage taken that is dealt back to the attacker.
    /// </summary>
    DamageReflection,

    /// <summary>
    /// The radius around the entity that stays visible, in world units. Zero
    /// means the view is not limited.
    /// </summary>
    VisionRadius,

    /// <summary>
    /// How many lines are drawn towards the closest enemies while the effect
    /// reveals the target. Zero draws none.
    /// </summary>
    AlertTargets,
}
