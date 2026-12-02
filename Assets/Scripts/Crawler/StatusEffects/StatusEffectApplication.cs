using System;
using UnityEngine;

/// <summary>
/// A status effect together with the duration it is applied with. Weapons,
/// damage sources and potions use this, so the same effect can be applied for
/// a short time by one source and for a long time by another.
/// </summary>
[Serializable]
public struct StatusEffectApplication
{
    [SerializeField]
    private StatusEffectDefinition definition;

    [SerializeField]
    [Min(0f)]
    [Tooltip("The duration in seconds. Zero lasts until the effect is removed.")]
    private float duration;

    [SerializeField]
    [Tooltip("The level the effect is applied at. I is the weakest level.")]
    private StatusEffectLevel level;

    /// <summary>
    /// Initializes a new instance of the <see cref="StatusEffectApplication"/> struct.
    /// </summary>
    /// <param name="definition">The effect to apply.</param>
    /// <param name="duration">The duration in seconds. Zero lasts until the effect is removed.</param>
    /// <param name="level">The level the effect is applied at.</param>
    public StatusEffectApplication(
        StatusEffectDefinition definition,
        float duration,
        StatusEffectLevel level)
    {
        this.definition = definition;
        this.duration = duration;
        this.level = level;
    }

    /// <summary>
    /// Gets the effect this application applies.
    /// </summary>
    public StatusEffectDefinition Definition => this.definition;

    /// <summary>
    /// Gets the duration in seconds. Zero lasts until the effect is removed.
    /// </summary>
    public float Duration => this.duration;

    /// <summary>
    /// Gets the level the effect is applied at, starting at one and capped at
    /// five, the strongest level.
    /// </summary>
    public int Level => Mathf.Clamp((int)this.level, 1, 5);
}
