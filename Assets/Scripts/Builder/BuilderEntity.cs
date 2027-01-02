using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;

/// <summary>
/// A light-weight replacement of the actual entity behaviour.
/// </summary>
public class BuilderEntity : SaveableEntity
{
    private readonly Dictionary<string, RuntimeEditableValue> runtimeEditableFields =
        new Dictionary<string, RuntimeEditableValue>();

    /// <summary>
    /// The renderer that draws the consumed head on an enemy body. It lives on
    /// a child object that is created in code.
    /// </summary>
    private SpriteRenderer headSpriteRenderer;

    private Item originalItem;

    private bool isEnemyBody;
    private Vector3 headDownPosition;

    private bool isDoor;
    private Door doorSource;

    private bool isChest;
    private Chest chestSource;

    private bool isPuzzleElement;

    private bool isWall;
    private SpriteRenderer wallOverlayRenderer;
    private float wallCellSize = 1f;
    private Vector2Int wallCell;
    private bool wallRegistered;
    private bool rotateWallBase;
    private SpriteRenderer wallBaseRenderer;

    private Sprite wallCornerSprite;
    private Sprite wallInnerCornerSprite;
    private Sprite wallBaseSprite;

    /// <summary>
    /// Gets the ID of the entity's prefab.
    /// </summary>
    public string PrefabID { get; private set; }

    /// <summary>
    /// Gets the editable fields on this entity.
    /// </summary>
    public IReadOnlyDictionary<string, RuntimeEditableValue> RuntimeEditableFields => this.runtimeEditableFields;

    /// <summary>
    /// Initializes the builder entity.
    /// </summary>
    /// <param name="prefabID">The id of the actual entity.</param>
    public void Initialize(string prefabID)
    {
        this.PrefabID = prefabID;

        this.runtimeEditableFields.Clear();

        PrefabIdentity identity = this.GetComponent<PrefabIdentity>();

        if (identity != null)
        {
            identity.PrefabID = prefabID;
        }

        GameObject prefab = SaveRegistry.GetPrefab(prefabID);

        if (prefab == null)
        {
            Debug.LogError(
                $"Prefab not found for ID: {prefabID}");

            return;
        }

        this.gameObject.tag = prefab.tag;

        SaveableEntity source = prefab.GetComponent<SaveableEntity>();

        if (source != null)
        {
            this.InitializeSourceData(source);
        }

        this.CopyRenderer(prefab);
        this.CopySelectionOutline(prefab);
        this.DisableOtherBehaviours();

        if (this.isDoor)
        {
            this.RefreshDoorVisual();
        }

        if (this.isChest)
        {
            this.RefreshChestVisual();
        }
    }

    /// <summary>
    /// Tries to get a given editable field.
    /// </summary>
    /// <param name="fieldName">The name of the field to get.</param>
    /// <param name="editableValue">The value to get.</param>
    /// <returns>A value indicating whether this action was succesful.</returns>
    public bool TryGetRuntimeEditableField(
        string fieldName,
        out RuntimeEditableValue editableValue)
    {
        return this.runtimeEditableFields.TryGetValue(
            fieldName,
            out editableValue);
    }

    /// <summary>
    /// Sets an editable field.
    /// </summary>
    /// <param name="fieldName">The name of the field to edit.</param>
    /// <param name="value">The value to set.</param>
    public void SetRuntimeEditableValue(
        string fieldName,
        object value)
    {
        if (!this.runtimeEditableFields.TryGetValue(
                fieldName,
                out RuntimeEditableValue editableValue))
        {
            return;
        }

        if (editableValue == null ||
            editableValue.Field == null)
        {
            return;
        }

        Type fieldType =
            editableValue.Field.FieldType;

        bool fitsFieldType =
            value == null ||
            fieldType.IsInstanceOfType(value);

        bool isEntityProxy =
            value is BuilderEntity &&
            typeof(SaveableEntity).IsAssignableFrom(fieldType);

        bool isProxyList =
            value is List<SaveableEntity> &&
            IsEntityList(fieldType);

        if (!fitsFieldType &&
            !isEntityProxy &&
            !isProxyList)
        {
            return;
        }

        editableValue.Value = value;

        if (this.isWall)
        {
            this.RefreshWallSprite();
        }

        if (this.isDoor)
        {
            this.RefreshDoorVisual();
        }

        if (fitsFieldType &&
            this.originalItem != null &&
            Attribute.IsDefined(
                editableValue.Field,
                typeof(RuntimeEditableAttribute)) &&
            editableValue.Field.DeclaringType != null &&
            editableValue.Field.DeclaringType.IsAssignableFrom(
                this.originalItem.GetType()))
        {
            editableValue.Field.SetValue(
                this.originalItem,
                value);
        }
    }

    /// <summary>
    /// Gets the editable field's value.
    /// </summary>
    /// <param name="fieldName">The name of the field to get.</param>
    /// <returns>The found value.</returns>
    public object GetRuntimeEditableValue(string fieldName)
    {
        if (!this.runtimeEditableFields.TryGetValue(
                fieldName,
                out RuntimeEditableValue editableValue))
        {
            return null;
        }

        return editableValue.Value;
    }

    /// <summary>
    /// Writes the entity to the map file.
    /// </summary>
    /// <param name="writer">The writer to use.</param>
    /// <exception cref="InvalidOperationException">The exception that can be found.</exception>
    public override void Write(BinaryWriter writer)
    {
        this.WriteTransformData(writer);

        List<KeyValuePair<string, RuntimeEditableValue>> fieldsToSave =
            new List<KeyValuePair<string, RuntimeEditableValue>>();

        foreach (KeyValuePair<string, RuntimeEditableValue> entry in
                 this.runtimeEditableFields)
        {
            RuntimeEditableValue editableValue =
                entry.Value;

            if (editableValue == null ||
                editableValue.Field == null)
            {
                continue;
            }

            if (!Attribute.IsDefined(
                    editableValue.Field,
                    typeof(SaveFieldAttribute)))
            {
                continue;
            }

            fieldsToSave.Add(entry);
        }

        writer.Write(fieldsToSave.Count);

        foreach (KeyValuePair<string, RuntimeEditableValue> entry in
                 fieldsToSave)
        {
            RuntimeEditableValue editableValue =
                entry.Value;

            writer.Write(entry.Key);

            this.WriteValue(
                writer,
                editableValue.Field.FieldType,
                editableValue.Value);
        }

        if (this.originalItem != null)
        {
            if (string.IsNullOrEmpty(
                    this.originalItem.ItemID))
            {
                throw new InvalidOperationException(
                    $"Cannot save: BuilderEntity for prefab " +
                    $"'{this.PrefabID}' has an originalItem with no " +
                    $"ItemID. Fix the asset before saving.");
            }

            writer.Write(this.originalItem.ItemID);
            this.originalItem.WriteRuntimeFields(writer);
        }
    }

    /// <summary>
    /// Reads the entity from the map file.
    /// </summary>
    /// <param name="reader">The reader to use.</param>
    public override void Read(BinaryReader reader)
    {
        this.ReadTransformData(reader);

        this.runtimeEditableFields.Clear();
        this.ClearPendingReferences();

        int fieldCount =
            reader.ReadInt32();

        for (int i = 0; i < fieldCount; i++)
        {
            string fieldName =
                reader.ReadString();

            FieldInfo field =
                this.FindSourceField(
                    fieldName);

            if (field != null)
            {
                object value =
                    this.ReadFieldValue(
                        reader,
                        field,
                        fieldName);

                if (this.IsSourceSaveFieldVisible(field))
                {
                    this.runtimeEditableFields[fieldName] =
                        new RuntimeEditableValue(
                            field,
                            value);
                }
            }
            else
            {
                Debug.LogWarning(
                    $"BuilderEntity: could not resolve source field " +
                    $"'{fieldName}' for prefab '{this.PrefabID}'. " +
                    $"Save data may be corrupted from this point.");
            }
        }

        if (this.originalItem != null)
        {
            string itemID =
                reader.ReadString();

            Item def =
                ItemLibrary.GetItemByIDGlobal(itemID);

            if (def == null)
            {
                Debug.LogError(
                    $"BuilderEntity: could not find Item " +
                    $"with ID '{itemID}'.");

                return;
            }

            Item copy =
                Instantiate(def);

            copy.name =
                def.name + "_RuntimeCopy";

            copy.ReadRuntimeFields(reader);

            this.originalItem = copy;

            this.CopyRuntimeEditableFields(
                this.originalItem);
        }

        if (this.isDoor)
        {
            this.RefreshDoorVisual();
        }
    }

    /// <summary>
    /// Immediately refreshes this builder wall's grid registration after its
    /// position changes. This only updates the builder wall grid.
    /// </summary>
    public void RefreshWallPosition()
    {
        if (!this.isWall)
        {
            return;
        }

        this.UpdateWallCell();
    }

    /// <summary>
    /// Gets the consumed head that belongs to this enemy body.
    /// </summary>
    /// <returns>The consumed head, or null when there is none.</returns>
    public BuilderEntity GetConsumedHead()
    {
        return this.FindConsumedHead();
    }

    /// <summary>
    /// Checks whether this builder entity is a puzzle element that triggers the
    /// given entity.
    /// </summary>
    /// <param name="target">The entity to check.</param>
    /// <returns>True when this builder entity triggers the target.</returns>
    public bool Triggers(SaveableEntity target)
    {
        if (!this.isPuzzleElement || target == null)
        {
            return false;
        }

        object value =
            this.GetRuntimeEditableValue(
                PuzzleElement.TriggeredObjectsFieldName);

        return value is IList targets &&
               targets.Contains(target);
    }

    /// <summary>
    /// Registers this builder entity and disables the entities behaviour.
    /// </summary>
    protected override void Awake()
    {
        base.Awake();

        BuilderRegistry.Register(this);

        foreach (MonoBehaviour mb in this.GetComponents<MonoBehaviour>())
        {
            if (mb != this)
            {
                mb.enabled = false;
            }
        }
    }

    /// <summary>
    /// Builder entities are not known to the SaveManager, so referenced
    /// entities are looked up among the builder entities.
    /// </summary>
    /// <param name="id">The id to look for.</param>
    /// <returns>The builder entity, or null when it does not exist.</returns>
    protected override SaveableEntity FindEntityByID(string id)
    {
        foreach (BuilderEntity candidate in
                 FindObjectsByType<BuilderEntity>())
        {
            if (candidate != null &&
                candidate != this &&
                candidate.GetUniqueID() == id)
            {
                return candidate;
            }
        }

        return null;
    }

    /// <summary>
    /// A list of builder proxies cannot be a List of the real type.
    /// </summary>
    /// <param name="listType">The type of the field.</param>
    /// <returns>An empty list of entities.</returns>
    protected override IList CreateReferenceList(Type listType)
    {
        return new List<SaveableEntity>();
    }

    /// <summary>
    /// Stores a resolved reference in the runtime editable values.
    /// </summary>
    /// <param name="pending">The reference that was resolved.</param>
    /// <param name="entity">The entity it points to.</param>
    /// <returns>True when the reference was stored.</returns>
    protected override bool AssignReference(
        PendingReference pending,
        SaveableEntity entity)
    {
        if (!this.runtimeEditableFields.TryGetValue(
                pending.Key,
                out RuntimeEditableValue editableValue) ||
            editableValue == null)
        {
            return false;
        }

        if (pending.Index < 0)
        {
            editableValue.Value = entity;
            return true;
        }

        if (editableValue.Value is List<SaveableEntity> list &&
            pending.Index < list.Count)
        {
            list[pending.Index] = entity;
            return true;
        }

        return false;
    }

    /// <summary>
    /// Removes references to a target except for the given field.
    /// </summary>
    /// <param name="target">The target to remove.</param>
    /// <param name="exceptField">The field to keep it in.</param>
    protected override void RemoveReferencesTo(
        SaveableEntity target,
        string exceptField)
    {
        foreach (KeyValuePair<string, RuntimeEditableValue> entry in
                 this.runtimeEditableFields)
        {
            if (entry.Key == exceptField ||
                entry.Value == null)
            {
                continue;
            }

            object value = entry.Value.Value;

            if (value is SaveableEntity single)
            {
                if (single == target)
                {
                    entry.Value.Value = null;
                }

                continue;
            }

            if (value is IList list)
            {
                for (int i = list.Count - 1; i >= 0; i--)
                {
                    if (list[i] as SaveableEntity == target)
                    {
                        list.RemoveAt(i);
                    }
                }
            }
        }
    }

    /// <summary>
    /// Applies world presence, then restores renderers that are controlled by other logic.
    /// </summary>
    /// <param name="exists">Whether this entity should exist in the world.</param>
    protected override void SetWorldPresence(bool exists)
    {
        base.SetWorldPresence(exists);

        if (!exists)
        {
            if (this.headSpriteRenderer != null)
            {
                this.headSpriteRenderer.enabled = false;
            }

            return;
        }

        this.HideSelectionOutline();

        if (this.isWall &&
            this.rotateWallBase &&
            this.wallBaseRenderer != null)
        {
            SpriteRenderer rootRenderer = this.GetComponent<SpriteRenderer>();

            if (rootRenderer != null)
            {
                rootRenderer.enabled = false;
            }
        }

        if (this.isEnemyBody)
        {
            this.UpdateHeadRenderer();
        }
    }

    private void InitializeSourceData(SaveableEntity source)
    {
        if (source is EnemyBody)
        {
            this.InitializeEnemyBody(source);
        }

        if (source is Wall wallSource)
        {
            this.InitializeWall(wallSource);
        }

        if (source is Door door)
        {
            this.isDoor = true;
            this.doorSource = door;
        }

        if (source is Chest chest)
        {
            this.isChest = true;
            this.chestSource = chest;
        }

        if (source is PuzzleElement)
        {
            this.isPuzzleElement = true;
        }

        if (source is ItemObject itemSource)
        {
            FieldInfo originalItemField =
                typeof(ItemObject).GetField(
                    "originalItem",
                    BindingFlags.NonPublic | BindingFlags.Instance);

            if (originalItemField != null)
            {
                this.originalItem =
                    (Item)originalItemField.GetValue(itemSource);
            }

            if (this.originalItem == null ||
                string.IsNullOrEmpty(this.originalItem.ItemID))
            {
                Debug.LogError(
                    $"BuilderEntity '{this.PrefabID}' failed to capture " +
                    $"a valid originalItem " +
                    $"(item={(this.originalItem == null ? "NULL" : this.originalItem.name)}, " +
                    $"ItemID='{this.originalItem?.ItemID}'). " +
                    $"This entity WILL corrupt the save stream.");
            }

            if (this.originalItem != null)
            {
                this.CopyRuntimeEditableFields(
                    this.originalItem);
            }

            this.CopySaveFields(source);

            return;
        }

        this.CopySaveFields(source);
    }

    private void InitializeEnemyBody(SaveableEntity source)
    {
        this.isEnemyBody = true;

        FieldInfo downPositionField =
            typeof(EnemyBody).GetField(
                "headDownPosition",
                BindingFlags.NonPublic | BindingFlags.Instance);

        if (downPositionField != null)
        {
            this.headDownPosition =
                (Vector3)downPositionField.GetValue(source);
        }
        else
        {
            Debug.LogWarning(
                $"BuilderEntity '{this.PrefabID}' could not read " +
                $"'headDownPosition' from EnemyBody.");
        }

        if (this.headSpriteRenderer == null)
        {
            GameObject headObject = new GameObject("HeadRenderer");
            headObject.transform.SetParent(this.transform, false);
            headObject.transform.localPosition = this.headDownPosition;

            this.headSpriteRenderer =
                headObject.AddComponent<SpriteRenderer>();

            this.headSpriteRenderer.enabled = false;
        }
    }

    private void InitializeWall(Wall source)
    {
        this.isWall = true;
        this.wallCellSize = source.CellSize;
        this.rotateWallBase = source.RotateSpriteWithOverlay;
        this.wallCornerSprite = source.CornerSprite;
        this.wallInnerCornerSprite = source.InnerCornerSprite;

        if (this.wallOverlayRenderer != null)
        {
            return;
        }

        SpriteRenderer prefabOverlay = source.OverlayRenderer;

        if (prefabOverlay == null)
        {
            Debug.LogWarning(
                $"BuilderEntity '{this.PrefabID}' has no overlay " +
                $"renderer on its Wall.");

            return;
        }

        GameObject overlayObject =
            Instantiate(
                prefabOverlay.gameObject,
                this.transform);

        overlayObject.name = prefabOverlay.gameObject.name;

        overlayObject.transform.localPosition =
            prefabOverlay.transform.localPosition;

        overlayObject.transform.localRotation =
            prefabOverlay.transform.localRotation;

        overlayObject.transform.localScale =
            prefabOverlay.transform.localScale;

        foreach (MonoBehaviour mb in
                 overlayObject.GetComponentsInChildren<MonoBehaviour>(true))
        {
            mb.enabled = false;
        }

        this.wallOverlayRenderer =
            overlayObject.GetComponent<SpriteRenderer>();

        this.wallOverlayRenderer.enabled = true;
        this.wallOverlayRenderer.sprite = null;
    }

    private void CopyRuntimeEditableFields(object source)
    {
        if (source == null)
        {
            return;
        }

        List<FieldInfo> sourceFields =
            this.GetAllFields(source.GetType());

        foreach (FieldInfo field in sourceFields)
        {
            if (!Attribute.IsDefined(
                    field,
                    typeof(RuntimeEditableAttribute)))
            {
                continue;
            }

            if (source is Item item &&
                !item.IsRuntimeFieldVisible(field.Name))
            {
                continue;
            }

            object value =
                this.CopyIfEntityList(
                    field,
                    field.GetValue(source));

            this.runtimeEditableFields[field.Name] =
                new RuntimeEditableValue(
                    field,
                    value);
        }
    }

    private void CopySaveFields(SaveableEntity source)
    {
        if (source == null)
        {
            return;
        }

        List<FieldInfo> sourceFields =
            this.GetAllFields(source.GetType());

        foreach (FieldInfo field in sourceFields)
        {
            if (!Attribute.IsDefined(
                    field,
                    typeof(SaveFieldAttribute)))
            {
                continue;
            }

            if (!source.IsSaveFieldVisible(field))
            {
                continue;
            }

            object value =
                this.CopyIfEntityList(
                    field,
                    field.GetValue(source));

            this.runtimeEditableFields[field.Name] =
                new RuntimeEditableValue(
                    field,
                    value);
        }
    }

    /// <summary>
    /// Gives every builder entity its own list, so entities made from the same
    /// prefab do not share one list instance with the prefab.
    /// </summary>
    /// <param name="field">The field the value belongs to.</param>
    /// <param name="value">The value read from the source.</param>
    /// <returns>A copy when the value is a list of entities, otherwise the value.</returns>
    private object CopyIfEntityList(FieldInfo field, object value)
    {
        if (IsEntityList(field.FieldType) &&
            value is IList original)
        {
            return new List<SaveableEntity>(
                original.Cast<SaveableEntity>());
        }

        return value;
    }

    private List<FieldInfo> GetAllFields(Type type)
    {
        List<FieldInfo> fields =
            new List<FieldInfo>();

        while (type != null)
        {
            fields.AddRange(
                type.GetFields(
                    BindingFlags.Instance |
                    BindingFlags.Public |
                    BindingFlags.NonPublic |
                    BindingFlags.DeclaredOnly));

            type = type.BaseType;
        }

        return fields;
    }

    private bool IsSourceSaveFieldVisible(FieldInfo field)
    {
        if (string.IsNullOrEmpty(this.PrefabID))
        {
            return true;
        }

        GameObject prefab = SaveRegistry.GetPrefab(this.PrefabID);
        SaveableEntity source = prefab != null
            ? prefab.GetComponent<SaveableEntity>()
            : null;

        return source == null || source.IsSaveFieldVisible(field);
    }

    private FieldInfo FindSourceField(string fieldName)
    {
        if (string.IsNullOrEmpty(this.PrefabID))
        {
            return null;
        }

        GameObject prefab =
            SaveRegistry.GetPrefab(this.PrefabID);

        if (prefab == null)
        {
            return null;
        }

        SaveableEntity source =
            prefab.GetComponent<SaveableEntity>();

        if (source == null)
        {
            return null;
        }

        List<FieldInfo> fields =
            this.GetAllFields(source.GetType());

        foreach (FieldInfo field in fields)
        {
            if (field.Name == fieldName &&
                Attribute.IsDefined(
                    field,
                    typeof(SaveFieldAttribute)))
            {
                return field;
            }
        }

        return null;
    }

    private void CopyRenderer(GameObject prefab)
    {
        SpriteRenderer prefabRenderer = prefab.GetComponent<SaveableEntity>().SpriteRenderer;

        if (prefabRenderer != null)
        {
            SpriteRenderer spriteRenderer = this.GetComponent<SpriteRenderer>();

            if (spriteRenderer == null)
            {
                spriteRenderer = this.gameObject.AddComponent<SpriteRenderer>();
            }

            spriteRenderer.sprite = prefabRenderer.sprite;

            spriteRenderer.color = prefabRenderer.color;

            spriteRenderer.sortingLayerID = prefabRenderer.sortingLayerID;

            spriteRenderer.sortingOrder = prefabRenderer.sortingOrder;
        }
        else
        {
            Debug.Log(
                $"BuilderEntity is invisible: {this.PrefabID} at " +
                GridPositionText.Format(this.transform.position));
        }
    }

    private void CopySelectionOutline(GameObject prefab)
    {
        Transform selectionOutline = prefab.transform.Find("SelectionOutline");

        if (selectionOutline == null)
        {
            return;
        }

        GameObject outline =
            Instantiate(
                selectionOutline.gameObject,
                this.transform);

        outline.name = selectionOutline.name;
    }

    private void DisableOtherBehaviours()
    {
        foreach (MonoBehaviour mb in
                 this.GetComponents<MonoBehaviour>())
        {
            if (mb != this &&
                !(mb is SaveableEntity))
            {
                mb.enabled = false;
            }
        }
    }

    /// <summary>
    /// Finds the head builder entity that this enemy body consumes.
    /// </summary>
    /// <returns>The consumed head, or null when there is none.</returns>
    private BuilderEntity FindConsumedHead()
    {
        foreach (RuntimeEditableValue editable in
                 this.runtimeEditableFields.Values)
        {
            FieldInfo field = editable?.Field;

            if (field == null ||
                !typeof(EnemyHead).IsAssignableFrom(field.FieldType))
            {
                continue;
            }

            SaveFieldAttribute attribute =
                field.GetCustomAttribute<SaveFieldAttribute>();

            if (attribute == null ||
                attribute.ReferenceMode != ReferenceMode.Consuming)
            {
                continue;
            }

            BuilderEntity head = editable.Value as BuilderEntity;

            if (head != null)
            {
                return head;
            }
        }

        return null;
    }

    /// <summary>
    /// Draws the consumed head on the child object at the down anchor
    /// position, one sorting order above this entity's own sprite, or hides
    /// it when no head is consumed or this body is consumed itself.
    /// </summary>
    private void UpdateHeadRenderer()
    {
        if (this.headSpriteRenderer == null)
        {
            return;
        }

        if (this.ConsumedBy != null)
        {
            this.headSpriteRenderer.enabled = false;
            this.HideHeadOutline();
            this.HideSelectionOutline();
            return;
        }

        BuilderEntity head = this.FindConsumedHead();

        SpriteRenderer headSource =
            head != null
                ? head.GetComponent<SpriteRenderer>()
                : null;

        if (headSource == null ||
            headSource.sprite == null)
        {
            this.headSpriteRenderer.enabled = false;
            this.HideHeadOutline();
            return;
        }

        SpriteRenderer bodyRenderer =
            this.GetComponent<SpriteRenderer>();

        this.headSpriteRenderer.transform.localPosition =
            this.headDownPosition;

        this.headSpriteRenderer.sprite = headSource.sprite;
        this.headSpriteRenderer.color = headSource.color;

        if (bodyRenderer != null)
        {
            this.headSpriteRenderer.sortingLayerID =
                bodyRenderer.sortingLayerID;

            this.headSpriteRenderer.sortingOrder =
                bodyRenderer.sortingOrder + 1;
        }
        else
        {
            this.headSpriteRenderer.sortingLayerID =
                headSource.sortingLayerID;

            this.headSpriteRenderer.sortingOrder =
                headSource.sortingOrder;
        }

        this.headSpriteRenderer.enabled = true;
    }


    /// <summary>
    /// Keeps this wall registered in the grid cell it is standing in, and
    /// updates the sprite of this wall and its neighbours when the cell changes.
    /// </summary>
    private void UpdateWallCell()
    {
        if (this.ConsumedBy != null)
        {
            this.UnregisterWall();
            return;
        }

        Vector2Int cell =
            WallGrid.ToCell(
                this.transform.position,
                this.wallCellSize);

        if (this.wallRegistered &&
            cell == this.wallCell)
        {
            return;
        }

        if (this.wallRegistered)
        {
            WallGrid.Builder.Unregister(this.wallCell, this);
            WallGrid.Builder.RefreshNeighbours(this.wallCell);
        }

        this.wallCell = cell;
        this.wallRegistered = true;

        WallGrid.Builder.Register(
            this.wallCell,
            this,
            this.RefreshWallSprite);

        this.RefreshWallSprite();

        WallGrid.Builder.RefreshNeighbours(this.wallCell);
    }

    /// <summary>
    /// Picks the overlay sprite and its rotation from the neighbouring walls
    /// and the chosen orientation.
    /// </summary>
    private void RefreshWallSprite()
    {
        WallSpriteSet spriteSet = WallSpriteSet.Instance;

        if (!this.wallRegistered ||
            spriteSet == null ||
            this.wallOverlayRenderer == null)
        {
            return;
        }

        WallOrientation orientation = this.GetWallOrientation();
        WallConnections connections = WallGrid.Builder.GetConnections(this.wallCell);
        WallCorners corners = WallGrid.Builder.GetCorners(this.wallCell);

        if (!spriteSet.TryGetOverlay(
                connections,
                corners,
                orientation,
                out Sprite sprite,
                out Quaternion rotation))
        {
            this.wallOverlayRenderer.sprite = null;
            return;
        }

        this.wallOverlayRenderer.sprite = sprite;
        this.wallOverlayRenderer.transform.localRotation = rotation;
        this.ApplyWallBaseRotation(
            spriteSet,
            orientation,
            rotation,
            connections,
            corners);
    }

    /// <summary>
    /// Rotates the base sprite together with the overlay when the wall prefab
    /// asks for it. On an outer or inner corner the matching corner sprite is
    /// used instead of the base sprite, when one is set. Inner corner sprites
    /// are used directly, without an additional 180-degree rotation. The
    /// sprite is moved to a child object the first time, so the root transform
    /// that is saved stays untouched.
    /// </summary>
    /// <param name="spriteSet">The sprites that pick the rotations.</param>
    /// <param name="orientation">The orientation chosen for this wall.</param>
    /// <param name="overlayRotation">The rotation that was chosen for the overlay.</param>
    /// <param name="connections">The sides that connect to another wall.</param>
    /// <param name="corners">The diagonals that contain a wall.</param>
    private void ApplyWallBaseRotation(
        WallSpriteSet spriteSet,
        WallOrientation orientation,
        Quaternion overlayRotation,
        WallConnections connections,
        WallCorners corners)
    {
        if (!this.rotateWallBase)
        {
            return;
        }

        SpriteRenderer rootRenderer =
            this.GetComponent<SpriteRenderer>();

        if (rootRenderer == null)
        {
            return;
        }

        if (this.wallBaseRenderer == null)
        {
            GameObject baseObject = new GameObject("WallBase");
            baseObject.transform.SetParent(this.transform, false);

            this.wallBaseRenderer =
                baseObject.AddComponent<SpriteRenderer>();

            this.wallBaseSprite = rootRenderer.sprite;
            this.wallBaseRenderer.color = rootRenderer.color;
            this.wallBaseRenderer.sortingLayerID = rootRenderer.sortingLayerID;
            this.wallBaseRenderer.sortingOrder = rootRenderer.sortingOrder;

            rootRenderer.enabled = false;
        }

        Quaternion rotation = overlayRotation;
        Sprite chosenSprite = this.wallBaseSprite;

        if (spriteSet.TryGetCornerRotation(
                connections,
                corners,
                orientation,
                out WallCornerKind kind,
                out Quaternion cornerRotation))
        {
            rotation = cornerRotation;

            if (kind == WallCornerKind.Outer &&
                this.wallCornerSprite != null)
            {
                chosenSprite = this.wallCornerSprite;
            }
            else if (kind == WallCornerKind.Inner &&
                     this.wallInnerCornerSprite != null)
            {
                chosenSprite = this.wallInnerCornerSprite;
            }
        }

        this.wallBaseRenderer.sprite = chosenSprite;

        Vector3 center =
            this.wallBaseRenderer.sprite != null
            ? this.wallBaseRenderer.sprite.bounds.center
            : Vector3.zero;

        this.wallBaseRenderer.transform.localRotation = rotation;
        this.wallBaseRenderer.transform.localPosition = center - (rotation * center);
    }

    /// <summary>
    /// Gets the orientation the player chose for this wall.
    /// </summary>
    /// <returns>The chosen orientation, or Down when none is set.</returns>
    private WallOrientation GetWallOrientation()
    {
        object value =
            this.GetRuntimeEditableValue(Wall.OrientationFieldName);

        return value is WallOrientation orientation
            ? orientation
            : WallOrientation.Down;
    }

    /// <summary>
    /// Gets the orientation the player chose for this door.
    /// </summary>
    /// <returns>The chosen orientation, or Up when none is set.</returns>
    private WallOrientation GetDoorOrientation()
    {
        object value =
            this.GetRuntimeEditableValue(Door.OrientationFieldName);

        return value is WallOrientation orientation
            ? orientation
            : WallOrientation.Up;
    }

    /// <summary>
    /// Updates the door preview for the chosen orientation and key setting.
    /// </summary>
    private void RefreshDoorVisual()
    {
        if (this.doorSource == null)
        {
            return;
        }

        SpriteRenderer renderer = this.GetComponent<SpriteRenderer>();

        if (renderer == null)
        {
            return;
        }

        bool requiresKey = true;

        object keyValue =
            this.GetRuntimeEditableValue(
                UnlockableEntity.RequiresKeyFieldName);

        if (keyValue is bool needsKey)
        {
            requiresKey = needsKey;
        }

        Sprite sprite =
            this.doorSource.GetPreviewSprite(
                this.GetDoorOrientation(),
                requiresKey);

        if (sprite != null)
        {
            renderer.sprite = sprite;
        }
    }

    /// <summary>
    /// Updates the chest preview for the key setting and the puzzle elements
    /// that trigger this chest.
    /// </summary>
    private void RefreshChestVisual()
    {
        if (this.chestSource == null)
        {
            return;
        }

        SpriteRenderer renderer = this.GetComponent<SpriteRenderer>();

        if (renderer == null)
        {
            return;
        }

        bool requiresKey = true;

        object keyValue =
            this.GetRuntimeEditableValue(
                UnlockableEntity.RequiresKeyFieldName);

        if (keyValue is bool needsKey)
        {
            requiresKey = needsKey;
        }

        bool wired =
            !requiresKey &&
            this.IsTriggeredByPuzzleElement();

        Sprite sprite =
            this.chestSource.GetPreviewSprite(
                requiresKey,
                wired);

        if (sprite != null &&
            renderer.sprite != sprite)
        {
            renderer.sprite = sprite;
        }
    }

    /// <summary>
    /// Finds out whether any puzzle element in the builder triggers this chest.
    /// </summary>
    /// <returns>True when a puzzle element triggers this chest.</returns>
    private bool IsTriggeredByPuzzleElement()
    {
        foreach (BuilderEntity entity in BuilderRegistry.GetAll())
        {
            if (entity != null && entity.Triggers(this))
            {
                return true;
            }
        }

        return false;
    }

    private void OnEnable()
    {
        if (this.isWall)
        {
            this.UpdateWallCell();
        }
    }

    private void UnregisterWall()
    {
        if (!this.wallRegistered)
        {
            return;
        }

        WallGrid.Builder.Unregister(this.wallCell, this);
        WallGrid.Builder.RefreshNeighbours(this.wallCell);
        this.wallRegistered = false;
    }

    private void Start()
    {
        if (this.HasPendingReferences)
        {
            this.OnFinishMapLoad();
        }
    }

    private void LateUpdate()
    {
        if (this.isEnemyBody)
        {
            this.UpdateHeadRenderer();
        }

        if (this.isWall)
        {
            this.UpdateWallCell();
        }

        if (this.isChest)
        {
            this.RefreshChestVisual();
        }
    }

    /// <inheritdoc/>
    protected override void OnDestroy()
    {
        base.OnDestroy();

        if (this.isEnemyBody)
        {
            BuilderEntity head = this.FindConsumedHead();

            if (head != null)
            {
                Destroy(head.gameObject);
            }
        }

        if (this.wallRegistered)
        {
            WallGrid.Builder.Unregister(this.wallCell, this);
            WallGrid.Builder.RefreshNeighbours(this.wallCell);
        }

        BuilderRegistry.Unregister(this);
    }

    private void HideHeadOutline()
    {
        EntitySelectionOutline outline =
            this.headSpriteRenderer
                .GetComponentInChildren<EntitySelectionOutline>(true);

        if (outline != null)
        {
            outline.HideSelection();
        }
    }

    private void OnDisable()
    {
        this.UnregisterWall();
    }

    private void HideSelectionOutline()
    {
        foreach (EntitySelectionOutline outline in
                 this.GetComponentsInChildren<EntitySelectionOutline>(true))
        {
            if (this.headSpriteRenderer != null &&
                outline.transform.IsChildOf(this.headSpriteRenderer.transform))
            {
                continue;
            }

            outline.HideSelection();
            return;
        }
    }
}
