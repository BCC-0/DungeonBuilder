using UnityEngine;

/// <summary>
/// A potion that applies one status effect to the player and optionally heals.
/// Create one asset per effect for the simplest way to apply status effects
/// during play.
/// </summary>
[CreateAssetMenu(fileName = "NewPotion", menuName = "Items/Consumables/Potion")]
public class PotionItem : ConsumableItem
{
    [Header("Potion Effect")]
    [SerializeField]
    [Tooltip("The effect this potion applies. Assign it here; the level and the duration are edited in the builder.")]
    private StatusEffectDefinition effect;

    [SerializeField]
    [Min(0f)]
    [RuntimeEditable(min: 0f, max: 300f, priority: 20, displayName: "Duration (s)", description: "How long the effect lasts in seconds. Zero lasts until the effect is removed.")]
    private float duration = 150f;

    [SerializeField]
    [RuntimeEditable(priority: 30, displayName: "Level", description: "The strength of the effect. I is the weakest level, V the strongest.")]
    private StatusEffectLevel level = StatusEffectLevel.I;

    [SerializeField]
    [Min(0f)]
    private float healAmount;

    /// <summary>
    /// Gets the effect this potion applies.
    /// </summary>
    public StatusEffectDefinition Effect => this.effect;

    /// <summary>
    /// Gets the duration in seconds. Zero lasts until the effect is removed.
    /// </summary>
    public float Duration => this.duration;

    /// <summary>
    /// Gets the level the effect is applied at, starting at one and capped at
    /// five, the strongest level.
    /// </summary>
    public int Level => Mathf.Clamp((int)this.level, 1, 5);

    /// <summary>
    /// Hides the level while the effect of this potion has only one level,
    /// because the level changes nothing then.
    /// </summary>
    /// <param name="fieldName">The name of the runtime editable field.</param>
    /// <returns>False for the level when the effect has one level.</returns>
    public override bool IsRuntimeFieldVisible(string fieldName)
    {
        if (fieldName == nameof(this.level))
        {
            return this.effect != null && this.effect.LevelCount > 1;
        }

        return base.IsRuntimeFieldVisible(fieldName);
    }

    /// <summary>
    /// Applies the effect of this potion to the player that uses it.
    /// </summary>
    /// <param name="playerHandler">The player handler that uses the potion.</param>
    /// <param name="playerData">The player data that receives the effect.</param>
    public override void Use(CrawlerPlayerHandler playerHandler, CrawlerPlayerData playerData)
    {
        if (playerData == null)
        {
            return;
        }

        if (this.effect != null)
        {
            StatusEffectApplication application =
                new StatusEffectApplication(
                    this.effect,
                    this.duration,
                    this.level);

            playerData.ApplyStatusEffects(
                new[] { application });
        }

        if (this.healAmount > 0)
        {
            playerData.Heal(this.healAmount);
        }
    }
}
