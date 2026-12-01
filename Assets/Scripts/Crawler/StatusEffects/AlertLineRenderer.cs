using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Draws the alert lines of an entity towards its closest enemies. The player
/// owns one of these. Every frame it reads the alert effects of the entity,
/// asks them how many lines to draw, and shows one instance of the line
/// prefab of the effect per enemy, closest first.
/// </summary>
public class AlertLineRenderer : MonoBehaviour
{
    private readonly List<StatusEffectLineVisual> lines = new List<StatusEffectLineVisual>();
    private readonly List<EnemyBody> targets = new List<EnemyBody>();

    private StatusEffectEntity owner;
    private StatusEffectLineVisual linePrefab;
    private bool warnedMissingPrefab;

    /// <summary>
    /// Creates the renderer for an entity and parents it to that entity.
    /// </summary>
    /// <param name="statusEntity">The entity whose alert lines are drawn.</param>
    /// <returns>The created renderer, or null when there is no entity.</returns>
    public static AlertLineRenderer Create(StatusEffectEntity statusEntity)
    {
        if (statusEntity == null)
        {
            return null;
        }

        GameObject linesObject = new GameObject("AlertLines");
        linesObject.transform.SetParent(statusEntity.transform, false);

        AlertLineRenderer lineRenderer = linesObject.AddComponent<AlertLineRenderer>();
        lineRenderer.owner = statusEntity;

        return lineRenderer;
    }

    /// <summary>
    /// Destroys the renderer and its lines.
    /// </summary>
    public void Destroy()
    {
        Object.Destroy(this.gameObject);
    }

    /// <summary>
    /// Moves the lines onto the closest enemies after everything else has
    /// moved this frame.
    /// </summary>
    private void LateUpdate()
    {
        StatusEffectInstance alert = this.FindAlertEffect();

        if (alert == null)
        {
            this.HideLines();
            return;
        }

        StatusEffectDefinition definition = alert.Definition;
        StatusEffectLineVisual prefab = definition.AlertLineVisual;

        if (prefab == null)
        {
            this.WarnMissingPrefab(definition);
            this.HideLines();
            return;
        }

        this.EnsurePrefab(prefab);

        int targetCount = Mathf.RoundToInt(definition.GetValue(
            StatusEffectStat.AlertTargets,
            alert.Level));

        Vector3 from = this.owner.transform.position;

        this.targets.Clear();

        for (int i = 0; i < targetCount; i++)
        {
            EnemyBody target = this.FindNearestTarget(from);

            if (target == null)
            {
                break;
            }

            this.targets.Add(target);
        }

        while (this.lines.Count < this.targets.Count)
        {
            this.lines.Add(Object.Instantiate(prefab, this.transform));
        }

        for (int i = 0; i < this.lines.Count; i++)
        {
            if (i < this.targets.Count)
            {
                this.lines[i].Show(
                    from,
                    this.targets[i].transform.position,
                    i);
            }
            else
            {
                this.lines[i].Hide();
            }
        }
    }

    /// <summary>
    /// Gets the active effect of the entity that draws alert lines, or null
    /// when no effect does.
    /// </summary>
    /// <returns>The effect that draws the lines, or null for none.</returns>
    private StatusEffectInstance FindAlertEffect()
    {
        if (this.owner == null ||
            this.owner.StatusEffects == null ||
            !this.owner.ExistsInWorld)
        {
            return null;
        }

        foreach (StatusEffectInstance instance in this.owner.StatusEffects.ActiveEffects)
        {
            if (instance.Definition == null ||
                !instance.Definition.RevealsTarget)
            {
                continue;
            }

            if (instance.Definition.GetValue(
                    StatusEffectStat.AlertTargets,
                    instance.Level) > 0f)
            {
                return instance;
            }
        }

        return null;
    }

    /// <summary>
    /// Finds the enemy that is closest to a position and that is not already a
    /// target.
    /// </summary>
    /// <param name="from">The position to measure from.</param>
    /// <returns>The closest enemy, or null when there is none left.</returns>
    private EnemyBody FindNearestTarget(Vector3 from)
    {
        EnemyBody nearest = null;
        float nearestDistance = float.MaxValue;

        foreach (EnemyBody enemy in EnemyBody.ActiveEnemies)
        {
            if (enemy == null ||
                !enemy.isActiveAndEnabled ||
                !enemy.ExistsInWorld ||
                this.targets.Contains(enemy))
            {
                continue;
            }

            float distance = (enemy.transform.position - from).sqrMagnitude;

            if (distance < nearestDistance)
            {
                nearestDistance = distance;
                nearest = enemy;
            }
        }

        return nearest;
    }

    /// <summary>
    /// Replaces the pooled lines when the effect uses a different prefab.
    /// </summary>
    /// <param name="prefab">The prefab the effect currently uses.</param>
    private void EnsurePrefab(StatusEffectLineVisual prefab)
    {
        if (this.linePrefab == prefab)
        {
            return;
        }

        this.ClearLines();
        this.linePrefab = prefab;
    }

    /// <summary>
    /// Hides every pooled line.
    /// </summary>
    private void HideLines()
    {
        foreach (StatusEffectLineVisual line in this.lines)
        {
            if (line != null)
            {
                line.Hide();
            }
        }
    }

    /// <summary>
    /// Destroys every pooled line.
    /// </summary>
    private void ClearLines()
    {
        foreach (StatusEffectLineVisual line in this.lines)
        {
            if (line != null)
            {
                Object.Destroy(line.gameObject);
            }
        }

        this.lines.Clear();
    }

    /// <summary>
    /// Warns once when an effect reveals the target but has no line prefab.
    /// </summary>
    /// <param name="definition">The effect that draws no lines.</param>
    private void WarnMissingPrefab(StatusEffectDefinition definition)
    {
        if (this.warnedMissingPrefab)
        {
            return;
        }

        this.warnedMissingPrefab = true;

        Debug.LogWarning(
            "The status effect '" + definition.EffectName + "' reveals the target but has no alert line prefab, so no alert lines are drawn.",
            definition);
    }
}
