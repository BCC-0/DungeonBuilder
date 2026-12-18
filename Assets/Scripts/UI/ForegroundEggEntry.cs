using System;
using UnityEngine;

/// <summary>
/// One clickable easter egg: the UI object to click and the clip to play.
/// </summary>
[Serializable]
public class ForegroundEggEntry
{
    [SerializeField]
    [Tooltip("UI object that receives the click. It needs a Graphic with Raycast Target on.")]
    private GameObject clickTarget;

    [SerializeField]
    [Tooltip("Clip played when the object is clicked.")]
    private AnimationClip clip;

    /// <summary>
    /// Gets the object that receives the click.
    /// </summary>
    public GameObject ClickTarget => this.clickTarget;

    /// <summary>
    /// Gets the clip played on click.
    /// </summary>
    public AnimationClip Clip => this.clip;
}
