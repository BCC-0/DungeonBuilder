using System;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Forwards a click on a cloud to the spawner that made the cloud.
/// </summary>
public class CloudClickTarget : MonoBehaviour, IPointerClickHandler
{
    private Action<PointerEventData> clicked;

    /// <summary>
    /// Sets the action to run when the cloud is clicked.
    /// </summary>
    /// <param name="onClicked">The action to run.</param>
    public void Initialize(Action<PointerEventData> onClicked)
    {
        this.clicked = onClicked;
    }

    /// <summary>
    /// Runs the click action.
    /// </summary>
    /// <param name="eventData">The pointer event data.</param>
    public void OnPointerClick(PointerEventData eventData)
    {
        this.clicked?.Invoke(eventData);
    }
}
