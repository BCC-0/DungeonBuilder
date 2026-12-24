using TMPro;
using UnityEngine;

/// <summary>
/// Shows the name of the open map in a text field of the builder, and stores
/// the new name when the player finishes typing.
/// </summary>
public class MapNameField : MonoBehaviour
{
    [SerializeField]
    private TMP_InputField inputField;

    private void Start()
    {
        if (this.inputField != null)
        {
            this.inputField.characterLimit = MapDefinition.MaxNameLength;
            this.inputField.onEndEdit.AddListener(this.OnRenameEnded);
        }
    }

    private void Update()
    {
        if (this.inputField == null || this.inputField.isFocused)
        {
            return;
        }

        MapDefinition map = MapEditorManager.Instance != null
            ? MapEditorManager.Instance.CurrentMap
            : null;

        if (map != null && this.inputField.text != map.Name)
        {
            this.inputField.SetTextWithoutNotify(map.Name);
        }
    }

    private void OnDisable()
    {
        if (this.inputField != null)
        {
            this.inputField.onEndEdit.RemoveListener(this.OnRenameEnded);
        }
    }

    /// <summary>
    /// Stores the typed name, and puts the old name back when the typed name
    /// cannot be used.
    /// </summary>
    /// <param name="newName">The text in the name field.</param>
    private void OnRenameEnded(string newName)
    {
        MapDefinition map = MapEditorManager.Instance != null
            ? MapEditorManager.Instance.CurrentMap
            : null;

        if (map == null || newName == map.Name)
        {
            return;
        }

        if (!MapStore.Rename(map, newName))
        {
            MapStore.IsNameValid(newName, out string error);

            WarningManager.Warn(error ?? "The map could not be renamed.");
        }

        if (this.inputField != null)
        {
            this.inputField.SetTextWithoutNotify(map.Name);
        }
    }
}
