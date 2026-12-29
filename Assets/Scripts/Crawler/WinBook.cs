using System.Collections;
using UnityEngine;

/// <summary>
/// A floating book that wins the level when the player touches it.
/// </summary>
public class WinBook : SaveableEntity
{
    [Header("Floating")]
    [SerializeField]
    private Transform visualRoot;

    [SerializeField]
    private float bobHeight = 0.1f;

    [SerializeField]
    private float bobSpeed = 3f;

    [Header("Win Animation")]
    [SerializeField]
    private string winAnimationState = "Win";

    [SerializeField]
    private float winAnimationTimeout = 5f;

    [SerializeField]
    private ParticleSystem particles;

    private float bobTime;

    private Animator animator;

    private bool winStarted;

    /// <summary>
    /// Caches the animator that plays the win animation.
    /// </summary>
    protected override void Awake()
    {
        base.Awake();

        if (this.visualRoot != null)
        {
            this.animator = this.visualRoot.GetComponent<Animator>();
        }
    }

    /// <summary>
    /// Wins the level when the player enters the book.
    /// </summary>
    /// <param name="other">The collider that entered the book.</param>
    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!this.ExistsInWorld)
        {
            return;
        }

        CrawlerPlayerHandler player =
            other.GetComponentInParent<CrawlerPlayerHandler>();

        if (player != null && !this.winStarted)
        {
            this.winStarted = true;
            player.Win();
            this.StartCoroutine(this.WinSequence());
        }
    }

    /// <summary>
    /// Plays the win animation on the book.
    /// </summary>
    private void PlayWinAnimation()
    {
        if (this.animator != null)
        {
            this.particles.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            this.animator.Play(this.winAnimationState);
        }
    }

    /// <summary>
    /// Plays the win animation on the book, waits for it to finish,
    /// and shows the win screen.
    /// </summary>
    /// <returns>The coroutine enumerator.</returns>
    private IEnumerator WinSequence()
    {
        this.PlayWinAnimation();

        yield return this.WaitForWinAnimation();

        // Pause gameplay before showing the screen.
        Time.timeScale = 0f;

        GameOver endScreen =
            FindAnyObjectByType<GameOver>(FindObjectsInactive.Include);

        if (endScreen != null)
        {
            endScreen.ShowWinScreen();
        }
    }

    /// <summary>
    /// Waits for the win animation on the book to finish.
    /// </summary>
    /// <returns>The coroutine enumerator.</returns>
    private IEnumerator WaitForWinAnimation()
    {
        if (this.animator == null)
        {
            yield break;
        }

        string fullStatePath = "Base Layer." + this.winAnimationState;
        int fullStateHash = Animator.StringToHash(fullStatePath);

        if (!this.animator.HasState(0, fullStateHash))
        {
            Debug.LogError(
                $"Win animation state '{fullStatePath}' does not exist. " +
                "Skipping the animation and continuing to the Win Screen.");

            yield break;
        }

        int stateHash = Animator.StringToHash(this.winAnimationState);
        float elapsed = 0f;
        bool animationStarted = false;

        while (elapsed < 1f)
        {
            if (this.animator.GetCurrentAnimatorStateInfo(0).shortNameHash
                == stateHash)
            {
                animationStarted = true;
                break;
            }

            elapsed += Time.unscaledDeltaTime;
            yield return null;
        }

        if (!animationStarted)
        {
            Debug.LogWarning(
                $"Win animation '{this.winAnimationState}' was not entered. " +
                "Continuing to the Win Screen.");

            yield break;
        }

        elapsed = 0f;

        while (elapsed < this.winAnimationTimeout)
        {
            AnimatorStateInfo state =
                this.animator.GetCurrentAnimatorStateInfo(0);

            if (state.shortNameHash == stateHash &&
                state.normalizedTime >= 1f)
            {
                yield break;
            }

            elapsed += Time.unscaledDeltaTime;
            yield return null;
        }

        Debug.LogWarning(
            $"Win animation '{this.winAnimationState}' timed out. " +
            "Continuing to the Win Screen.");
    }

    /// <summary>
    /// Moves the book sprite up and down around its placed position.
    /// </summary>
    private void LateUpdate()
    {
        if (this.visualRoot == null || !this.ExistsInWorld)
        {
            return;
        }

        this.bobTime += Time.deltaTime * this.bobSpeed;

        this.visualRoot.localPosition = new Vector3(
            0f,
            Mathf.Sin(this.bobTime) * this.bobHeight,
            0f);
    }
}
