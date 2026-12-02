using UnityEngine;

/// <summary>
/// Describes one status effect as data. Create an asset per effect; no code is
/// needed for a new effect, because <see cref="StatusEffectController"/> reads
/// every value from this asset. Multipliers of one change nothing, so an
/// effect only touches the values it actually changes.
/// </summary>
[CreateAssetMenu(fileName = "NewStatusEffect", menuName = "Combat/Status Effects/Status Effect")]
public class StatusEffectDefinition : ScriptableObject
{
    [Header("Display")]
    [SerializeField]
    private string effectName;

    [SerializeField]
    [TextArea]
    private string description;

    [SerializeField]
    private Sprite icon;

    [Header("Duration")]
    [SerializeField]
    [Min(0f)]
    [Tooltip("How long the effect lasts in seconds. Zero lasts until it is removed.")]
    private float duration = 5f;

    [SerializeField]
    [Min(1)]
    [Tooltip("How often the effect can stack. One means a new application only refreshes it.")]
    private int maxStacks = 1;

    [Header("Levels")]
    [SerializeField]
    [Min(1)]
    [Tooltip("The amount of levels this effect has. One means the levels change nothing.")]
    private int maxLevel = 1;

    [SerializeField]
    [Tooltip("The stats that change per level. A stat that is not listed keeps its normal value on every level.")]
    private StatusEffectLevelValues[] levelValues;

    [Header("Stat Multipliers")]
    [SerializeField]
    [Min(0f)]
    [Tooltip("Multiplier on the damage the entity deals. One changes nothing.")]
    private float damageDealtMultiplier = 1f;

    [SerializeField]
    [Min(0f)]
    [Tooltip("Multiplier on the damage the entity takes. One changes nothing.")]
    private float damageTakenMultiplier = 1f;

    [SerializeField]
    [Min(0f)]
    [Tooltip("Multiplier on the time between attacks. Below one attacks faster.")]
    private float attackSpeedMultiplier = 1f;

    [SerializeField]
    [Min(0f)]
    [Tooltip("Multiplier on the movement speed. One changes nothing.")]
    private float moveSpeedMultiplier = 1f;

    [SerializeField]
    [Min(0f)]
    [Tooltip("Multiplier on the detection range. One changes nothing.")]
    private float visionMultiplier = 1f;

    [Header("Vision")]
    [SerializeField]
    [Min(0f)]
    [Tooltip("The radius around the entity that stays visible, in world units. Zero changes nothing.")]
    private float visionRadius;

    [Header("Damage over Time")]
    [SerializeField]
    [Min(0f)]
    [Tooltip("Damage per second while the effect is active. Scales with the amount of stacks.")]
    private float damagePerSecond = 0;

    [Header("Restrictions")]
    [SerializeField]
    private bool preventsMovement;

    [SerializeField]
    private bool preventsAttack;

    [SerializeField]
    private bool preventsItemUse;

    [Header("Behaviour")]
    [SerializeField]
    [Tooltip("Makes the entity run away from the player instead of towards it.")]
    private bool fleesFromAttacker;

    [SerializeField]
    [Tooltip("Makes the entity chase a point that circles around the player.")]
    private bool confusesMovement;

    [SerializeField]
    [Tooltip("Makes enemies treat the player as detected, whatever the distance.")]
    private bool revealsTarget;

    [SerializeField]
    [Range(0f, 1f)]
    [Tooltip("Fraction of the damage taken that is dealt back to the attacker.")]
    private float damageReflection;

    [Header("Alert Lines")]
    [SerializeField]
    [Tooltip("The line drawn towards the closest enemies while this effect reveals the target. Its colours, width, material and child effects are edited on that prefab.")]
    private StatusEffectLineVisual alertLineVisual;

    /// <summary>
    /// Gets the name shown to the player.
    /// </summary>
    public string EffectName => this.effectName;

    /// <summary>
    /// Gets the description shown to the player.
    /// </summary>
    public string Description => this.description;

    /// <summary>
    /// Gets the icon shown above the head of the entity.
    /// </summary>
    public Sprite Icon => this.icon;

    /// <summary>
    /// Gets the duration in seconds. Zero lasts until the effect is removed.
    /// </summary>
    public float Duration => this.duration;

    /// <summary>
    /// Gets how often the effect can stack.
    /// </summary>
    public int MaxStacks => this.maxStacks;

    /// <summary>
    /// Gets the amount of levels this effect has.
    /// </summary>
    public int LevelCount => Mathf.Max(1, this.maxLevel);

    /// <summary>
    /// Gets the value of a stat at the given level.
    /// </summary>
    /// <param name="stat">The stat to read.</param>
    /// <param name="level">The level of the effect, starting at one.</param>
    /// <returns>The value of the stat at that level.</returns>
    public float GetValue(StatusEffectStat stat, int level)
    {
        int clampedLevel = Mathf.Clamp(level, 1, this.LevelCount);

        if (this.levelValues != null)
        {
            foreach (StatusEffectLevelValues entry in this.levelValues)
            {
                if (entry != null && entry.Stat == stat)
                {
                    return entry.GetValue(clampedLevel);
                }
            }
        }

        return this.GetBaseValue(stat);
    }

    /// <summary>
    /// Gets the multiplier on the damage the entity deals.
    /// </summary>
    public float DamageDealtMultiplier => this.damageDealtMultiplier;

    /// <summary>
    /// Gets the multiplier on the damage the entity takes.
    /// </summary>
    public float DamageTakenMultiplier => this.damageTakenMultiplier;

    /// <summary>
    /// Gets the multiplier on the time between the attacks of the entity.
    /// </summary>
    public float AttackSpeedMultiplier => this.attackSpeedMultiplier;

    /// <summary>
    /// Gets the multiplier on the movement speed of the entity.
    /// </summary>
    public float MoveSpeedMultiplier => this.moveSpeedMultiplier;

    /// <summary>
    /// Gets the multiplier on the detection range of the entity.
    /// </summary>
    public float VisionMultiplier => this.visionMultiplier;

    /// <summary>
    /// Gets the radius around the entity that stays visible while the effect
    /// runs, in world units. Zero means the view is not limited.
    /// </summary>
    public float VisionRadius => this.visionRadius;

    /// <summary>
    /// Gets the damage per second, before stacks are applied.
    /// </summary>
    public float DamagePerSecond => this.damagePerSecond;

    /// <summary>
    /// Gets a value indicating whether the entity cannot move.
    /// </summary>
    public bool PreventsMovement => this.preventsMovement;

    /// <summary>
    /// Gets a value indicating whether the entity cannot attack.
    /// </summary>
    public bool PreventsAttack => this.preventsAttack;

    /// <summary>
    /// Gets a value indicating whether the entity cannot use items or tools.
    /// </summary>
    public bool PreventsItemUse => this.preventsItemUse;

    /// <summary>
    /// Gets a value indicating whether the entity runs away from the player.
    /// </summary>
    public bool FleesFromAttacker => this.fleesFromAttacker;

    /// <summary>
    /// Gets a value indicating whether the entity moves towards a point that
    /// circles around the player instead of towards the player itself.
    /// </summary>
    public bool ConfusesMovement => this.confusesMovement;

    /// <summary>
    /// Gets a value indicating whether enemies treat the player as detected.
    /// </summary>
    public bool RevealsTarget => this.revealsTarget;

    /// <summary>
    /// Gets the fraction of the damage taken that is dealt back to the attacker.
    /// </summary>
    public float DamageReflection => this.damageReflection;

    /// <summary>
    /// Gets the line that is drawn towards the closest enemies.
    /// </summary>
    public StatusEffectLineVisual AlertLineVisual => this.alertLineVisual;

    /// <summary>
    /// Gets the value of a stat when it is not listed in the level table.
    /// </summary>
    /// <param name="stat">The stat to read.</param>
    /// <returns>The normal value of the stat.</returns>
    private float GetBaseValue(StatusEffectStat stat)
    {
        switch (stat)
        {
            case StatusEffectStat.DamageDealtMultiplier:
                return this.damageDealtMultiplier;

            case StatusEffectStat.DamageTakenMultiplier:
                return this.damageTakenMultiplier;

            case StatusEffectStat.AttackSpeedMultiplier:
                return this.attackSpeedMultiplier;

            case StatusEffectStat.MoveSpeedMultiplier:
                return this.moveSpeedMultiplier;

            case StatusEffectStat.VisionMultiplier:
                return this.visionMultiplier;

            case StatusEffectStat.VisionRadius:
                return this.visionRadius;

            case StatusEffectStat.DamagePerSecond:
                return this.damagePerSecond;

            case StatusEffectStat.DamageReflection:
                return this.damageReflection;

            case StatusEffectStat.AlertTargets:
                // One line is the normal amount, even without alert levels.
                return 1f;

            default:
                return 1f;
        }
    }
}
