using System.Collections;
using UnityEngine;
using Direction = EnemyBody.Direction;

/// <summary>
/// The cow head. It lets out a moo now and then while it sees the player,
/// which weakens the damage the player deals for a while.
/// </summary>
public class CowHead : EnemyHead
{
    /// <summary>
    /// How many frames the animator may need to enter the moo animation before
    /// the head stops waiting for it.
    /// </summary>
    private const int MooAnimationSettleFrames = 2;

    /// <summary>
    /// The share of the wave lifetime spent travelling to the attack range.
    /// The rest of the lifetime fades the wave out where it has reached.
    /// </summary>
    private const float TravelLifetimeShare = 0.5f;

    [Header("Moo")]
    [SaveField(1, 3, displayName: "Attack speed", description: "The amount of attack chances per second.")]
    [SerializeField]
    private float attackSpeed = 2f;

    [Header("Attack Timing")]
    [SerializeField]
    [Range(0f, 1f)]
    [Tooltip("Chance to actually moo each time the attack interval expires.")]
    private float attackChance = 1f / 3f;

    [SerializeField]
    [Range(0.5f, 1.5f)]
    private float minAttackIntervalMultiplier = 0.75f;

    [SerializeField]
    [Range(0.5f, 1.5f)]
    private float maxAttackIntervalMultiplier = 1.25f;

    [Header("Moo Wave")]
    [SerializeField]
    [Min(0.01f)]
    [Tooltip("How many seconds the wave takes to reach the attack range. The particle speed is calculated from it.")]
    private float particleSpeed = 0.5f;

    [SerializeField]
    private ParticleSystem mooParticles;

    [Header("Weakening")]
    [SerializeField]
    [Tooltip("The effect applied to the player when the cow moos, normally the weakness effect.")]
    private StatusEffectDefinition weaknessEffect;

    [SerializeField]
    [SaveField(displayName: "weakening amount", description: "The level of the weakness effect the player gets when the cow moos, from I to V.")]
    private StatusEffectLevel weakeningAmount = StatusEffectLevel.I;

    [SerializeField]
    [Min(0f)]
    [SaveField(0, 300, displayName: "effect length (s)", description: "How long the weakness lasts after a moo, in seconds. Zero lasts until the effect is removed, like the potion.")]
    private float effectLength = 5f;

    [Header("Animation")]
    [SerializeField]
    private Animator animator;

    private bool isMooing;
    private float nextMooTime;
    private string currentAnimation;
    private string warnedAnimation;

    /// <inheritdoc/>
    public override void Tick()
    {
        if (this.isMooing || Time.time < this.nextMooTime)
        {
            return;
        }

        this.TryMoo();
    }

    /// <inheritdoc/>
    protected override void OnAttached()
    {
        if (this.animator == null)
        {
            this.animator = this.GetComponent<Animator>();
        }

        if (this.mooParticles == null)
        {
            this.mooParticles = this.GetComponentInChildren<ParticleSystem>(true);
        }

        if (this.mooParticles != null)
        {
            ParticleSystem.MainModule main = this.mooParticles.main;
            main.loop = false;
            main.playOnAwake = false;
            this.mooParticles.Stop(
                true,
                ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        this.isMooing = false;
        this.currentAnimation = null;
        this.nextMooTime = Time.time + this.GetMooInterval();

        this.UpdateSortingOrder();
        this.RefreshAnimation();
    }

    /// <summary>
    /// Updates the head when its facing direction changes. The moo animation
    /// keeps the direction it started in until it has finished.
    /// </summary>
    protected override void OnFacingDirectionChanged()
    {
        this.UpdateSortingOrder();

        if (!this.isMooing)
        {
            this.RefreshAnimation();
        }
    }

    /// <summary>
    /// Gets the time until the next moo chance from the attack speed, the same
    /// way the chicken head gets its attack interval.
    /// </summary>
    /// <returns>The time to wait before the next moo, in seconds.</returns>
    private float GetMooInterval()
    {
        // The attack speed counts chances per second, so the base interval is
        // its inverse. Randomize the delay around that base interval.
        float baseInterval = 1f / Mathf.Max(0.1f, this.attackSpeed);

        float minMultiplier = Mathf.Min(
            this.minAttackIntervalMultiplier,
            this.maxAttackIntervalMultiplier);

        float maxMultiplier = Mathf.Max(
            this.minAttackIntervalMultiplier,
            this.maxAttackIntervalMultiplier);

        return baseInterval * Random.Range(minMultiplier, maxMultiplier);
    }

    /// <summary>
    /// Moos when the player is in sight and the attack chance rolls true,
    /// weakens the damage of the player and schedules the next moo chance.
    /// </summary>
    private void TryMoo()
    {
        if (this.Body == null || !this.Body.CanAttack)
        {
            this.nextMooTime = Time.time + 0.5f;
            return;
        }

        if (!this.Body.IsPlayerDetected)
        {
            this.nextMooTime = Time.time + 0.5f;
            return;
        }

        CrawlerPlayerData player = this.FindPlayer();

        if (player == null)
        {
            // A fear or confusion redirects the target to a point without a
            // player, so check again soon instead of mooing at nothing.
            this.nextMooTime = Time.time + 0.5f;
            return;
        }

        float interval = this.GetMooInterval();

        // Each time the interval expires, only moo with a certain chance.
        // Otherwise wait for the next interval and roll again, so the attack
        // speed means chances per second instead of guaranteed moos.
        if (Random.value > this.attackChance)
        {
            this.nextMooTime = Time.time + interval;
            return;
        }

        this.nextMooTime = Time.time + interval;

        if (this.weaknessEffect != null)
        {
            player.ApplyStatusEffect(
                this.weaknessEffect,
                this.effectLength,
                (int)this.weakeningAmount);
        }

        this.StartCoroutine(this.Moo());
    }

    /// <summary>
    /// Gets the player the body reacts to, or null when there is none.
    /// </summary>
    /// <returns>The data of the player that is in sight.</returns>
    private CrawlerPlayerData FindPlayer()
    {
        Transform target = this.Body != null
            ? this.Body.PlayerTransform
            : null;

        return target != null
            ? target.GetComponentInParent<CrawlerPlayerData>()
            : null;
    }

    /// <summary>
    /// Plays the moo animation and returns to the idle animation afterwards.
    /// </summary>
    /// <returns>An enumerator for the moo.</returns>
    private IEnumerator Moo()
    {
        // The moo is an attack, so it uses the shared attack naming.
        string attackAnimation = "Attack" + this.FacingDirection;

        this.isMooing = true;

        this.PlayMooParticles();
        this.Play(attackAnimation, true);
        this.UpdateSortingOrder();

        if (this.HasAnimation(attackAnimation))
        {
            yield return this.WaitForAnimation(attackAnimation);
        }

        this.isMooing = false;

        this.UpdateSortingOrder();
        this.RefreshAnimation();
    }

    /// <summary>
    /// Gets the range the wave has to reach, which is the range within which
    /// the body sees the player.
    /// </summary>
    /// <returns>The attack range in world units.</returns>
    private float GetWaveRange()
    {
        return this.Body != null ? this.Body.DetectionRange : 0f;
    }

    /// <summary>
    /// Plays the weakening wave, scaled so it reaches the attack range in
    /// exactly the configured particle speed and fades out after that.
    /// </summary>
    private void PlayMooParticles()
    {
        if (this.mooParticles == null)
        {
            return;
        }

        float reachTime = Mathf.Max(0.01f, this.particleSpeed);
        float range = this.GetWaveRange();

        if (range <= 0f)
        {
            return;
        }

        // The particles fly straight out of the circle, so the distance they
        // cover is the speed times the lifetime. The wave travels for the
        // configured time and fades out over the same time afterwards, which
        // makes it reach the attack range at exactly the configured time.
        ParticleSystem.MainModule main = this.mooParticles.main;
        main.startSpeed = range / reachTime;
        main.startLifetime = reachTime / TravelLifetimeShare;

        ParticleSystem.ColorOverLifetimeModule fade =
            this.mooParticles.colorOverLifetime;

        fade.enabled = true;
        fade.color = new ParticleSystem.MinMaxGradient(this.BuildWaveFade());

        this.mooParticles.Stop(
            true,
            ParticleSystemStopBehavior.StopEmittingAndClear);
        this.mooParticles.Play();
    }

    /// <summary>
    /// Builds the colour fade that keeps the wave visible until it reaches the
    /// attack range and fades it out afterwards.
    /// </summary>
    /// <returns>The gradient of the wave over its lifetime.</returns>
    private Gradient BuildWaveFade()
    {
        Gradient gradient = new Gradient();

        GradientColorKey[] colorKeys = new GradientColorKey[]
        {
            new GradientColorKey(Color.white, 0f),
            new GradientColorKey(Color.white, 1f),
        };

        GradientAlphaKey[] alphaKeys = new GradientAlphaKey[]
        {
            new GradientAlphaKey(1f, 0f),
            new GradientAlphaKey(1f, TravelLifetimeShare),
            new GradientAlphaKey(0f, 1f),
        };

        gradient.SetKeys(colorKeys, alphaKeys);

        return gradient;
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
             frame < MooAnimationSettleFrames &&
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
    /// Shows the moo animation while mooing, and the idle animation of the
    /// facing direction otherwise.
    /// </summary>
    private void RefreshAnimation()
    {
        if (this.isMooing)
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
            "The cow head has no animation state '" + stateName + "'. The head expects Idle and Attack plus the direction, like the other heads.",
            this);
    }
}
