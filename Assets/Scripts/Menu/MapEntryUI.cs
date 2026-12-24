using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

/// <summary>
/// One row of the map list. It shows a map, and its buttons play, edit, rename
/// or delete that map.
/// </summary>
public class MapEntryUI : MonoBehaviour
{
    [SerializeField]
    private Image pictureImage;

    [SerializeField]
    private Image backgroundImage;

    [SerializeField]
    private SpriteFontText nameText;

    [SerializeField]
    private SpriteFontText authorText;

    [SerializeField]
    private SpriteFontText descriptionText;

    [SerializeField]
    private GameObject editButtons;

    [SerializeField]
    private GameObject completedMark;

    [SerializeField]
    private TMP_InputField nameField;

    [SerializeField]
    private TMP_InputField descriptionField;

    [SerializeField]
    private Button playButton;

    [SerializeField]
    private Button editNameButton;

    [SerializeField]
    private Button editDescriptionButton;

    [SerializeField]
    private Button editPictureButton;

    [SerializeField]
    private Button assignPictureButton;

    [SerializeField]
    private Button deleteButton;

    private MapDefinition map;
    private MapBrowserController browser;
    private Sprite pictureSprite;
    private Texture2D pictureTexture;
    private bool editingName;
    private bool editingDescription;

    /// <summary>
    /// Shows a map in this row. The farmer sees the picture, the name, the
    /// author, the description, the completed mark and the play button. The
    /// wizard also sees the edit buttons, and edits the name and the
    /// description in place.
    /// </summary>
    /// <param name="definition">The map to show.</param>
    /// <param name="owner">The browser that this row belongs to.</param>
    /// <param name="backgroundSprite">The sprite to show behind the row, or null to keep the current one.</param>
    public void Bind(
        MapDefinition definition,
        MapBrowserController owner,
        Sprite backgroundSprite)
    {
        this.map = definition;
        this.browser = owner;

        if (this.backgroundImage != null && backgroundSprite != null)
        {
            this.backgroundImage.sprite = backgroundSprite;
        }

        MapEntryUI.SetText(this.nameText, definition.Name);
        MapEntryUI.SetText(this.authorText, definition.AuthorName);
        MapEntryUI.SetText(this.descriptionText, definition.Description);
        MapEntryUI.FitOnOneLine(this.nameText);
        MapEntryUI.FitOnOneLine(this.authorText);

        this.ShowPicture();

        bool hasPicture = this.map != null &&
            this.map.Picture != null &&
            this.map.Picture.Length > 0;

        this.RefreshCompletedMark();

        bool canEdit = PlayerProfile.Role == MenuRole.Wizard && definition.IsEditable;

        if (this.editButtons != null)
        {
            this.editButtons.SetActive(canEdit);
        }

        MapEntryUI.SetVisible(this.editNameButton, canEdit);
        MapEntryUI.SetVisible(this.editDescriptionButton, canEdit);
        MapEntryUI.SetVisible(this.editPictureButton, canEdit);
        MapEntryUI.SetVisible(this.assignPictureButton, canEdit);
        MapEntryUI.SetVisible(this.deleteButton, canEdit);

        MapEntryUI.SetInteractable(this.assignPictureButton, !hasPicture);
        MapEntryUI.SetInteractable(this.editPictureButton, hasPicture);

        this.PrepareFields(definition);

        this.Wire(this.playButton, this.OnPlay);
        this.Wire(this.editNameButton, this.BeginRename);
        this.Wire(this.editDescriptionButton, this.BeginEditDescription);
        this.Wire(this.assignPictureButton, this.OnPickPicture);
        this.Wire(this.editPictureButton, this.OnRemovePicture);
        this.Wire(this.deleteButton, this.OnDelete);
    }

    /// <summary>
    /// Sets the text of a sprite font label when the label is assigned.
    /// </summary>
    /// <param name="label">The label to fill.</param>
    /// <param name="value">The text to show.</param>
    private static void SetText(SpriteFontText label, string value)
    {
        if (label != null)
        {
            label.SetText(value);
        }
    }

    /// <summary>
    /// Shrinks or cuts the text of a label when it is too wide for one line.
    /// </summary>
    /// <param name="label">The label to fit.</param>
    private static void FitOnOneLine(SpriteFontText label)
    {
        if (label != null)
        {
            label.FitOnOneLineOrTruncate();
        }
    }

    /// <summary>
    /// Shows or hides a component.
    /// </summary>
    /// <param name="target">The component to change.</param>
    /// <param name="visible">True when the object must be shown.</param>
    private static void SetVisible(Component target, bool visible)
    {
        if (target != null)
        {
            target.gameObject.SetActive(visible);
        }
    }

    /// <summary>
    /// Enables or disables a button.
    /// </summary>
    /// <param name="button">The button to change.</param>
    /// <param name="interactable">True when the button can be pressed.</param>
    private static void SetInteractable(Button button, bool interactable)
    {
        if (button != null)
        {
            button.interactable = interactable;
        }
    }

    private void OnDestroy()
    {
        this.ClearPicture();
    }

    /// <summary>
    /// Makes the name and the description fields ready, and hides them until
    /// their edit button is pressed.
    /// </summary>
    /// <param name="definition">The map that this row shows.</param>
    private void PrepareFields(MapDefinition definition)
    {
        this.editingName = false;
        this.editingDescription = false;

        if (this.nameField != null)
        {
            this.nameField.characterLimit = MapDefinition.MaxNameLength;
            this.nameField.SetTextWithoutNotify(definition.Name);
            this.nameField.onEndEdit.RemoveAllListeners();
            this.nameField.onEndEdit.AddListener(this.OnNameEnded);
            this.nameField.gameObject.SetActive(false);
        }

        if (this.descriptionField != null)
        {
            this.descriptionField.characterLimit = MapDefinition.MaxDescriptionLength;
            this.descriptionField.SetTextWithoutNotify(definition.Description);
            this.descriptionField.onEndEdit.RemoveAllListeners();
            this.descriptionField.onEndEdit.AddListener(this.OnDescriptionEnded);
            this.descriptionField.gameObject.SetActive(false);
        }

        MapEntryUI.SetVisible(this.nameText, true);
        MapEntryUI.SetVisible(this.descriptionText, true);
    }

    /// <summary>
    /// Points a button at one method of this row.
    /// </summary>
    /// <param name="button">The button to wire.</param>
    /// <param name="action">The method to call.</param>
    private void Wire(Button button, UnityAction action)
    {
        if (button == null)
        {
            return;
        }

        button.onClick.RemoveAllListeners();
        button.onClick.AddListener(action);
    }

    /// <summary>
    /// Shows the picture of the map, and hides the image when the map has none.
    /// </summary>
    private void ShowPicture()
    {
        this.ClearPicture();

        if (this.pictureImage == null ||
            this.map == null ||
            this.map.Picture == null ||
            this.map.Picture.Length == 0)
        {
            if (this.pictureImage != null)
            {
                this.pictureImage.enabled = false;
            }

            return;
        }

        Texture2D texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);

        if (!texture.LoadImage(this.map.Picture))
        {
            Destroy(texture);

            this.pictureImage.enabled = false;

            return;
        }

        this.pictureTexture = texture;
        this.pictureSprite = Sprite.Create(
            texture,
            new Rect(0f, 0f, texture.width, texture.height),
            new Vector2(0.5f, 0.5f),
            100f);

        this.pictureImage.sprite = this.pictureSprite;
        this.pictureImage.enabled = true;
    }

    /// <summary>
    /// Destroys the sprite and the texture of the shown picture.
    /// </summary>
    private void ClearPicture()
    {
        if (this.pictureImage != null)
        {
            this.pictureImage.sprite = null;
        }

        if (this.pictureSprite != null)
        {
            Destroy(this.pictureSprite);
        }

        if (this.pictureTexture != null)
        {
            Destroy(this.pictureTexture);
        }

        this.pictureSprite = null;
        this.pictureTexture = null;
    }

    /// <summary>
    /// Shows or hides the completed mark of this row.
    /// </summary>
    private void RefreshCompletedMark()
    {
        if (this.completedMark == null || this.map == null)
        {
            return;
        }

        this.completedMark.SetActive(MapCompletion.IsCompleted(this.map.MapId));
    }

    /// <summary>
    /// Shows the name field over the name, and puts the caret in it.
    /// </summary>
    private void BeginRename()
    {
        if (this.map == null || this.nameField == null)
        {
            return;
        }

        this.editingName = true;

        MapEntryUI.SetVisible(this.nameText, false);

        this.nameField.gameObject.SetActive(true);
        this.nameField.SetTextWithoutNotify(this.map.Name);
        this.nameField.ActivateInputField();
    }

    /// <summary>
    /// Stores the name that the player typed, and shows the stored name again.
    /// </summary>
    /// <param name="newName">The text in the name field.</param>
    private void OnNameEnded(string newName)
    {
        if (!this.editingName)
        {
            return;
        }

        this.editingName = false;
        this.HideNameField();

        if (this.browser == null || this.map == null)
        {
            return;
        }

        string trimmed = (newName ?? string.Empty).Trim();

        if (trimmed == this.map.Name)
        {
            return;
        }

        this.browser.TryRename(this.map, trimmed);
    }

    /// <summary>
    /// Hides the name field and shows the name label again.
    /// </summary>
    private void HideNameField()
    {
        if (this.nameField != null)
        {
            this.nameField.gameObject.SetActive(false);

            if (this.map != null)
            {
                this.nameField.SetTextWithoutNotify(this.map.Name);
            }
        }

        MapEntryUI.SetVisible(this.nameText, true);
    }

    /// <summary>
    /// Shows the description field over the description, and puts the caret
    /// in it.
    /// </summary>
    private void BeginEditDescription()
    {
        if (this.map == null || this.descriptionField == null)
        {
            return;
        }

        this.editingDescription = true;

        MapEntryUI.SetVisible(this.descriptionText, false);

        this.descriptionField.gameObject.SetActive(true);
        this.descriptionField.SetTextWithoutNotify(this.map.Description ?? string.Empty);
        this.descriptionField.ActivateInputField();
    }

    /// <summary>
    /// Stores the description that the player typed, and shows the stored
    /// description again.
    /// </summary>
    /// <param name="newDescription">The text in the description field.</param>
    private void OnDescriptionEnded(string newDescription)
    {
        if (!this.editingDescription)
        {
            return;
        }

        this.editingDescription = false;
        this.HideDescriptionField();

        if (this.browser == null || this.map == null)
        {
            return;
        }

        string trimmed = (newDescription ?? string.Empty).Trim();

        if (trimmed == (this.map.Description ?? string.Empty))
        {
            return;
        }

        this.browser.TrySetDescription(this.map, trimmed);
    }

    /// <summary>
    /// Hides the description field and shows the description label again.
    /// </summary>
    private void HideDescriptionField()
    {
        if (this.descriptionField != null)
        {
            this.descriptionField.gameObject.SetActive(false);

            if (this.map != null)
            {
                this.descriptionField.SetTextWithoutNotify(this.map.Description ?? string.Empty);
            }
        }

        MapEntryUI.SetVisible(this.descriptionText, true);
    }

    /// <summary>
    /// Asks the player for an image and stores it in the map.
    /// </summary>
    private void OnPickPicture()
    {
        if (this.browser == null || this.map == null)
        {
            return;
        }

        if (!ImagePicker.TryPickImage(out string path))
        {
            return;
        }

        this.browser.TrySetPicture(this.map, path);
    }

    /// <summary>
    /// Removes the picture from the map.
    /// </summary>
    private void OnRemovePicture()
    {
        if (this.browser == null || this.map == null)
        {
            return;
        }

        this.browser.TryRemovePicture(this.map);
    }

    /// <summary>
    /// Starts this map, or opens it in the builder for the wizard.
    /// </summary>
    private void OnPlay()
    {
        if (this.browser != null)
        {
            this.browser.Play(this.map);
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
}
