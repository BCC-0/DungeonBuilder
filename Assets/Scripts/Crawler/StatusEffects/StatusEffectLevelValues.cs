using System;
using UnityEngine;

/// <summary>
/// The values one stat has on every level of a status effect.
/// </summary>
[Serializable]
public class StatusEffectLevelValues
{
    [SerializeField]
    private StatusEffectStat stat;

    [SerializeField]
    private float[] values;

    /// <summary>
    /// Gets the stat these values belong to.
    /// </summary>
    public StatusEffectStat Stat => this.stat;

    /// <summary>
    /// Gets the value of the stat at the given level.
    /// </summary>
    /// <param name="level">The level, starting at one.</param>
    /// <returns>The value at that level, or zero when no values are set.</returns>
    public float GetValue(int level)
    {
        if (this.values == null || this.values.Length == 0)
        {
            return 0f;
        }

        int index = Mathf.Clamp(level - 1, 0, this.values.Length - 1);

        return this.values[index];
    }
}
