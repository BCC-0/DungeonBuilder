using UnityEngine;

/// <summary>
/// Controls entity placement, movement, and deletion in the foreground layer.
/// </summary>
public class EntityEditorController : EditorControllerBase
{
    [SerializeField]
    private GameObject selectedPrefab;

    private Transform entityParent;
    private InventoryController inventory;

    /// <summary>
    /// Gets or sets the currently selected prefab for placement.
    /// </summary>
    public GameObject SelectedPrefab
    {
        get => this.selectedPrefab;
        set => this.selectedPrefab = value;
    }

    /// <summary>
    /// Executes entity editing logic based on the resolved editor action.
    /// </summary>
    /// <param name="tool">The active editor tool.</param>
    protected override void OnApplyTool(EditorTool tool)
    {
        EditorAction action = this.GetAction(tool);

        switch (action)
        {
            case EditorAction.Paint:
                this.TryPlace();
                break;

            case EditorAction.Erase:
                this.TryErase();
                break;
        }
    }

    /// <summary>
    /// Everything placed or erased during one stroke becomes one undo step.
    /// </summary>
    protected override void OnStrokeBegin()
    {
        if (MapEditorManager.Instance != null)
        {
            MapEditorManager.Instance.BeginTransaction();
        }
    }

    /// <summary>
    /// Closes the group of the stroke.
    /// </summary>
    protected override void OnStrokeEnd()
    {
        if (MapEditorManager.Instance != null)
        {
            MapEditorManager.Instance.EndTransaction();
        }
    }

    /// <summary>
    /// Picks the entity whose sprite bounds contain the pointer into the toolbar.
    /// </summary>
    protected override void OnPick()
    {
        if (this.inventory == null)
        {
            return;
        }

        foreach (BuilderEntity buildEntity in BuilderRegistry.GetAll())
        {
            if (!buildEntity.ExistsInWorld)
            {
                continue;
            }

            SpriteRenderer spriteRenderer = buildEntity.GetComponent<SpriteRenderer>();

            if (spriteRenderer == null)
            {
                continue;
            }

            Bounds bounds = spriteRenderer.bounds;

            bool containsPointer =
                this.CurrentPos.x >= bounds.min.x &&
                this.CurrentPos.x <= bounds.max.x &&
                this.CurrentPos.y >= bounds.min.y &&
                this.CurrentPos.y <= bounds.max.y;

            if (containsPointer)
            {
                Vector3 screenPos =
                    Camera.main.WorldToScreenPoint(this.CurrentPos);

                this.inventory.PickPrefab(buildEntity.PrefabID, screenPos);

                return;
            }
        }
    }

    private void Start()
    {
        this.entityParent = GameObject.FindWithTag("Entity parent").transform;
        this.SelectionManager = FindAnyObjectByType<EntitySelectionManager>();
        this.inventory = FindAnyObjectByType<InventoryController>();
    }

    /// <summary>
    /// Attempts to place a new entity at the pointer position.
    /// </summary>
    private void TryPlace()
    {
        if (this.selectedPrefab == null)
        {
            return;
        }

        Vector3 snappedPos = new Vector3(
            Mathf.Floor(this.CurrentPos.x + 0.5f),
            Mathf.Floor(this.CurrentPos.y),
            0f);

        foreach (BuilderEntity buildEntity in BuilderRegistry.GetAll())
        {
            if (buildEntity.ExistsInWorld && Vector3.Distance(buildEntity.transform.position, snappedPos) < 0.1f)
            {
                return;
            }
        }

        PrefabIdentity identity = this.selectedPrefab.GetComponent<PrefabIdentity>();
        if (identity == null)
        {
            return;
        }

        GameObject go = new GameObject(identity.PrefabID);
        go.transform.position = snappedPos;
        go.transform.SetParent(this.entityParent);

        BuilderEntity builder =
            BuilderEntityFactory.AddTo(go, identity.PrefabID);
        builder.Initialize(identity.PrefabID);

        if (MapEditorManager.Instance != null)
        {
            MapEditorManager.Instance.RegisterAction(
                EntityPresenceAction.Placed(builder));
        }
    }

    /// <summary>
    /// Attempts to erase an entity whose sprite bounds contain the pointer position.
    /// The entity is deactivated instead of destroyed, so the erase can be undone.
    /// </summary>
    private void TryErase()
    {
        foreach (BuilderEntity buildEntity in BuilderRegistry.GetAll())
        {
            if (!buildEntity.ExistsInWorld)
            {
                continue;
            }

            SpriteRenderer spriteRenderer = buildEntity.GetComponent<SpriteRenderer>();

            if (spriteRenderer == null)
            {
                continue;
            }

            Bounds bounds = spriteRenderer.bounds;

            bool containsPointer =
                this.CurrentPos.x >= bounds.min.x &&
                this.CurrentPos.x <= bounds.max.x &&
                this.CurrentPos.y >= bounds.min.y &&
                this.CurrentPos.y <= bounds.max.y;

            if (containsPointer)
            {
                EntityPresenceAction deletion =
                    EntityPresenceAction.DeleteNow(
                        new SaveableEntity[] { buildEntity });

                if (MapEditorManager.Instance != null)
                {
                    MapEditorManager.Instance.RegisterAction(deletion);
                }

                return;
            }
        }
    }
}
