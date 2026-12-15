using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Fills the map list for one role and opens the map that the player picks.
/// </summary>
public class MapBrowserController : MonoBehaviour
{
    private readonly List<MapEntryUI> rows = new List<MapEntryUI>();

    [SerializeField]
    private RectTransform content;

    [SerializeField]
    private MapEntryUI rowPrefab;

    [SerializeField]
    private Sprite[] rowBackgroundSprites;

    [SerializeField]
    private ConfirmationPopup confirmationPopupPrefab;

    [SerializeField]
    private SpriteFontText roleLabel;

    [SerializeField]
    private GameObject emptyLabel;

    [SerializeField]
    private Button backButton;

    [SerializeField]
    private Button newMapButton;

    [SerializeField]
    private string mainMenuScene = "MainMenu";

    [SerializeField]
    private string builderScene = "BuilderMode";

    [SerializeField]
    private string crawlerScene = "CrawlerMode";

    /// <summary>
    /// Gets the role this browser shows maps for.
    /// </summary>
    public MenuRole Role => PlayerProfile.Role;

    /// <summary>
    /// Starts the map. The farmer plays it in the crawler, and the wizard
    /// opens it in the builder.
    /// </summary>
    /// <param name="map">The map to play.</param>
    public void Play(MapDefinition map)
    {
        if (map == null)
        {
            return;
        }

        if (this.Role == MenuRole.Wizard)
        {
            this.Edit(map);

            return;
        }

        MapSession.Current = map;
        MapSession.CameFromMapList = true;

        BuilderLoadingOverlay.Run(this.LoadCrawler(this.crawlerScene));
    }

    /// <summary>
    /// Opens the map in the builder.
    /// </summary>
    /// <param name="map">The map to edit.</param>
    public void Edit(MapDefinition map)
    {
        if (map == null || !map.IsEditable)
        {
            return;
        }

        MapSession.Current = map;
        MapSession.CameFromMapList = false;

        SceneManager.LoadScene(this.builderScene);
    }

    /// <summary>
    /// Creates a new empty map and opens it in the builder.
    /// </summary>
    public void CreateMap()
    {
        MapSession.Current = MapStore.Create(this.NextUntitledName());
        MapSession.CameFromMapList = false;

        SceneManager.LoadScene(this.builderScene);
    }

    /// <summary>
    /// Gives a map another name and shows the new list.
    /// </summary>
    /// <param name="map">The map to rename.</param>
    /// <param name="newName">The new name.</param>
    /// <returns>True when the name was stored.</returns>
    public bool TryRename(MapDefinition map, string newName)
    {
        if (map == null)
        {
            return false;
        }

        if (!MapStore.IsNameValid(newName, out string error))
        {
            WarningManager.Warn(error);

            return false;
        }

        if (!MapStore.Rename(map, newName))
        {
            WarningManager.Warn("The map could not be renamed.");

            return false;
        }

        this.BuildRows();

        return true;
    }

    /// <summary>
    /// Gives a map another description and shows the new list.
    /// </summary>
    /// <param name="map">The map to change.</param>
    /// <param name="description">The new description.</param>
    /// <returns>True when the description was stored.</returns>
    public bool TrySetDescription(MapDefinition map, string description)
    {
        if (map == null || !MapStore.SetDescription(map, description))
        {
            return false;
        }

        this.BuildRows();

        return true;
    }

    /// <summary>
    /// Gives a map a new picture and shows the new list.
    /// </summary>
    /// <param name="map">The map to change.</param>
    /// <param name="path">The image file to use.</param>
    /// <returns>True when the picture was stored.</returns>
    public bool TrySetPicture(MapDefinition map, string path)
    {
        if (map == null || !MapStore.SetPicture(map, path))
        {
            return false;
        }

        this.BuildRows();

        return true;
    }

    /// <summary>
    /// Asks for confirmation, then deletes the map and shows the new list.
    /// </summary>
    /// <param name="map">The map to delete.</param>
    public void Delete(MapDefinition map)
    {
        if (map == null || !map.IsEditable)
        {
            return;
        }

        ConfirmationPopup.Show(
            this.confirmationPopupPrefab,
            $"Delete map '{map.Name}'? You cannot undo this.",
            () => this.DeleteConfirmed(map));
    }

    /// <summary>
    /// Returns to the main menu.
    /// </summary>
    public void Back()
    {
        SceneManager.LoadScene(this.mainMenuScene);
    }

    private void Awake()
    {
        this.Wire(this.backButton, this.Back);
        this.Wire(this.newMapButton, this.CreateMap);
    }

    private void OnEnable()
    {
        MapStore.Refresh();

        this.BuildRows();
    }

    /// <summary>
    /// Deletes a map after the player confirmed it, and shows the new list.
    /// </summary>
    /// <param name="map">The map to delete.</param>
    private void DeleteConfirmed(MapDefinition map)
    {
        if (map == null)
        {
            return;
        }

        MapStore.Delete(map);

        if (MapSession.Current == map)
        {
            MapSession.Current = null;
        }

        this.BuildRows();
    }

    /// <summary>
    /// Points a button at one method of this browser.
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
    /// Gets a name for a new map that is not used yet.
    /// </summary>
    /// <returns>The name.</returns>
    private string NextUntitledName()
    {
        const string BaseName = "Untitled map";

        bool taken = false;

        foreach (MapDefinition map in MapStore.All)
        {
            if (map.Name == BaseName)
            {
                taken = true;
                break;
            }
        }

        if (!taken)
        {
            return BaseName;
        }

        for (int number = 2; number < 1000; number++)
        {
            string name = $"{BaseName} {number}";
            taken = false;

            foreach (MapDefinition map in MapStore.All)
            {
                if (map.Name == name)
                {
                    taken = true;
                    break;
                }
            }

            if (!taken)
            {
                return name;
            }
        }

        return BaseName;
    }

    /// <summary>
    /// Loads the crawler scene and then the map, so the map is ready when the
    /// loading screen goes away.
    /// </summary>
    /// <param name="crawlerScene">The crawler scene to load.</param>
    /// <returns>The coroutine enumerator.</returns>
    private IEnumerator LoadCrawler(string crawlerScene)
    {
        BuilderLoadingOverlay.Show();

        yield return null;

        AsyncOperation operation = SceneManager.LoadSceneAsync(crawlerScene);

        while (!operation.isDone)
        {
            BuilderLoadingOverlay.SetProgress(operation.progress);

            yield return null;
        }

        yield return null;

        SaveManager.LoadMap(MapSession.Current);

        BuilderLoadingOverlay.Hide();
    }

    /// <summary>
    /// Removes the old rows and adds a row for every map of this role.
    /// </summary>
    private void BuildRows()
    {
        foreach (MapEntryUI row in this.rows)
        {
            if (row != null)
            {
                row.gameObject.SetActive(false);

                Destroy(row.gameObject);
            }
        }

        this.rows.Clear();

        if (this.content == null || this.rowPrefab == null)
        {
            Debug.LogWarning("Map browser: assign the content and the row prefab.");

            return;
        }

        if (this.roleLabel != null)
        {
            this.roleLabel.SetText(
                this.Role == MenuRole.Wizard ? "WIZARD MAPS" : "FARMER MAPS");
        }

        if (this.newMapButton != null)
        {
            this.newMapButton.gameObject.SetActive(this.Role == MenuRole.Wizard);
        }

        int shown = 0;

        foreach (MapDefinition map in MapStore.All)
        {
            if (this.Role == MenuRole.Wizard && !map.IsEditable)
            {
                continue;
            }

            MapEntryUI row = Instantiate(this.rowPrefab, this.content);

            row.Bind(map, this, this.GetRowBackground(shown));

            this.rows.Add(row);

            shown++;
        }

        if (this.emptyLabel != null)
        {
            this.emptyLabel.SetActive(shown == 0);
        }
    }

    /// <summary>
    /// Gets the background sprite for one row, cycling through the assigned
    /// sprites.
    /// </summary>
    /// <param name="index">The row index, starting at zero.</param>
    /// <returns>The sprite to use, or null when no sprite is assigned.</returns>
    private Sprite GetRowBackground(int index)
    {
        if (this.rowBackgroundSprites == null || this.rowBackgroundSprites.Length == 0)
        {
            return null;
        }

        return this.rowBackgroundSprites[index % this.rowBackgroundSprites.Length];
    }
}
