using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// One row of the map list. It shows a map, and its buttons play, edit, rename
/// or delete that map.
/// </summary>
public class MapEntryUI : MonoBehaviour
{
    /// <summary>
    /// Alpha of a button that cannot be used.
    /// </summary>
    private const float GreyedAlpha = 0.4f;

    [SerializeField]
    private SpriteFontText nameText;

    [SerializeField]
    private SpriteFontText authorText;

    [SerializeField]
    private Button playButton;

    [SerializeField]
    private Button editButton;

    [SerializeField]
    private Button settingsButton;

    [SerializeField]
    private GameObject settingsPanel;

    [SerializeField]
    private TMP_InputField renameField;

    [SerializeField]
    private Button deleteButton;

    private MapDefinition map;
    private MapBrowserController browser;

    /// <summary>
    /// Shows a map in this row. A map that the player did not make is read only,
    /// so its edit, settings and delete buttons are greyed out.
    /// </summary>
    /// <param name="definition">The map to show.</param>
    /// <param name="owner">The browser that this row belongs to.</param>
    public void Bind(MapDefinition definition, MapBrowserController owner)
    {
        this.map = definition;
        this.browser = owner;

        if (this.nameText != null)
        {
            this.nameText.SetText(definition.Name);
        }

        if (this.authorText != null)
        {
            this.authorText.SetText(definition.AuthorName);
        }

        bool editable = definition.IsEditable;

        this.SetGreyed(this.editButton, !editable);
        this.SetGreyed(this.settingsButton, !editable);
        this.SetGreyed(this.deleteButton, !editable);

        if (this.settingsPanel != null)
        {
            this.settingsPanel.SetActive(false);
        }

        if (this.renameField != null)
        {
            this.renameField.SetTextWithoutNotify(definition.Name);

            this.renameField.onEndEdit.RemoveAllListeners();
            this.renameField.onEndEdit.AddListener(this.OnRenameEnded);
        }

        this.Wire(this.playButton, this.OnPlay);
        this.Wire(this.editButton, this.OnEdit);
        this.Wire(this.settingsButton, this.ToggleSettings);
        this.Wire(this.deleteButton, this.OnDelete);
    }

    /// <summary>
    /// Makes a button usable or grey.
    /// </summary>
    /// <param name="button">The button to change.</param>
    /// <param name="greyed">True when the button must be greyed out.</param>
    private void SetGreyed(Button button, bool greyed)
    {
        if (button == null)
        {
            return;
        }

        button.interactable = !greyed;

        if (button.image != null)
        {
            Color color = button.image.color;
            color.a = greyed ? GreyedAlpha : 1f;
            button.image.color = color;
        }
    }

    /// <summary>
    /// Points a button at one method of this row.
    /// </summary>
    /// <param name="button">The button to wire.</param>
    /// <param name="action">The method to call.</param>
    private void Wire(Button button, UnityEngine.Events.UnityAction action)
    {
        if (button == null)
        {
            return;
        }

        button.onClick.RemoveAllListeners();
        button.onClick.AddListener(action);
    }

    /// <summary>
    /// Shows or hides the settings panel of this row.
    /// </summary>
    private void ToggleSettings()
    {
        if (this.settingsPanel == null)
        {
            return;
        }

        this.settingsPanel.SetActive(!this.settingsPanel.activeSelf);
    }

    /// <summary>
    /// Starts this map in the crawler.
    /// </summary>
    private void OnPlay()
    {
        if (this.browser != null)
        {
            this.browser.Play(this.map);
        }
    }

    /// <summary>
    /// Opens this map in the builder.
    /// </summary>
    private void OnEdit()
    {
        if (this.browser != null)
        {
            this.browser.Edit(this.map);
        }
    }

    /// <summary>
    /// Deletes this map.
    /// </summary>
    private void OnDelete()
    {
        if (this.browser != null)
        {
            this.browser.Delete(this.map);
        }
    }

    /// <summary>
    /// Stores the name that the player typed.
    /// </summary>
    /// <param name="newName">The text in the name field.</param>
    private void OnRenameEnded(string newName)
    {
        if (this.browser == null || this.map == null)
        {
            return;
        }

        if (newName == this.map.Name)
        {
            return;
        }

        if (!this.browser.TryRename(this.map, newName) && this.renameField != null)
        {
            this.renameField.SetTextWithoutNotify(this.map.Name);
        }
    }
}
