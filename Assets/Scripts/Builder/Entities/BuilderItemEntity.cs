using System;
using System.IO;
using System.Reflection;
using UnityEngine;

/// <summary>
/// Builder entity for an item object. Holds the runtime copy of the original
/// item and saves and loads the item values with the entity.
/// </summary>
public class BuilderItemEntity : BuilderEntity
{
    private Item originalItem;

    /// <summary>
    /// Gets the original item assigned on the prefab.
    /// </summary>
    public Item OriginalItem => this.originalItem;

    /// <inheritdoc/>
    public override void Write(BinaryWriter writer)
    {
        base.Write(writer);

        if (this.originalItem == null)
        {
            return;
        }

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

    /// <inheritdoc/>
    public override void Read(BinaryReader reader)
    {
        base.Read(reader);

        if (this.originalItem == null)
        {
            return;
        }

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

    /// <inheritdoc/>
    protected override void InitializeFromSource(SaveableEntity source)
    {
        ItemObject itemSource = (ItemObject)source;
        this.originalItem = itemSource.OriginalItem;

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

        base.InitializeFromSource(source);
    }

    /// <inheritdoc/>
    protected override void OnRuntimeEditableValueChanged(
        string fieldName,
        RuntimeEditableValue editableValue,
        object value,
        bool fitsFieldType)
    {
        if (!fitsFieldType ||
            this.originalItem == null ||
            editableValue == null ||
            editableValue.Field == null ||
            !Attribute.IsDefined(
                editableValue.Field,
                typeof(RuntimeEditableAttribute)) ||
            editableValue.Field.DeclaringType == null ||
            !editableValue.Field.DeclaringType.IsAssignableFrom(
                this.originalItem.GetType()))
        {
            return;
        }

        editableValue.Field.SetValue(
            this.originalItem,
            value);
    }

    private void CopyRuntimeEditableFields(object source)
    {
        if (source == null)
        {
            return;
        }

        System.Collections.Generic.List<FieldInfo> sourceFields =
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

            this.SetRuntimeEditableField(
                field.Name,
                new RuntimeEditableValue(
                    field,
                    value));
        }
    }
}
