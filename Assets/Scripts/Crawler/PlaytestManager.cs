using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

/// <summary>
/// Manages playtesting and restores the builder state after returning
/// from crawler mode.
/// </summary>
public class PlaytestManager : MonoBehaviour
{
    private static PlaytestManager instance;

    private MapDefinition currentMap;

    private BuilderState storedBuilderState;

    private TileEditorController tileEditorController;
    private EntityEditorController entityEditorController;
    private InventoryController inventoryController;

    /// <summary>
    /// Whether a scene change to or from the crawler is already running, so a
    /// second click does not start a second load.
    /// </summary>
    private bool isLoadingScene;

    /// <summary>
    /// Gets the instance of the PlaytestManager.
    /// </summary>
    public static PlaytestManager Instance
    {
        get => instance;
        private set => instance = value;
    }

    /// <summary>
    /// Gets or sets the map that is being played or edited.
    /// </summary>
    public MapDefinition CurrentMap
    {
        get => this.currentMap;
        set => this.currentMap = value;
    }

    /// <summary>
    /// Destroys the playtest manager that is kept alive across scenes, so it
    /// does not stay in a menu scene.
    /// </summary>
    public static void DestroyInstance()
    {
        if (instance == null)
        {
            return;
        }

        Destroy(instance.gameObject);
        instance = null;
    }

    /// <summary>
    /// Validates the map, saves it, captures the builder state,
    /// and starts the crawler scene.
    /// </summary>
    public void PlayTest()
    {
        if (this.isLoadingScene)
        {
            return;
        }

        try
        {
            this.VerifyMap();

            this.currentMap = MapSession.Current;

            SaveManager.SaveBuilderMap(this.currentMap);

            this.StoreBuilder();

            this.StartCrawler();
        }
        catch (PlaytestException exception)
        {
            Debug.LogError(exception);

            foreach (string error in exception.Errors)
            {
                WarningManager.Warn(error);
            }
        }
    }

    /// <summary>
    /// Returns to builder mode.
    /// </summary>
    public void StopPlaytest()
    {
        this.StartBuilderLoad();
    }

    /// <summary>
    /// Returns to builder mode, using the current camera position.
    /// </summary>
    public void EditHere()
    {
        if (this.isLoadingScene)
        {
            return;
        }

        if (Camera.main != null)
        {
            this.storedBuilderState.CameraPosition =
                Camera.main.transform.position;
        }

        this.StartBuilderLoad();
    }

    /// <summary>
    /// Starts crawler mode and shows the loading screen while it is built.
    /// </summary>
    public void StartCrawler()
    {
        if (this.isLoadingScene)
        {
            return;
        }

        this.isLoadingScene = true;

        BuilderLoadingOverlay.Show();

        this.StartCoroutine(this.LoadCrawlerAsync());
    }

    private static IEnumerable<BuilderEntity> EnumerateReferences(object value)
    {
        if (value is BuilderEntity single)
        {
            yield return single;
        }
        else if (value is IList list)
        {
            foreach (object item in list)
            {
                if (item is BuilderEntity builderEntity)
                {
                    yield return builderEntity;
                }
            }
        }
    }

    private static bool IsPrefabOfType<T>(BuilderEntity entity)
        where T : Component
    {
        if (entity == null || entity.PrefabID == null)
        {
            return false;
        }

        GameObject prefab = SaveRegistry.GetPrefab(entity.PrefabID);

        return prefab != null && prefab.GetComponent<T>() != null;
    }

    /// <summary>
    /// Captures the builder camera, editor, and inventory state.
    /// </summary>
    private void StoreBuilder()
    {
        Camera cam = Camera.main;

        this.tileEditorController =
            FindAnyObjectByType<TileEditorController>();

        this.entityEditorController =
            FindAnyObjectByType<EntityEditorController>();

        this.inventoryController =
            FindAnyObjectByType<InventoryController>();

        this.storedBuilderState = new BuilderState
        {
            CameraPosition = cam != null
                ? cam.transform.position
                : new Vector3(0, 0, -10),

            CameraSize = cam != null
                ? cam.orthographicSize
                : 5f,

            SelectedTile =
                this.tileEditorController?.SelectedTile,

            SelectedPrefab =
                this.entityEditorController?.SelectedPrefab,

            ActiveLayer =
                MapEditorManager.Instance.CurrentLayer,

            ActiveTool =
                MapEditorManager.Instance.CurrentTool,

            InventoryItems =
                this.inventoryController != null
                    ? this.inventoryController.GetSlotItems()
                    : null,

            InventorySizes =
                this.inventoryController != null
                    ? this.inventoryController.GetSlotInventorySizes()
                    : null,

            SelectedSlot =
                this.inventoryController != null
                    ? this.inventoryController.GetSelectedSlot()
                    : -1,
        };
    }

    /// <summary>
    /// Restores the builder map, camera, editor selections,
    /// toolbar contents, and active editor layer/tool.
    /// </summary>
    private void RestoreBuilder()
    {
        // Reacquire controllers because the previous scene was destroyed.
        this.tileEditorController =
            FindAnyObjectByType<TileEditorController>();

        this.entityEditorController =
            FindAnyObjectByType<EntityEditorController>();

        this.inventoryController =
            FindAnyObjectByType<InventoryController>();

        this.currentMap = MapSession.Current;

        MapEditorManager.Instance.CurrentMap = this.currentMap;

        SaveManager.LoadBuilderMap(this.currentMap);

        Camera cam = Camera.main;

        if (cam != null)
        {
            cam.transform.position =
                this.storedBuilderState.CameraPosition;

            cam.orthographicSize =
                this.storedBuilderState.CameraSize;
        }

        if (this.tileEditorController != null)
        {
            this.tileEditorController.SelectedTile =
                this.storedBuilderState.SelectedTile;
        }

        if (this.entityEditorController != null)
        {
            this.entityEditorController.SelectedPrefab =
                this.storedBuilderState.SelectedPrefab;
        }

        // Restore the toolbar after its scene objects have been recreated.
        if (this.inventoryController != null &&
            this.storedBuilderState.InventoryItems != null)
        {
            this.inventoryController.RestoreSlotItems(
                this.storedBuilderState.InventoryItems,
                this.storedBuilderState.InventorySizes,
                this.storedBuilderState.SelectedSlot);
        }

        switch (this.storedBuilderState.ActiveTool)
        {
            case EditorTool.Drag:
                MapEditorManager.Instance.SelectDrag();
                break;

            case EditorTool.Brush:
                MapEditorManager.Instance.SelectBrush();
                break;

            case EditorTool.Eraser:
                MapEditorManager.Instance.SelectEraser();
                break;

            case EditorTool.Selection:
                MapEditorManager.Instance.SelectSelection();
                break;
        }
    }

    /// <summary>
    /// Starts the return to the builder unless a scene change is already running,
    /// so a second click cannot start a second load and restore.
    /// </summary>
    private void StartBuilderLoad()
    {
        if (this.isLoadingScene)
        {
            return;
        }

        this.isLoadingScene = true;

        this.StartCoroutine(this.LoadBuilderAsync());
    }

    /// <summary>
    /// Loads the crawler scene and then loads the map into it, keeping the loading
    /// screen up until the map is ready.
    /// </summary>
    /// <returns>The coroutine enumerator.</returns>
    private IEnumerator LoadCrawlerAsync()
    {
        BuilderLoadingOverlay.Show();

        try
        {
            // Let the loading screen draw before the scene load takes over the frame.
            yield return null;

            AsyncOperation op =
                SceneManager.LoadSceneAsync("CrawlerMode");

            while (!op.isDone)
            {
                BuilderLoadingOverlay.SetProgress(op.progress);
                yield return null;
            }

            BuilderLoadingOverlay.SetProgress(1f);

            // The map is read in one go, so give the loading screen one more frame first.
            yield return null;

            SaveManager.LoadMap(MapSession.Current);
        }
        finally
        {
            // A load that fails must not leave the loading screen up, because
            // its backdrop blocks every click in the scene that follows.
            this.isLoadingScene = false;
            BuilderLoadingOverlay.Hide();
        }
    }

    /// <summary>
    /// Loads the builder scene, waits for its UI layout to settle, and then restores
    /// the stored builder state, keeping the loading screen up until it is ready.
    /// </summary>
    /// <returns>The coroutine enumerator.</returns>
    private IEnumerator LoadBuilderAsync()
    {
        // Leaving a playtest while the inventory is open would otherwise keep
        // the builder paused and every world UI hidden in the next playtest.
        Time.timeScale = 1f;
        EntityWorldUI.SetGlobalEnabled(true);

        BuilderLoadingOverlay.Show();

        try
        {
            // Let the loading screen draw before the scene load takes over the frame.
            yield return null;

            AsyncOperation op =
                SceneManager.LoadSceneAsync("BuilderMode");

            while (!op.isDone)
            {
                BuilderLoadingOverlay.SetProgress(op.progress);
                yield return null;
            }

            // Wait for scene Start methods to initialize.
            yield return null;
            yield return null;

            // Wait for Unity to finish calculating UI layout.
            Canvas.ForceUpdateCanvases();
            yield return new WaitForEndOfFrame();
            Canvas.ForceUpdateCanvases();

            BuilderLoadingOverlay.SetProgress(1f);

            // The map is read in one go, so give the loading screen one more frame first.
            yield return null;

            this.RestoreBuilder();

            // Allow restored UI changes to be laid out.
            yield return new WaitForEndOfFrame();
            Canvas.ForceUpdateCanvases();

            MapEditorManager.Instance.SetLayer(
                this.storedBuilderState.ActiveLayer);
        }
        finally
        {
            // A load that fails must not leave the loading screen up, because
            // its backdrop blocks every click in the scene that follows.
            this.isLoadingScene = false;
            BuilderLoadingOverlay.Hide();
        }
    }

    /// <summary>
    /// Validates the builder map and collects all problems found.
    /// </summary>
    /// <exception cref="PlaytestException">Thrown when the map has one or more errors.</exception>
    private void VerifyMap()
    {
        List<string> errors = new List<string>();

        int playerCount = 0;

        foreach (BuilderEntity entity in BuilderRegistry.GetAll())
        {
            if (entity.CompareTag("PlayerEntity"))
            {
                playerCount++;
            }
        }

        foreach (BuilderEntity entity in BuilderRegistry.GetAll())
        {
            if (entity.PrefabID != null &&
                SaveRegistry.GetPrefab(entity.PrefabID)
                    ?.GetComponent<ItemObject>() != null)
            {
                FieldInfo f = typeof(BuilderEntity).GetField("originalItem", BindingFlags.NonPublic | BindingFlags.Instance);

                Item item = f != null
                    ? (Item)f.GetValue(entity)
                    : null;

                if (item == null ||
                    string.IsNullOrEmpty(item.ItemID))
                {
                    errors.Add(
                        $"Item entity '{entity.PrefabID}' at " +
                        $"{GridPositionText.Format(entity.transform.position)} " +
                        "has no valid ItemID.");
                }
            }
        }

        if (playerCount == 0)
        {
            errors.Add(
                "Map must contain exactly one player spawn point. " +
                "Currently there are none.");
        }
        else if (playerCount > 1)
        {
            errors.Add(
                $"Map must contain exactly one player spawn point. " +
                $"Currently there are {playerCount}.");
        }

        this.VerifyAttributes(errors);
        this.VerifyEnemyHeads(errors);

        if (errors.Count > 0)
        {
            throw new PlaytestException(errors);
        }
    }

    /// <summary>
    /// Checks the reference counts of all fields marked with SaveFieldAttribute.
    /// </summary>
    /// <param name="errors">The list that validation errors are added to.</param>
    private void VerifyAttributes(List<string> errors)
    {
        foreach (BuilderEntity entity in BuilderRegistry.GetAll())
        {
            foreach (KeyValuePair<string, RuntimeEditableValue> entry in
                     entity.RuntimeEditableFields)
            {
                FieldInfo field = entry.Value?.Field;

                SaveFieldAttribute attribute =
                    field?.GetCustomAttribute<SaveFieldAttribute>();

                if (attribute == null)
                {
                    continue;
                }

                // Heads are checked by VerifyEnemyHeads, which names the enemy
                // and where it stands. Counting them here as well would report
                // the same missing head as a second, less useful warning.
                if (typeof(EnemyHead).IsAssignableFrom(field.FieldType))
                {
                    continue;
                }

                object value = entry.Value.Value;

                if (typeof(SaveableEntity).IsAssignableFrom(field.FieldType))
                {
                    this.VerifyReferenceCount(entity, field, attribute, value as SaveableEntity != null ? 1 : 0, errors);
                }
                else if (typeof(IList).IsAssignableFrom(field.FieldType))
                {
                    this.VerifyReferenceCount(entity, field, attribute, value is IList list ? list.Count : 0, errors);
                }
            }
        }
    }

    /// <summary>
    /// Adds an error if a field has fewer or more references than its attribute allows.
    /// </summary>
    /// <param name="entity">The entity that owns the field.</param>
    /// <param name="field">The field being checked.</param>
    /// <param name="attribute">The attribute holding the minimum and maximum reference counts.</param>
    /// <param name="referenceCount">The number of references the field currently holds.</param>
    /// <param name="errors">The list that validation errors are added to.</param>
    private void VerifyReferenceCount(
        BuilderEntity entity,
        FieldInfo field,
        SaveFieldAttribute attribute,
        int referenceCount,
        List<string> errors)
    {
        if (referenceCount < attribute.MinReferences)
        {
            errors.Add(
                $"Entity '{entity.name}' requires at least " +
                $"{attribute.MinReferences} reference(s) for " +
                $"'{field.Name}', but has {referenceCount}.");
        }

        if (attribute.MaxReferences >= 0 &&
            referenceCount > attribute.MaxReferences)
        {
            errors.Add(
                $"Entity '{entity.name}' allows at most " +
                $"{attribute.MaxReferences} reference(s) for " +
                $"'{field.Name}', but has {referenceCount}.");
        }
    }

    /// <summary>
    /// Checks that every enemy has a head, and that every head is consumed
    /// by exactly one enemy body.
    /// </summary>
    /// <param name="errors">The list that validation errors are added to.</param>
    private void VerifyEnemyHeads(List<string> errors)
    {
        Dictionary<BuilderEntity, List<BuilderEntity>> consumers =
            new Dictionary<BuilderEntity, List<BuilderEntity>>();

        foreach (BuilderEntity entity in BuilderRegistry.GetAll())
        {
            bool isEnemy = IsPrefabOfType<EnemyBody>(entity);
            bool hasHead = false;

            foreach (RuntimeEditableValue editable in
                     entity.RuntimeEditableFields.Values)
            {
                FieldInfo field = editable?.Field;

                if (field == null ||
                    !typeof(EnemyHead).IsAssignableFrom(field.FieldType))
                {
                    continue;
                }

                SaveFieldAttribute attribute =
                    field.GetCustomAttribute<SaveFieldAttribute>();

                if (attribute == null)
                {
                    continue;
                }

                foreach (BuilderEntity target in
                         EnumerateReferences(editable.Value))
                {
                    if (!IsPrefabOfType<EnemyHead>(target))
                    {
                        continue;
                    }

                    hasHead = true;

                    if (attribute.ReferenceMode == ReferenceMode.Consuming)
                    {
                        if (!consumers.TryGetValue(target, out var owners))
                        {
                            owners = new List<BuilderEntity>();
                            consumers[target] = owners;
                        }

                        owners.Add(entity);
                    }
                }
            }

            if (isEnemy && !hasHead)
            {
                errors.Add(
                    $"Enemy '{entity.name}' at " +
                    $"{GridPositionText.Format(entity.transform.position)} " +
                    "has no head assigned.");
            }
        }

        foreach (BuilderEntity head in BuilderRegistry.GetAll())
        {
            if (!IsPrefabOfType<EnemyHead>(head))
            {
                continue;
            }

            if (!consumers.TryGetValue(head, out var owners) ||
                owners.Count == 0)
            {
                errors.Add(
                    $"Head '{head.name}' at " +
                    $"{GridPositionText.Format(head.transform.position)} " +
                    "is not consumed by any enemy.");
                continue;
            }

            foreach (BuilderEntity owner in owners)
            {
                if (!IsPrefabOfType<EnemyBody>(owner))
                {
                    errors.Add(
                        $"Head '{head.name}' at " +
                        $"{GridPositionText.Format(head.transform.position)} " +
                        $"is consumed by '{owner.name}', which is not an enemy body.");
                }
            }

            if (owners.Count > 1)
            {
                errors.Add(
                    $"Head '{head.name}' at " +
                    $"{GridPositionText.Format(head.transform.position)} " +
                    $"is consumed by {owners.Count} entities; it must be exactly one.");
            }
        }
    }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(this.gameObject);
            return;
        }

        instance = this;
    }

    private void Start()
    {
        if (instance != this)
        {
            return;
        }

        DontDestroyOnLoad(this.gameObject);

        this.storedBuilderState = new BuilderState
        {
            CameraPosition = new Vector3(0, 0, -10),
            CameraSize = 5f,
            ActiveLayer = EditLayer.Foreground,
            ActiveTool = EditorTool.Drag,
            SelectedSlot = -1,
        };

        // Capture the initial scene's controllers.
        this.tileEditorController =
            FindAnyObjectByType<TileEditorController>();

        this.entityEditorController =
            FindAnyObjectByType<EntityEditorController>();

        this.inventoryController =
            FindAnyObjectByType<InventoryController>();

        this.RestoreBuilder();
    }

    private struct BuilderState
    {
        public Vector3 CameraPosition;
        public float CameraSize;

        public TileBase SelectedTile;
        public GameObject SelectedPrefab;

        public EditLayer ActiveLayer;
        public EditorTool ActiveTool;

        public InventoryItem[] InventoryItems;
        public Vector2[] InventorySizes;
        public int SelectedSlot;
    }
}
