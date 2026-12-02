using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// One entry of the pause screen status effect list. Assign the icon, the
/// level badge and the duration of the row prefab in the inspector;
/// <see cref="StatusEffectListUI"/> fills them with the icon, the level and
/// the time left of one effect. Hovering the row shows its name and
/// description in the hover tooltip.
/// </summary>
public class StatusEffectEntryUI : MonoBehaviour
{
    [Header("Row Parts")]
    [SerializeField]
    private Image icon;

    [SerializeField]
    [Tooltip("Shows the sprite of the level. Hidden on level one, like above the head of an entity.")]
    private Image levelBadge;

    [SerializeField]
    [Tooltip("The sprites of level one, two, three and so on, in that order.")]
    private StatusEffectLevelIcons levelIcons;

    [SerializeField]
    [Tooltip("The time the effect still runs, in seconds.")]
    private SpriteFontText durationText;

    [SerializeField]
    [Tooltip("Optional. Shown instead of the duration text when the effect lasts until it is removed.")]
    private Image foreverIcon;

    [SerializeField]
    [Tooltip("The graphic that catches the cursor. The other images of the row ignore the cursor, so the hover tooltip only shows inside the exact bounds of this one. Falls back to the icon when left empty.")]
    private Image hoverArea;

    /// <summary>
    /// Shows the given effect in this entry.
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

        this.UpdateLevelBadge(definition, effect.Level);

        bool showsForeverIcon = effect.LastsForever && this.foreverIcon != null;

        if (this.foreverIcon != null)
        {
            this.foreverIcon.gameObject.SetActive(showsForeverIcon);
        }

        if (this.durationText != null)
        {
            this.durationText.SetText(
                showsForeverIcon ? string.Empty : this.FormatDuration(effect));
        }

        HoverInfoTarget.Attach(
            this.gameObject,
            new HoverInfo(definition.EffectName, definition.Description));
    }

    /// <summary>
    /// Shows the sprite of the level in front of the icon of the effect. Level
    /// one hides the badge, because the weakest level is the normal state.
    /// </summary>
    /// <param name="definition">The effect that runs.</param>
    /// <param name="level">The level it runs at.</param>
    private void UpdateLevelBadge(
        StatusEffectDefinition definition,
        int level)
    {
        if (this.levelBadge == null)
        {
            return;
        }

        Sprite sprite = null;

        if (definition.LevelCount > 1 &&
            level > 1 &&
            this.levelIcons != null)
        {
            sprite = this.levelIcons.GetIcon(level);
        }

        this.levelBadge.sprite = sprite;
        this.levelBadge.gameObject.SetActive(sprite != null);
    }

    /// <summary>
    /// Formats the time the effect still runs, or FOREVER when it lasts until
    /// it is removed and no infinity icon is assigned.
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

    /// <summary>
    /// Lets only one graphic catch the cursor. The icon, the duration text and
    /// the infinity icon are drawn on top of the background, and they are
    /// smaller or larger than it, so leaving their raycast targets on makes the
    /// hover tooltip show outside the bounds of the effect.
    /// </summary>
    private void LimitHoverArea()
    {
        Image hitArea = this.hoverArea != null
            ? this.hoverArea
            : this.icon;

        foreach (Graphic graphic in this.GetComponentsInChildren<Graphic>(true))
        {
            graphic.raycastTarget = graphic == hitArea;
        }
    }

    private void Awake()
    {
        if (this.levelIcons == null)
        {
            this.levelIcons = this.GetComponentInChildren<StatusEffectLevelIcons>(true);
        }

        this.LimitHoverArea();
    }
}
