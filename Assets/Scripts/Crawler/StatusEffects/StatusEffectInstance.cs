using UnityEngine;

/// <summary>
/// One running instance of a <see cref="StatusEffectDefinition"/> on an entity.
/// It keeps the remaining time and the amount of stacks of that effect.
/// </summary>
public class StatusEffectInstance
{
    private float duration;
    private float remainingTime;

    /// <summary>
    /// Initializes a new instance of the <see cref="StatusEffectInstance"/> class.
    /// </summary>
    /// <param name="definition">The effect this instance runs.</param>
    /// <param name="duration">The duration in seconds. Zero lasts until it is removed.</param>
    /// <param name="level">The level the effect runs at, starting at one.</param>
    public StatusEffectInstance(
        StatusEffectDefinition definition,
        float duration,
        int level)
    {
        this.Definition = definition;
        this.duration = Mathf.Max(0f, duration);
        this.remainingTime = this.duration;
        this.Stacks = 1;
        this.Level = this.ClampLevel(level);
    }

    /// <summary>
    /// Gets the effect this instance runs.
    /// </summary>
    public StatusEffectDefinition Definition { get; }

    /// <summary>
    /// Gets how many times the effect is stacked.
    /// </summary>
    public int Stacks { get; private set; }

    /// <summary>
    /// Gets the level this instance runs at.
    /// </summary>
    public int Level { get; private set; }

    /// <summary>
    /// Gets a value indicating whether this instance has run out.
    /// </summary>
    public bool IsExpired => this.duration > 0f && this.remainingTime <= 0f;

    /// <summary>
    /// Gets the duration this instance was applied with, in seconds. Zero
    /// lasts until the effect is removed.
    /// </summary>
    public float Duration => this.duration;

    /// <summary>
    /// Gets the time left before the effect runs out, in seconds, or zero
    /// when it lasts forever.
    /// </summary>
    public float RemainingDuration => this.duration > 0f
        ? Mathf.Max(0f, this.remainingTime)
        : 0f;

    /// <summary>
    /// Gets a value indicating whether this effect lasts until it is removed.
    /// </summary>
    public bool LastsForever => this.duration <= 0f;

    /// <summary>
    /// Advances the timer of this instance.
    /// </summary>
    /// <param name="deltaTime">The time that passed in seconds.</param>
    public void Tick(float deltaTime)
    {
        if (this.duration <= 0f)
        {
            return;
        }

        this.remainingTime -= deltaTime;
    }

    /// <summary>
    /// Restarts the timer and adds a stack, up to the maximum of the definition.
    /// </summary>
    /// <param name="newDuration">The duration to restart with, in seconds.</param>
    /// <param name="level">The level of the new application.</param>
    public void Refresh(float newDuration, int level)
    {
        this.duration = Mathf.Max(0f, newDuration);
        this.remainingTime = this.duration;
        this.Level = Mathf.Max(this.Level, this.ClampLevel(level));

        int maxStacks = Mathf.Max(1, this.Definition.MaxStacks);
        this.Stacks = Mathf.Min(this.Stacks + 1, maxStacks);
    }

    /// <summary>
    /// Keeps a level inside the range the definition supports.
    /// </summary>
    /// <param name="level">The level to clamp.</param>
    /// <returns>The clamped level.</returns>
    private int ClampLevel(int level)
    {
        return Mathf.Clamp(level, 1, this.Definition.LevelCount);
    }
}
