using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Shows a confirmation popup from a prefab, and blocks game input while it is
/// open. The prefab is loaded from Resources, so every scene can use it.
/// </summary>
public class ConfirmationPopup : MonoBehaviour
{
    /// <summary>
    /// The resource path of the popup prefab, without the Resources folder and
    /// the file extension.
    /// </summary>
    private const string PrefabPath = "Prefabs/Menus/ConfirmationPopup";

    private static ConfirmationPopup instance;

    [SerializeField]
    private CanvasGroup canvasGroup;

    [SerializeField]
    private RectTransform panel;

    [SerializeField]
    private SpriteFontText titleText;

    [SerializeField]
    private SpriteFontText messageText;

    [SerializeField]
    private Button confirmButton;

    [SerializeField]
    private Button cancelButton;

    [Tooltip("How far below its place the panel starts before it slides up.")]
    [SerializeField]
    private float slideOffset = 300f;

    [Tooltip("Seconds the panel takes to slide in or out.")]
    [SerializeField]
    private float slideDuration = 0.4f;

    [Tooltip("Seconds the popup takes to fade in or out.")]
    [SerializeField]
    private float fadeDuration = 0.25f;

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
    /// <param name="title">The title line.</param>
    /// <param name="message">The question under the title.</param>
    /// <param name="onConfirm">The action that runs after the player confirms.</param>
    public static void Show(string title, string message, Action onConfirm)
    {
        if (instance != null)
        {
            return;
        }

        ConfirmationPopup prefab =
            Resources.Load<ConfirmationPopup>(PrefabPath);

        if (prefab == null)
        {
            Debug.LogError(
                $"Confirmation popup prefab missing at Resources/{PrefabPath}.");

            return;
        }

        ConfirmationPopup popup = Instantiate(prefab);

        popup.gameObject.SetActive(true);

        if (!popup.Open(title, message, onConfirm))
        {
            Destroy(popup.gameObject);

            return;
        }

        instance = popup;
    }

    /// <summary>
    /// Fills the popup and plays the slide and the fade in.
    /// </summary>
    /// <param name="title">The title line.</param>
    /// <param name="message">The question under the title.</param>
    /// <param name="onConfirm">The action that runs after the player confirms.</param>
    /// <returns>True when the popup could be filled.</returns>
    private bool Open(string title, string message, Action onConfirm)
    {
        this.onConfirm = onConfirm;

        if (this.canvasGroup == null)
        {
            this.canvasGroup = this.GetComponent<CanvasGroup>();
        }

        if (this.canvasGroup == null ||
            this.panel == null ||
            this.confirmButton == null ||
            this.cancelButton == null)
        {
            Debug.LogError(
                "Confirmation popup prefab needs a canvas group, a panel and two buttons.",
                this);

            return false;
        }

        if (this.titleText != null)
        {
            this.titleText.SetText(title);
        }

        if (this.messageText != null)
        {
            this.messageText.SetText(message);
        }

        this.Wire(this.confirmButton, this.Confirm);
        this.Wire(this.cancelButton, this.Cancel);

        this.eventSystem = EventSystem.current;

        if (this.eventSystem != null)
        {
            this.navigationWasEnabled = this.eventSystem.sendNavigationEvents;
            this.eventSystem.sendNavigationEvents = false;
            this.eventSystem.SetSelectedGameObject(null);
        }

        this.visiblePosition = this.panel.anchoredPosition;
        this.panel.anchoredPosition = this.GetHiddenPosition();

        this.canvasGroup.alpha = 0f;
        this.canvasGroup.interactable = true;
        this.canvasGroup.blocksRaycasts = true;

        Sequence sequence = DOTween.Sequence().SetUpdate(true);

        sequence.Join(
            this.canvasGroup
                .DOFade(1f, this.fadeDuration)
                .SetEase(Ease.OutQuad));

        sequence.Join(
            this.panel
                .DOAnchorPos(this.visiblePosition, this.slideDuration)
                .SetEase(Ease.OutCubic));

        return true;
    }

    /// <summary>
    /// Points a button at the given action.
    /// </summary>
    /// <param name="button">The button to wire.</param>
    /// <param name="action">The action to run.</param>
    private void Wire(Button button, Action action)
    {
        button.onClick.RemoveAllListeners();
        button.onClick.AddListener(() => action());
    }

    /// <summary>
    /// Runs the confirm action after the popup closes.
    /// </summary>
    private void Confirm()
    {
        Action action = this.onConfirm;

        this.onConfirm = null;

        this.Close(action);
    }

    /// <summary>
    /// Closes the popup without a confirm action.
    /// </summary>
    private void Cancel()
    {
        this.Close(null);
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
        this.panel.DOKill();

        this.canvasGroup.interactable = false;
        this.canvasGroup.blocksRaycasts = false;

        Sequence sequence = DOTween.Sequence().SetUpdate(true);

        sequence.Join(
            this.canvasGroup
                .DOFade(0f, this.fadeDuration)
                .SetEase(Ease.InQuad));

        sequence.Join(
            this.panel
                .DOAnchorPos(this.GetHiddenPosition(), this.slideDuration)
                .SetEase(Ease.InCubic));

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

    private void OnDestroy()
    {
        if (instance == this)
        {
            instance = null;
        }

        this.RestoreNavigation();
    }
}
