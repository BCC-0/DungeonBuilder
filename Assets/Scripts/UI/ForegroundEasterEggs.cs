using System.Collections;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using UnityEngine.UI;

/// <summary>
/// Plays the clip of a clicked easter egg, then goes back to the idle clip.
/// </summary>
[RequireComponent(typeof(Animator))]
public class ForegroundEasterEggs : MonoBehaviour
{
    [SerializeField]
    [Tooltip("UI Image that shows the animation. Leave empty to use the Image on this object.")]
    private Image animatedImage;

    [SerializeField]
    [Tooltip("Clip that loops at the start and after each egg clip.")]
    private AnimationClip idleClip;

    [SerializeField]
    [Tooltip("Clickable easter eggs.")]
    private ForegroundEggEntry[] eggs;

    private Animator animator;
    private SpriteRenderer spriteRenderer;
    private PlayableGraph graph;
    private AnimationPlayableOutput output;
    private AnimationClipPlayable clipPlayable;
    private bool playing;

    private void Awake()
    {
        this.animator = this.GetComponent<Animator>();

        if (this.animatedImage == null)
        {
            this.animatedImage = this.GetComponent<Image>();
        }

        if (this.animatedImage != null)
        {
            this.spriteRenderer = this.GetComponent<SpriteRenderer>();

            if (this.spriteRenderer == null)
            {
                this.spriteRenderer = this.gameObject.AddComponent<SpriteRenderer>();
            }

            this.spriteRenderer.enabled = false;
        }

        this.graph = PlayableGraph.Create("ForegroundEasterEggs");
        this.graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
        this.output = AnimationPlayableOutput.Create(this.graph, "Animation", this.animator);
        this.graph.Play();
    }

    private void Start()
    {
        int count = this.eggs != null ? this.eggs.Length : 0;

        for (int i = 0; i < count; i++)
        {
            GameObject target = this.eggs[i].ClickTarget;

            if (target == null)
            {
                continue;
            }

            Button button = target.GetComponent<Button>();

            if (button == null)
            {
                button = target.AddComponent<Button>();
                button.transition = Selectable.Transition.None;
            }

            int index = i;
            button.onClick.AddListener(() => this.OnEggClicked(index));
        }

        this.PlayClip(this.idleClip);
    }

    private void LateUpdate()
    {
        if (this.animatedImage != null &&
            this.spriteRenderer != null &&
            this.spriteRenderer.sprite != null)
        {
            this.animatedImage.sprite = this.spriteRenderer.sprite;
        }
    }

    private void OnDestroy()
    {
        if (this.graph.IsValid())
        {
            this.graph.Destroy();
        }
    }

    private void OnEggClicked(int index)
    {
        if (this.playing || this.eggs == null || index < 0 || index >= this.eggs.Length)
        {
            return;
        }

        this.StartCoroutine(this.PlayEgg(index));
    }

    private IEnumerator PlayEgg(int index)
    {
        this.playing = true;

        AnimationClip clip = this.eggs[index].Clip;
        this.PlayClip(clip);
        yield return new WaitForSeconds(this.GetLength(clip));

        this.PlayClip(this.idleClip);
        this.playing = false;
    }

    private void PlayClip(AnimationClip clip)
    {
        if (clip == null)
        {
            return;
        }

        if (this.clipPlayable.IsValid())
        {
            this.clipPlayable.Destroy();
        }

        this.clipPlayable = AnimationClipPlayable.Create(this.graph, clip);
        this.output.SetSourcePlayable(this.clipPlayable);
    }

    private float GetLength(AnimationClip clip)
    {
        return clip != null ? clip.length : 0f;
    }
}
