using System.Collections;
using UnityEngine;

/// <summary>
/// The dog head. It sends out a wave now and then, which gives every other
/// enemy within the buff reach extra damage for a while. The wave is a prefab,
/// so the same particles, effect and timing can be reused by other attacks,
/// such as the moo of the cow.
/// </summary>
public class DogHead : TimedAttackHead
{
    /// <summary>
    /// How many frames the animator may need to enter the attack animation
    /// before the head stops waiting for it.
    /// </summary>
    private const int AnimationSettleFrames = 2;

    [Header("Buff")]
    [SerializeField]
    [SaveField(1, 5, displayName: "buff reach", description: "The range around the dog in which the other enemies get the buff.")]
    private float buffReach = 3f;

    [SerializeField]
    [SaveField(1, 3, displayName: "buff speed", description: "The amount of buff chances per second.")]
    private float buffSpeed = 2f;

    [SerializeField]
    [Tooltip("The effect the other enemies in reach receive, normally a damage dealt up effect.")]
    private StatusEffectDefinition buffEffect;

    [SerializeField]
    [SaveField(displayName: "buff amount", description: "The level of the buff effect the other enemies in reach get, from I to V.")]
    private StatusEffectLevel buffAmount = StatusEffectLevel.I;

    [SerializeField]
    [Min(0f)]
    [SaveField(0, 300, displayName: "buff length (s)", description: "How long the buff lasts after the dog sends it out, in seconds. Zero lasts until the effect is removed, like the potion.")]
    private float buffLength = 5f;

    [Header("Wave")]
    [SerializeField]
    [Tooltip("The wave prefab that spreads to the buff reach when the dog buffs. Leave empty to buff without a wave.")]
    private ParticleWave wavePrefab;

    [Header("Animation")]
    [SerializeField]
    private Animator animator;

    private bool isBarking;
    private float nextBuffTime;
    private string currentAnimation;
    private string warnedAnimation;

    /// <inheritdoc/>
    public override void Tick()
    {
        if (this.isBarking || Time.time < this.nextBuffTime)
        {
            return;
        }

        if (this.Body == null)
        {
            return;
        }

        // A fear or another effect can take the attack away for a moment.
        if (!this.Body.CanAttack)
        {
            this.nextBuffTime = Time.time + 0.5f;
            return;
        }

        this.nextBuffTime = Time.time + this.GetBuffInterval();

        // Each time the interval expires, only bark with a certain chance.
        if (!this.RollAttack())
        {
            return;
        }

        this.StartCoroutine(this.Bark());
    }

    /// <summary>
    /// Initializes the head, shows the idle animation and schedules the first
    /// wave.
    /// </summary>
    protected override void OnAttached()
    {
        if (this.animator == null)
        {
            this.animator = this.GetComponent<Animator>();
        }

        this.isBarking = false;
        this.currentAnimation = null;
        this.nextBuffTime = Time.time + this.GetBuffInterval();

        this.UpdateSortingOrder();
        this.RefreshAnimation();
    }

    /// <summary>
    /// Updates the head when its facing direction changes. The attack animation
    /// keeps the direction it started in until it has finished.
    /// </summary>
    protected override void OnFacingDirectionChanged()
    {
        this.UpdateSortingOrder();

        if (!this.isBarking)
        {
            this.RefreshAnimation();
        }
    }

    /// <summary>
    /// Gets the time until the next buff from the buff speed, which counts
    /// chances per second, and from the attack speed effects of the body.
    /// </summary>
    /// <returns>The time to wait before the next buff, in seconds.</returns>
    private float GetBuffInterval()
    {
        return this.GetRandomAttackInterval(this.buffSpeed);
    }

    /// <summary>
    /// Sends out the wave, buffs every other enemy in reach, plays the attack
    /// animation and returns to the idle animation afterwards.
    /// </summary>
    /// <returns>An enumerator for the attack.</returns>
    private IEnumerator Bark()
    {
        string attackAnimation = "Attack" + this.FacingDirection;

        this.isBarking = true;

        this.PlayWave();
        this.BuffEnemies();
        this.Play(attackAnimation, true);
        this.UpdateSortingOrder();

        if (this.HasAnimation(attackAnimation))
        {
            yield return this.WaitForAnimation(attackAnimation);
        }

        this.isBarking = false;

        this.UpdateSortingOrder();
        this.RefreshAnimation();
    }

    /// <summary>
    /// Plays the wave prefab at the head and lets it spread to the buff reach.
    /// </summary>
    private void PlayWave()
    {
        if (this.wavePrefab == null)
        {
            return;
        }

        ParticleWave wave = Instantiate(
            this.wavePrefab,
            this.transform.position,
            Quaternion.identity);

        wave.Play(this.buffReach);
    }

    /// <summary>
    /// Applies the buff to every other enemy within the buff reach. The dog
    /// itself is not buffed.
    /// </summary>
    private void BuffEnemies()
    {
        if (this.buffEffect == null || this.Body == null)
        {
            return;
        }

        Vector2 origin = this.Body.transform.position;

        foreach (EnemyBody enemy in EnemyBody.ActiveEnemies)
        {
            if (enemy == null ||
                enemy == this.Body ||
                !enemy.isActiveAndEnabled ||
                !enemy.ExistsInWorld)
            {
                continue;
            }

            if (Vector2.Distance(origin, enemy.transform.position) > this.buffReach)
            {
                continue;
            }

            enemy.ApplyStatusEffect(
                this.buffEffect,
                this.buffLength,
                (int)this.buffAmount);
        }
    }

    /// <summary>
    /// Waits until the animator has entered the animation and has finished it.
    /// </summary>
    /// <param name="animationName">The animation that is played.</param>
    /// <returns>An enumerator for the waiting.</returns>
    private IEnumerator WaitForAnimation(string animationName)
    {
        // Unity enters the state on the next frame, so wait at most two.
        for (int frame = 0;
             frame < AnimationSettleFrames &&
             this.animator != null &&
             !this.animator.GetCurrentAnimatorStateInfo(0).IsName(animationName);
             frame++)
        {
            yield return null;
        }

        // Let the animation finish.
        while (this.animator != null &&
               this.animator.GetCurrentAnimatorStateInfo(0).IsName(animationName) &&
               this.animator.GetCurrentAnimatorStateInfo(0).normalizedTime < 1f)
        {
            yield return null;
        }
    }

    /// <summary>
    /// Shows the attack animation while the dog barks, and the idle animation
    /// of the facing direction otherwise.
    /// </summary>
    private void RefreshAnimation()
    {
        if (this.isBarking)
        {
            this.Play("Attack" + this.FacingDirection);
            return;
        }

        this.Play("Idle" + this.FacingDirection);
    }

    /// <summary>
    /// Plays an animation, unless it already runs. A missing state is warned
    /// about once, so nothing waits for an animation that does not exist.
    /// </summary>
    /// <param name="stateName">The name of the animation state.</param>
    /// <param name="restart">Whether to restart the animation when it already runs.</param>
    private void Play(string stateName, bool restart = false)
    {
        if (this.animator == null)
        {
            return;
        }

        if (!this.HasAnimation(stateName))
        {
            this.WarnMissingAnimation(stateName);
            return;
        }

        if (!restart && stateName == this.currentAnimation)
        {
            return;
        }

        this.animator.Play(stateName, 0, 0f);
        this.currentAnimation = stateName;
    }

    /// <summary>
    /// Gets a value indicating whether the animator has the given state.
    /// </summary>
    /// <param name="stateName">The name of the animation state.</param>
    /// <returns>True when the state exists.</returns>
    private bool HasAnimation(string stateName)
    {
        return this.animator != null &&
               this.animator.HasState(0, Animator.StringToHash(stateName));
    }

    /// <summary>
    /// Warns once about a state the animator does not have, naming the names
    /// the head expects.
    /// </summary>
    /// <param name="stateName">The missing animation state.</param>
    private void WarnMissingAnimation(string stateName)
    {
        if (stateName == this.warnedAnimation)
        {
            return;
        }

        this.warnedAnimation = stateName;

        Debug.LogWarning(
            "The dog head has no animation state '" + stateName + "'. The head expects Idle and Attack plus the direction, like the cow.",
            this);
    }
}
