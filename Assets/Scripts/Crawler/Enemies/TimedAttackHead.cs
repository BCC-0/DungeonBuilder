using UnityEngine;

/// <summary>
/// Base class for enemy heads that attack at random intervals. It holds the
/// attack timing that the chicken, the cow and the dog share: how likely an
/// attack is when its interval expires, and how much the interval may vary.
/// </summary>
public abstract class TimedAttackHead : EnemyHead
{
    /// <summary>
    /// The default chance to attack each time the attack interval expires.
    /// </summary>
    private const float DefaultAttackChance = 0.2f;

    /// <summary>
    /// The default lowest multiplier of the randomized attack interval.
    /// </summary>
    private const float DefaultMinAttackIntervalMultiplier = 0.75f;

    /// <summary>
    /// The default highest multiplier of the randomized attack interval.
    /// </summary>
    private const float DefaultMaxAttackIntervalMultiplier = 1.25f;

    [Header("Attack Timing")]
    [SerializeField]
    [Range(0f, 1f)]
    [Tooltip("Chance to actually attack each time the attack interval expires.")]
    private float attackChance = DefaultAttackChance;

    [SerializeField]
    [Range(0.5f, 1.5f)]
    private float minAttackIntervalMultiplier = DefaultMinAttackIntervalMultiplier;

    [SerializeField]
    [Range(0.5f, 1.5f)]
    private float maxAttackIntervalMultiplier = DefaultMaxAttackIntervalMultiplier;

    /// <summary>
    /// Gets a randomized attack interval from an attack speed, scaled by the
    /// attack speed effects of the body like every other interval.
    /// </summary>
    /// <param name="attacksPerSecond">The attack chances per second.</param>
    /// <returns>The time to wait before the next attack chance, in seconds.</returns>
    protected float GetRandomAttackInterval(float attacksPerSecond)
    {
        float baseInterval = 1f / Mathf.Max(0.1f, attacksPerSecond);

        float minMultiplier = Mathf.Min(
            this.minAttackIntervalMultiplier,
            this.maxAttackIntervalMultiplier);

        float maxMultiplier = Mathf.Max(
            this.minAttackIntervalMultiplier,
            this.maxAttackIntervalMultiplier);

        float randomInterval = baseInterval * Random.Range(minMultiplier, maxMultiplier);

        return this.ScaleAttackInterval(randomInterval);
    }

    /// <summary>
    /// Rolls the attack chance for the interval that just expired.
    /// </summary>
    /// <returns>True when the head should attack now.</returns>
    protected bool RollAttack()
    {
        return Random.value <= this.attackChance;
    }
}
