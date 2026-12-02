#if UNITY_EDITOR

using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Draws the inspector of a status effect, with the level values edited per
/// stat and per level instead of as raw arrays.
/// </summary>
[CustomEditor(typeof(StatusEffectDefinition))]
public class StatusEffectDefinitionEditor : Editor
{
    private SerializedProperty maxLevelProperty;
    private SerializedProperty levelValuesProperty;
    private string[] hiddenFields;

    /// <summary>
    /// Caches the serialized properties this inspector draws itself.
    /// </summary>
    private void OnEnable()
    {
        this.maxLevelProperty = this.serializedObject.FindProperty("maxLevel");
        this.levelValuesProperty = this.serializedObject.FindProperty("levelValues");

        List<string> hidden = new List<string> { "maxLevel", "levelValues" };

        foreach (StatusEffectStat stat in Enum.GetValues(typeof(StatusEffectStat)))
        {
            string propertyName = GetStatPropertyName(stat);

            if (propertyName != null)
            {
                hidden.Add(propertyName);
            }
        }

        this.hiddenFields = hidden.ToArray();
    }

    /// <summary>
    /// Draws the default fields and the level table below them.
    /// </summary>
    public override void OnInspectorGUI()
    {
        this.serializedObject.Update();

        Editor.DrawPropertiesExcluding(this.serializedObject, this.hiddenFields);

        this.DrawHiddenStatWarnings();

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Levels", EditorStyles.boldLabel);

        if (this.maxLevelProperty == null || this.levelValuesProperty == null)
        {
            this.serializedObject.ApplyModifiedProperties();
            return;
        }

        EditorGUILayout.PropertyField(this.maxLevelProperty);

        int levelCount = Mathf.Max(1, this.maxLevelProperty.intValue);

        for (int i = 0; i < this.levelValuesProperty.arraySize; i++)
        {
            SerializedProperty entry = this.levelValuesProperty.GetArrayElementAtIndex(i);
            SerializedProperty stat = entry.FindPropertyRelative("stat");
            SerializedProperty values = entry.FindPropertyRelative("values");

            EditorGUILayout.BeginVertical(EditorStyles.helpBox);

            bool removed = false;

            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.PropertyField(stat, GUIContent.none);

            if (GUILayout.Button("-", GUILayout.Width(24f)))
            {
                this.levelValuesProperty.DeleteArrayElementAtIndex(i);
                removed = true;
            }

            EditorGUILayout.EndHorizontal();

            if (!removed)
            {
                this.ResizeLevelValues(values, levelCount);

                for (int level = 0; level < values.arraySize; level++)
                {
                    SerializedProperty value = values.GetArrayElementAtIndex(level);
                    value.floatValue = EditorGUILayout.FloatField(
                        "Level " + (level + 1),
                        value.floatValue);
                }
            }

            EditorGUILayout.EndVertical();

            if (removed)
            {
                break;
            }
        }

        if (GUILayout.Button("Add Leveled Stat"))
        {
            this.levelValuesProperty.InsertArrayElementAtIndex(
                this.levelValuesProperty.arraySize);

            SerializedProperty added = this.levelValuesProperty.GetArrayElementAtIndex(
                this.levelValuesProperty.arraySize - 1);

            this.ResizeLevelValues(
                added.FindPropertyRelative("values"),
                levelCount);
        }

        this.serializedObject.ApplyModifiedProperties();
    }

    /// <summary>
    /// Gets the serialized field that holds the single value of a stat.
    /// </summary>
    /// <param name="stat">The stat to look up.</param>
    /// <returns>The field name, or null when the stat has no single value field.</returns>
    private static string GetStatPropertyName(StatusEffectStat stat)
    {
        switch (stat)
        {
            case StatusEffectStat.DamageDealtMultiplier:
                return "damageDealtMultiplier";

            case StatusEffectStat.DamageTakenMultiplier:
                return "damageTakenMultiplier";

            case StatusEffectStat.AttackSpeedMultiplier:
                return "attackSpeedMultiplier";

            case StatusEffectStat.MoveSpeedMultiplier:
                return "moveSpeedMultiplier";

            case StatusEffectStat.VisionMultiplier:
                return "visionMultiplier";

            case StatusEffectStat.VisionRadius:
                return "visionRadius";

            case StatusEffectStat.DamagePerSecond:
                return "damagePerSecond";

            case StatusEffectStat.DamageReflection:
                return "damageReflection";

            default:
                return null;
        }
    }

    /// <summary>
    /// Gets the value of a stat that changes nothing.
    /// </summary>
    /// <param name="stat">The stat to look up.</param>
    /// <returns>One for the multipliers, zero for the amounts.</returns>
    private static float GetNeutralValue(StatusEffectStat stat)
    {
        switch (stat)
        {
            case StatusEffectStat.DamagePerSecond:
            case StatusEffectStat.DamageReflection:
            case StatusEffectStat.VisionRadius:
                return 0f;

            default:
                return 1f;
        }
    }

    /// <summary>
    /// Warns about stat values that are hidden in this inspector but still
    /// apply, because no level values override them.
    /// </summary>
    private void DrawHiddenStatWarnings()
    {
        List<StatusEffectStat> leveledStats = this.CollectLeveledStats();
        string warning = string.Empty;

        foreach (StatusEffectStat stat in Enum.GetValues(typeof(StatusEffectStat)))
        {
            string propertyName = GetStatPropertyName(stat);

            if (propertyName == null)
            {
                continue;
            }

            SerializedProperty property = this.serializedObject.FindProperty(
                propertyName);

            if (property == null ||
                leveledStats.Contains(stat) ||
                Mathf.Approximately(property.floatValue, GetNeutralValue(stat)))
            {
                continue;
            }

            warning += "- " + ObjectNames.NicifyVariableName(stat.ToString()) +
                " is " + property.floatValue +
                ", but it has no level values, so it still applies.\n";
        }

        if (warning.Length > 0)
        {
            EditorGUILayout.HelpBox(
                "Hidden stat values without levels:\n" + warning,
                MessageType.Warning);
        }
    }

    /// <summary>
    /// Collects the stats that are edited through the level table.
    /// </summary>
    /// <returns>The stats that have level values.</returns>
    private List<StatusEffectStat> CollectLeveledStats()
    {
        List<StatusEffectStat> stats = new List<StatusEffectStat>();

        if (this.levelValuesProperty == null)
        {
            return stats;
        }

        for (int i = 0; i < this.levelValuesProperty.arraySize; i++)
        {
            SerializedProperty stat = this.levelValuesProperty
                .GetArrayElementAtIndex(i)
                .FindPropertyRelative("stat");

            stats.Add((StatusEffectStat)stat.intValue);
        }

        return stats;
    }

    /// <summary>
    /// Makes the values of one leveled stat have exactly one entry per level.
    /// </summary>
    /// <param name="values">The values property to resize.</param>
    /// <param name="levelCount">The amount of levels the effect has.</param>
    private void ResizeLevelValues(SerializedProperty values, int levelCount)
    {
        while (values.arraySize < levelCount)
        {
            values.InsertArrayElementAtIndex(values.arraySize);
        }

        while (values.arraySize > levelCount)
        {
            values.DeleteArrayElementAtIndex(values.arraySize - 1);
        }
    }
}
#endif
