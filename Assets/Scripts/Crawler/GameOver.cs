using DG.Tweening;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Exposes simple methods for the Game Over and Win screens to run.
/// The same screen is reused for both, with a different logo.
/// </summary>
public class GameOver : MonoBehaviour
{
    private const string RetryLabel = "Retry";
    private const string WinRetryLabel = "Go again";

    [SerializeField]
    private Image logo;

    [SerializeField]
    private Sprite gameOverLogo;

    [SerializeField]
    private Sprite winLogo;

    [SerializeField]
    private float winFadeDuration = 1f;

    [SerializeField]
    private SpriteFontText retryText;

    private CanvasGroup canvasGroup;

    private PlaytestManager playtester;

    /// <summary>
    /// Gets the canvas group of the shared end screen.
    /// </summary>
    private CanvasGroup CanvasGroup
    {
        get
        {
            if (this.canvasGroup == null)
            {
                this.canvasGroup = this.GetComponent<CanvasGroup>();
            }

            return this.canvasGroup;
        }
    }

    /// <summary>
    /// Shows the Game Over logo on the shared screen.
    /// </summary>
    public void ShowGameOver()
    {
        if (this.logo != null)
        {
            this.logo.sprite = this.gameOverLogo;
        }

        if (this.retryText != null)
        {
            this.retryText.SetText(RetryLabel);
        }
    }

    /// <summary>
    /// Shows the shared screen with the Win logo.
    /// </summary>
    public void ShowWinScreen()
    {
        if (this.logo != null)
        {
            this.logo.sprite = this.winLogo;
        }

        if (this.retryText != null)
        {
            this.retryText.SetText(WinRetryLabel);
        }

        CanvasGroup group = this.CanvasGroup;

        if (group == null)
        {
            return;
        }

        group.alpha = 0f;
        group.interactable = false;
        group.blocksRaycasts = false;
        group.gameObject.SetActive(true);

        group
            .DOFade(1f, this.winFadeDuration)
            .SetEase(Ease.OutSine)
            .SetUpdate(true)
            .OnComplete(() =>
            {
                group.interactable = true;
                group.blocksRaycasts = true;
            });
    }

    /// <summary>
    /// Restarts the crawler, either through the playtest manager
    /// or by reloading the current scene.
    /// </summary>
    public void Retry()
    {
        if (this.playtester != null)
        {
            this.playtester.StartCrawler();
        }
        else
        {
            // TODO: Find context behaviour to reload map correctly.
            Debug.Log("RETRY");
        }
    }

    /// <summary>
    /// Quits back to the map list when the crawler was started from there.
    /// Otherwise it returns to the crawler's playtest manager.
    /// </summary>
    public void Quit()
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
            Debug.Log("QUIT");
        }
    }

    private void Start()
    {
        this.playtester = FindAnyObjectByType<PlaytestManager>();
    }
}
