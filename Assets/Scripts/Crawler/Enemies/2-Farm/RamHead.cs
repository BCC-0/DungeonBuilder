using UnityEngine;

/// <summary>
/// The ram head. It attacks as soon as it sees the player: while the player is
/// within the eyesight length and no wall blocks the view, the body charges
/// towards the player at the attacking speed. The attack ends immediately when
/// the player is out of sight again.
/// </summary>
public class RamHead : EnemyHead
{
    [Header("Eyesight")]
    [SerializeField]
    [SaveField(1f, 20f, displayName: "eyesight length", description: "How far the ram can see. The ram attacks as soon as the player is in sight and no wall blocks the view.")]
    private float eyesightLength = 8f;

    [Header("Attack")]
    [SerializeField]
    [SaveField(1f, 15f, displayName: "attacking speed", description: "The speed the body has while it attacks, walking towards its target.")]
    private float attackingSpeed = 7f;

    [Header("Animation")]
    [SerializeField]
    private Animator animator;

    private bool isAttacking;
    private string currentAnimation;
    private string warnedAnimation;

    /// <summary>
    /// Gets a value indicating whether the ram is attacking, so the body should
    /// walk towards the player.
    /// </summary>
    public bool IsAttacking => this.isAttacking;

    /// <summary>
    /// Gets the speed the body moves at while it attacks.
    /// </summary>
    public float AttackingSpeed => this.attackingSpeed;

    /// <summary>
    /// Gets the eyesight length, including status effect multipliers such as
    /// blindness.
    /// </summary>
    private float EffectiveEyesightLength =>
        this.Body != null && this.Body.StatusEffects != null
            ? this.eyesightLength * this.Body.StatusEffects.VisionMultiplier
            : this.eyesightLength;

    /// <summary>
    /// Checks every frame whether the player is in sight and starts or stops
    /// the attack immediately when that changes.
    /// </summary>
    public override void Tick()
    {
        bool canSeePlayer = this.CanSeePlayer();

        if (canSeePlayer == this.isAttacking)
        {
            return;
        }

        this.isAttacking = canSeePlayer;
        this.RefreshAnimation();
    }

    /// <summary>
    /// Initializes the head and shows the idle animation of the current
    /// direction.
    /// </summary>
    protected override void OnAttached()
    {
        if (this.animator == null)
        {
            this.animator = this.GetComponent<Animator>();
        }

        this.isAttacking = false;
        this.currentAnimation = null;

        this.UpdateSortingOrder();
        this.RefreshAnimation();
    }

    /// <summary>
    /// Keeps the attack animation aimed at the direction the body faces.
    /// </summary>
    protected override void OnFacingDirectionChanged()
    {
        this.UpdateSortingOrder();
        this.RefreshAnimation();
    }

    /// <summary>
    /// Gets a value indicating whether the player is within the eyesight and
    /// nothing blocks the view. A revealed target, such as an alerted one, is
    /// always seen.
    /// </summary>
    /// <returns>True when the ram head can see the player.</returns>
    private bool CanSeePlayer()
    {
        if (this.Body == null || !this.Body.CanAttack)
        {
            return false;
        }

        Transform target = this.Body.PlayerTransform;

        if (target == null)
        {
            return false;
        }

        if (this.Body.StatusEffects != null && this.Body.StatusEffects.RevealsTarget)
        {
            return true;
        }

        Vector2 origin = this.Origin;
        Vector2 targetPosition = target.position;

        if (Vector2.Distance(origin, targetPosition) > this.EffectiveEyesightLength)
        {
            return false;
        }

        return EnemyBody.HasClearView(origin, targetPosition);
    }

    /// <summary>
    /// Shows the attack animation while the ram attacks, and the idle
    /// animation of the facing direction otherwise.
    /// </summary>
    private void RefreshAnimation()
    {
        this.Play((this.isAttacking ? "Attack" : "Idle") + this.FacingDirection);
    }

    /// <summary>
    /// Plays an animation, unless it already runs. A missing state is warned
    /// about once, so nothing waits for an animation that does not exist.
    /// </summary>
    /// <param name="stateName">The name of the animation state.</param>
    private void Play(string stateName)
    {
        if (this.animator == null || stateName == this.currentAnimation)
        {
            return;
        }

        if (!this.animator.HasState(0, Animator.StringToHash(stateName)))
        {
            this.WarnMissingAnimation(stateName);
            return;
        }

        this.animator.Play(stateName, 0, 0f);
        this.currentAnimation = stateName;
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
            "The ram head has no animation state '" + stateName + "'. The head expects Idle and Attack plus the direction, like the chicken.",
            this);
    }
}
