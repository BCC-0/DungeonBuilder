using UnityEngine;

/// <summary>
/// Exposes the methods for the Win Screen buttons to run.
/// </summary>
public class WinScreen : MonoBehaviour
{
    private PlaytestManager playtester;

    /// <summary>
    /// Restarts the crawler, either through the playtest manager
    /// or by reloading the current scene.
    /// </summary>
    public void PlayAgain()
    {
        if (this.playtester != null)
        {
            this.playtester.StartCrawler();
        }
        else
        {
            // TODO: Find context behaviour to reload map correctly.
            Debug.Log("PLAY AGAIN");
        }
    }

    /// <summary>
    /// Leaves the crawler: returns to the map list when the crawler was
    /// started from there, otherwise returns to the playtest manager.
    /// </summary>
    public void Leave()
    {
        if (MapSession.CameFromMapList)
        {
            MapOutcome.ReturnToMapList();

            return;
        }

        if (this.playtester != null)
        {
            this.playtester.StopPlaytest();
        }
        else
        {
            // TODO: Find context behaviour to quit map to last screen.
            Debug.Log("LEAVE");
        }
    }

    private void Start()
    {
        this.playtester = FindAnyObjectByType<PlaytestManager>();
    }
}
