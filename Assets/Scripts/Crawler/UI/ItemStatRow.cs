using UnityEngine;

/// <summary>
/// One row of the item value list in the crawler inventory. The row prefab
/// holds the label text and the value text; <see cref="CrawlerPlayerData"/>
/// creates one row for each builder-editable value of the equipped item.
/// </summary>
public class ItemStatRow : MonoBehaviour
{
    [Header("Row Parts")]
    [SerializeField]
    [Tooltip("The name of the value. The row adds a colon and a space after it.")]
    private SpriteFontText labelText;

    [SerializeField]
    [Tooltip("The chosen value of the item.")]
    private SpriteFontText valueText;

    /// <summary>
    /// Shows one label and value in this row.
    /// </summary>
    /// <param name="label">The name of the value, without a colon.</param>
    /// <param name="value">The chosen value, as text.</param>
    public void Set(string label, string value)
    {
        if (this.labelText != null)
        {
            this.labelText.SetText(label + ": ");
        }

        if (this.valueText != null)
        {
            this.valueText.SetText(value);
        }
    }
}
