using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// One row of the pause screen status effect list. Assign the icon and the
/// three texts of the row prefab in the inspector; <see cref="StatusEffectListUI"/>
/// fills them with the icon, the level, the time left and the description of
/// one effect.
/// </summary>
public class StatusEffectEntryUI : MonoBehaviour
{
    [Header("Row Parts")]
    [SerializeField]
    private Image icon;

    [SerializeField]
    private SpriteFontText levelText;

    [SerializeField]
    private SpriteFontText durationText;

    [SerializeField]
    private SpriteFontText descriptionText;

    /// <summary>
    /// Shows the given effect in this row.
    /// </summary>
    /// <param name="effect">The effect to show.</param>
    public void SetEffect(StatusEffectInstance effect)
    {
        StatusEffectDefinition definition = effect?.Definition;

        if (definition == null)
        {
            this.gameObject.SetActive(false);
            return;
        }

        if (this.icon != null)
        {
            this.icon.sprite = definition.Icon;
            this.icon.enabled = definition.Icon != null;
        }

        if (this.levelText != null)
        {
            this.levelText.SetText(
                this.FormatLevel(definition, effect.Level));
        }

        if (this.durationText != null)
        {
            this.durationText.SetText(
                this.FormatDuration(effect));
        }

        if (this.descriptionText != null)
        {
            this.descriptionText.SetText(
                definition.Description ?? string.Empty);
        }
    }

    /// <summary>
    /// Formats the level as the roman numeral the effect badge uses. Effects
    /// with a single level show nothing.
    /// </summary>
    /// <param name="definition">The effect that runs.</param>
    /// <param name="level">The level it runs at.</param>
    /// <returns>The level text, or an empty string when levels mean nothing.</returns>
    private string FormatLevel(
        StatusEffectDefinition definition,
        int level)
    {
        if (definition.LevelCount <= 1)
        {
            return string.Empty;
        }

        return ((StatusEffectLevel)Mathf.Clamp(level, 1, 5)).ToString();
    }

    /// <summary>
    /// Formats the time the effect still runs, or FOREVER when it lasts until
    /// it is removed.
    /// </summary>
    /// <param name="effect">The effect to format.</param>
    /// <returns>The duration text.</returns>
    private string FormatDuration(StatusEffectInstance effect)
    {
        if (effect.LastsForever)
        {
            return "FOREVER";
        }

        return Mathf.CeilToInt(effect.RemainingDuration) + "S";
    }
}
