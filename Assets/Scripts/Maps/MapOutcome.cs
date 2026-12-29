using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Ends a crawler session. It saves the completion of the current map for the
/// local player and returns to the map list.
/// </summary>
public static class MapOutcome
{
    /// <summary>
    /// The name of the map list scene.
    /// </summary>
    public const string MapListScene = "MapList";

    /// <summary>
    /// Stores that the local player finished the current map, without leaving
    /// the crawler. The win trigger calls this before it shows the win screen.
    /// Only a play started from the map list by the farmer marks the map as
    /// completed. A playtest from the builder does not.
    /// </summary>
    public static void MarkComplete()
    {
        if (!MapSession.CameFromMapList)
        {
            return;
        }

        if (MapSession.Current != null)
        {
            MapCompletion.MarkCompleted(MapSession.Current.MapId);
        }
    }

    /// <summary>
    /// Stores that the local player finished the current map and returns to the
    /// map list.
    /// </summary>
    public static void Complete()
    {
        MarkComplete();
        ReturnToMapList();
    }

    /// <summary>
    /// Returns to the map list, and resets the time and the world UI that the
    /// crawler may have paused.
    /// </summary>
    public static void ReturnToMapList()
    {
        MapSession.CameFromMapList = false;

        Time.timeScale = 1f;
        EntityWorldUI.SetGlobalEnabled(true);

        PlaytestManager.DestroyInstance();
        BuilderLoadingOverlay.DestroyInstance();

        SceneManager.LoadScene(MapListScene);
    }
}
