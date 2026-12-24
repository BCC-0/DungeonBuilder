using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Runs the buttons of the main menu.
/// </summary>
public class MainMenuController : MonoBehaviour
{
    [SerializeField]
    private string mapListScene = "MapList";

    [SerializeField]
    private string campaignScene = "CampaignMenu";

    /// <summary>
    /// Opens the map list as the farmer, who can play every map.
    /// </summary>
    public void OpenMapListAsFarmer()
    {
        PlayerProfile.Role = MenuRole.Farmer;

        SceneManager.LoadScene(this.mapListScene);
    }

    /// <summary>
    /// Opens the map list as the wizard, who can edit the maps the player made.
    /// </summary>
    public void OpenMapListAsWizard()
    {
        PlayerProfile.Role = MenuRole.Wizard;

        SceneManager.LoadScene(this.mapListScene);
    }

    /// <summary>
    /// Opens the campaign screen.
    /// </summary>
    public void OpenCampaign()
    {
        if (!Application.CanStreamedLevelBeLoaded(this.campaignScene))
        {
            WarningManager.Warn(
                $"There is no campaign scene named '{this.campaignScene}'.");

            return;
        }

        SceneManager.LoadScene(this.campaignScene);
    }

    /// <summary>
    /// Closes the game.
    /// </summary>
    public void QuitGame()
    {
        Application.Quit();
    }
}
