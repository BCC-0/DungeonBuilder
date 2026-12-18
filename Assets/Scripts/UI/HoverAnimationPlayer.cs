using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Plays one animator state while the cursor is over this element and returns
/// to the idle state when the cursor leaves.
/// </summary>
public class HoverAnimationPlayer : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    /// <summary>
    /// The name of the animator state that plays when the cursor is not over this element.
    /// </summary>
    [SerializeField]
    [Tooltip("Animator state that plays while the cursor is not over this element.")]
    private string idleStateName = "Idle";

    /// <summary>
    /// The name of the animator state that plays when the cursor is over this element.
    /// </summary>
    [SerializeField]
    [Tooltip("Animator state that plays while the cursor is over this element.")]
    private string hoverStateName = "Hover";

    /// <summary>
    /// The playback speed of the animator.
    /// </summary>
    [SerializeField]
    [Tooltip("Playback speed of the animator.")]
    private float animationSpeed = 1f;

    /// <summary>
    /// The animator on this object that plays the states.
    /// </summary>
    private Animator animator;

    /// <summary>
    /// Plays the hover state when the cursor enters this element.
    /// </summary>
    /// <param name="eventData">The pointer event data.</param>
    public void OnPointerEnter(PointerEventData eventData)
    {
        this.PlayState(this.hoverStateName);
    }

    /// <summary>
    /// Returns to the idle state when the cursor leaves this element.
    /// </summary>
    /// <param name="eventData">The pointer event data.</param>
    public void OnPointerExit(PointerEventData eventData)
    {
        this.PlayState(this.idleStateName);
    }

    /// <summary>
    /// Gets the animator on this object and applies the playback speed.
    /// </summary>
    private void Awake()
    {
        this.animator = this.GetComponent<Animator>();

        if (this.animator != null)
        {
            this.animator.speed = this.animationSpeed;
        }
    }

    /// <summary>
    /// Applies a new playback speed set in the Inspector while the game runs.
    /// </summary>
    private void OnValidate()
    {
        if (this.animator != null)
        {
            this.animator.speed = this.animationSpeed;
        }
    }

    /// <summary>
    /// Returns to the idle state when this element is hidden.
    /// </summary>
    private void OnDisable()
    {
        this.PlayState(this.idleStateName);
    }

    /// <summary>
    /// Plays an animator state from its start.
    /// </summary>
    /// <param name="stateName">The name of the animator state to play.</param>
    private void PlayState(string stateName)
    {
        if (this.animator == null || string.IsNullOrEmpty(stateName))
        {
            return;
        }

        this.animator.Play(stateName, 0, 0f);
    }
}
