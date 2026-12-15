using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

/// <summary>
/// Shows a confirmation popup from a prefab that the caller assigns in the
/// Inspector, and blocks game input while it is open. The confirm and cancel
/// buttons call Confirm and Cancel from their On Click events.
/// </summary>
public class ConfirmationPopup : MonoBehaviour
{
    private static ConfirmationPopup instance;

    [SerializeField]
    private SpriteFontText messageText;

    [Tooltip("How far below its place the panel starts before it slides up.")]
    [SerializeField]
    private float slideOffset = 300f;

    [Tooltip("Seconds the panel takes to slide in or out.")]
    [SerializeField]
    private float slideDuration = 0.4f;

    [Tooltip("Seconds the popup takes to fade in or out.")]
    [SerializeField]
    private float fadeDuration = 0.25f;

    private CanvasGroup canvasGroup;
    private RectTransform panel;
    private Vector2 visiblePosition;
    private Action onConfirm;
    private EventSystem eventSystem;
    private bool navigationWasEnabled;

    /// <summary>
    /// Gets a value indicating whether a confirmation popup is open. Input
    /// handlers read this to ignore game input and shortcuts.
    /// </summary>
    public static bool IsOpen => instance != null;

    /// <summary>
    /// Opens a confirmation popup. A popup that is open already is left alone,
    /// and a missing prefab is reported in the console.
    /// </summary>
    /// <param name="prefab">The popup prefab to instantiate.</param>
    /// <param name="message">The question the popup shows.</param>
    /// <param name="onConfirm">The action that runs after the player confirms.</param>
    public static void Show(
        ConfirmationPopup prefab,
        string message,
        Action onConfirm)
    {
        if (instance != null)
        {
            return;
        }

        if (prefab == null)
        {
            Debug.LogError("The confirmation popup prefab is not assigned.");

            return;
        }

        Canvas canvas = ConfirmationPopup.FindSceneCanvas();

        ConfirmationPopup popup = canvas != null
            ? Instantiate(prefab, canvas.transform, false)
            : Instantiate(prefab);

        popup.gameObject.SetActive(true);

        popup.Open(message, onConfirm);

        instance = popup;
    }

    /// <summary>
    /// Runs the confirm action after the popup closes. Assign this method to
    /// the confirm button's On Click event in the Inspector.
    /// </summary>
    public void Confirm()
    {
        Action action = this.onConfirm;

        this.onConfirm = null;

        this.Close(action);
    }

    /// <summary>
    /// Closes the popup without a confirm action. Assign this method to the
    /// cancel button's On Click event in the Inspector.
    /// </summary>
    public void Cancel()
    {
        this.Close(null);
    }

    /// <summary>
    /// Finds the main canvas of the open scene, so the popup can be shown on it.
    /// </summary>
    /// <returns>The canvas of the open scene, or null when there is none.</returns>
    private static Canvas FindSceneCanvas()
    {
        Scene activeScene = SceneManager.GetActiveScene();
        Canvas result = null;

        foreach (Canvas canvas in FindObjectsByType<Canvas>(FindObjectsInactive.Exclude))
        {
            if (!canvas.isRootCanvas ||
                canvas.gameObject.scene != activeScene)
            {
                continue;
            }

            if (result == null || canvas.sortingOrder < result.sortingOrder)
            {
                result = canvas;
            }
        }

        return result;
    }

    /// <summary>
    /// Fills the popup and plays the slide and the fade in.
    /// </summary>
    /// <param name="message">The question the popup shows.</param>
    /// <param name="onConfirm">The action that runs after the player confirms.</param>
    private void Open(string message, Action onConfirm)
    {
        this.onConfirm = onConfirm;

        if (this.messageText != null)
        {
            this.messageText.SetText(message);
        }

        this.eventSystem = EventSystem.current;

        if (this.eventSystem != null)
        {
            this.navigationWasEnabled = this.eventSystem.sendNavigationEvents;
            this.eventSystem.sendNavigationEvents = false;
            this.eventSystem.SetSelectedGameObject(null);
        }

        if (this.panel != null)
        {
            this.visiblePosition = this.panel.anchoredPosition;
            this.panel.anchoredPosition = this.GetHiddenPosition();
        }

        this.canvasGroup.alpha = 0f;
        this.canvasGroup.interactable = true;
        this.canvasGroup.blocksRaycasts = true;

        Sequence sequence = DOTween.Sequence().SetUpdate(true);

        sequence.Join(
            this.canvasGroup
                .DOFade(1f, this.fadeDuration)
                .SetEase(Ease.OutQuad));

        if (this.panel != null)
        {
            sequence.Join(
                this.panel
                    .DOAnchorPos(this.visiblePosition, this.slideDuration)
                    .SetEase(Ease.OutCubic));
        }
    }

    /// <summary>
    /// Plays the slide and the fade out, then destroys the popup and runs the
    /// action. The popup stays open until the animation ends, so input stays
    /// blocked until it is gone.
    /// </summary>
    /// <param name="action">The action to run, or null.</param>
    private void Close(Action action)
    {
        this.canvasGroup.DOKill();

        this.panel?.DOKill();

        this.canvasGroup.interactable = false;
        this.canvasGroup.blocksRaycasts = false;

        Sequence sequence = DOTween.Sequence().SetUpdate(true);

        sequence.Join(
            this.canvasGroup
                .DOFade(0f, this.fadeDuration)
                .SetEase(Ease.InQuad));

        if (this.panel != null)
        {
            sequence.Join(
                this.panel
                    .DOAnchorPos(this.GetHiddenPosition(), this.slideDuration)
                    .SetEase(Ease.InCubic));
        }

        sequence.OnComplete(() =>
        {
            if (instance == this)
            {
                instance = null;
            }

            this.RestoreNavigation();

            Destroy(this.gameObject);

            action?.Invoke();
        });
    }

    /// <summary>
    /// Gets the position the panel starts and ends at.
    /// </summary>
    /// <returns>The hidden position.</returns>
    private Vector2 GetHiddenPosition()
    {
        return this.visiblePosition + new Vector2(0f, -this.slideOffset);
    }

    /// <summary>
    /// Gives keyboard navigation back to the event system the popup took it
    /// from.
    /// </summary>
    private void RestoreNavigation()
    {
        if (this.eventSystem != null &&
            EventSystem.current == this.eventSystem)
        {
            this.eventSystem.sendNavigationEvents = this.navigationWasEnabled;
        }

        this.eventSystem = null;
    }

    private void Awake()
    {
        this.canvasGroup = this.GetComponent<CanvasGroup>();

        if (this.canvasGroup == null)
        {
            this.canvasGroup = this.gameObject.AddComponent<CanvasGroup>();
        }

        this.panel = this.GetComponent<RectTransform>();

        if (this.messageText != null)
        {
            this.messageText.KeepWordsWhole = true;
        }
    }

    private void OnDestroy()
    {
        if (instance == this)
        {
            instance = null;
        }

        this.RestoreNavigation();
    }
}
