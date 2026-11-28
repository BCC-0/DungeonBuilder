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
    [Min(1)]
    [Tooltip("The level the effect is applied at. One is the weakest level.")]
    private int level;

    /// <summary>
    /// Gets the effect this application applies.
    /// </summary>
    public StatusEffectDefinition Definition => this.definition;

    /// <summary>
    /// Gets the duration in seconds. Zero lasts until the effect is removed.
    /// </summary>
    public float Duration => this.duration;

    /// <summary>
    /// Gets the level the effect is applied at, starting at one.
    /// </summary>
    public int Level => Mathf.Max(1, this.level);
}
