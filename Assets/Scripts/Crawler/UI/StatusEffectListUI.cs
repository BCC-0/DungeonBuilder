using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Fills the pause screen with one row per status effect that runs on the
/// player. Put this on the object that holds the grid layout: the rows are
/// rebuilt every time that object is enabled, which is when the inventory,
/// the paused screen, is opened.
/// </summary>
public class StatusEffectListUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField]
    [Tooltip("The grid layout the rows are added to. Falls back to this object.")]
    private Transform entryContainer;

    [SerializeField]
    [Tooltip("The row prefab. It must have a StatusEffectEntryUI on it.")]
    private StatusEffectEntryUI entryPrefab;

    [SerializeField]
    [Tooltip("The player whose effects are shown. Found automatically when left empty.")]
    private CrawlerPlayerData playerData;

    private readonly List<StatusEffectEntryUI> entries =
        new List<StatusEffectEntryUI>();

    /// <summary>
    /// Rebuilds the list from the effects that currently run on the player.
    /// </summary>
    public void Refresh()
    {
        this.ClearEntries();

        CrawlerPlayerData player = this.ResolvePlayer();

        if (player == null ||
            player.StatusEffects == null ||
            this.entryPrefab == null)
        {
            return;
        }

        Transform container = this.entryContainer != null
            ? this.entryContainer
            : this.transform;

        foreach (StatusEffectInstance effect in
                 player.StatusEffects.ActiveEffects)
        {
            StatusEffectEntryUI entry =
                Instantiate(this.entryPrefab, container);

            entry.SetEffect(effect);
            this.entries.Add(entry);
        }
    }

    private void Awake()
    {
        this.ResolvePlayer();
    }

    private void OnEnable()
    {
        this.Refresh();
    }

    /// <summary>
    /// Finds the player when no player was assigned in the inspector.
    /// </summary>
    /// <returns>The player whose effects are shown, or null when there is none.</returns>
    private CrawlerPlayerData ResolvePlayer()
    {
        if (this.playerData == null)
        {
            this.playerData =
                FindAnyObjectByType<CrawlerPlayerData>();
        }

        return this.playerData;
    }

    /// <summary>
    /// Destroys the rows of the previous refresh, so the list never shows an
    /// effect twice.
    /// </summary>
    private void ClearEntries()
    {
        foreach (StatusEffectEntryUI entry in this.entries)
        {
            if (entry != null)
            {
                Destroy(entry.gameObject);
            }
        }

        this.entries.Clear();
    }
}
