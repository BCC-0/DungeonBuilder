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
    [Tooltip("How many seconds the wave takes to reach the attack range and fade out. The particle speed is calculated from it.")]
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

        this.EnableMooParticles();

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
    /// Gets the distance the particles start away from the head, which the
    /// wave does not have to travel to reach the attack range.
    /// </summary>
    /// <returns>The radius of the emission shape in world units.</returns>
    private float GetWaveStartRadius()
    {
        ParticleSystem.ShapeModule shape = this.mooParticles.shape;

        if (shape.shapeType != ParticleSystemShapeType.Circle)
        {
            return 0f;
        }

        Vector3 lossyScale = this.mooParticles.transform.lossyScale;
        float shapeScale = Mathf.Max(shape.scale.x, shape.scale.y);
        float transformScale = Mathf.Max(
            Mathf.Abs(lossyScale.x),
            Mathf.Abs(lossyScale.y));

        return shape.radius * shapeScale * transformScale;
    }

    /// <summary>
    /// Gets the factor the particle system applies to the start speed to get
    /// world units per second.
    /// </summary>
    /// <returns>The scale applied to the speed of the particles.</returns>
    private float GetSpeedScale()
    {
        ParticleSystem.MainModule main = this.mooParticles.main;

        if (main.simulationSpace == ParticleSystemSimulationSpace.World ||
            main.scalingMode == ParticleSystemScalingMode.Shape)
        {
            return 1f;
        }

        Vector3 scale = main.scalingMode == ParticleSystemScalingMode.Local
            ? this.mooParticles.transform.localScale
            : this.mooParticles.transform.lossyScale;

        return Mathf.Max(
            0.0001f,
            Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.y)));
    }

    /// <summary>
    /// Turns off every module that would change the distance the particles
    /// travel, so the distance is exactly the speed times the lifetime.
    /// </summary>
    private void LockWaveMotion()
    {
        ParticleSystem.MainModule main = this.mooParticles.main;
        main.gravityModifier = 0f;
        main.simulationSpeed = 1f;

        ParticleSystem.VelocityOverLifetimeModule velocity =
            this.mooParticles.velocityOverLifetime;
        velocity.enabled = false;

        ParticleSystem.LimitVelocityOverLifetimeModule limit =
            this.mooParticles.limitVelocityOverLifetime;
        limit.enabled = false;

        ParticleSystem.ForceOverLifetimeModule force =
            this.mooParticles.forceOverLifetime;
        force.enabled = false;

        ParticleSystem.NoiseModule noise = this.mooParticles.noise;
        noise.enabled = false;
    }

    /// <summary>
    /// Configures the wave so that it reaches the attack range in exactly the
    /// configured time, fully faded out at that moment, and plays it.
    /// </summary>
    private void PlayMooParticles()
    {
        if (this.mooParticles == null)
        {
            return;
        }

        float range = this.GetWaveRange();

        if (range <= 0f)
        {
            return;
        }

        this.mooParticles.Stop(
            true,
            ParticleSystemStopBehavior.StopEmittingAndClear);

        this.LockWaveMotion();

        float travelTime = Mathf.Max(0.01f, this.particleSpeed);
        float distance = Mathf.Max(0.01f, range - this.GetWaveStartRadius());

        ParticleSystem.MainModule main = this.mooParticles.main;
        main.startLifetime = travelTime;
        main.startSpeed = distance / travelTime / this.GetSpeedScale();

        ParticleSystem.ColorOverLifetimeModule fade =
            this.mooParticles.colorOverLifetime;

        fade.enabled = true;
        fade.color = new ParticleSystem.MinMaxGradient(this.BuildWaveFade());

        this.mooParticles.Play();
    }

    /// <summary>
    /// Turns the renderer of the wave back on. Consuming the head disables
    /// every renderer under it, and attaching the head only turns the sprite
    /// back on, so without this the wave stays off for good.
    /// </summary>
    private void EnableMooParticles()
    {
        if (this.mooParticles == null)
        {
            return;
        }

        ParticleSystemRenderer renderer =
            this.mooParticles.GetComponent<ParticleSystemRenderer>();

        if (renderer != null)
        {
            renderer.enabled = true;
        }
    }

    /// <summary>
    /// Builds the colour fade that turns the wave invisible by the time its
    /// particles have reached the attack range, which is the end of their life.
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