using UnityEngine;
using UnityEngine.Serialization;

/// <summary>
/// The ram head. It attacks as soon as the player stands directly in front of
/// it: on the same row or column as its face, within the eyesight length and
/// without a wall in between. The body holds still for the attack start
/// animation, then charges at the charge speed to the spot the target stood on
/// when the attack started, while the attack animation plays. The charge ends
/// when the ram reaches that spot or hits something in front of it. Touching a
/// wall on the side does not end the charge. When the target left the
/// spot, the ram charges twice that distance instead. Every hit pushes the ram
/// back before it may attack again.
/// </summary>
public class RamHead : EnemyHead
{
    /// <summary>
    /// How many frames the animator has to reach the start animation before the
    /// code stops waiting for it.
    /// </summary>
    private const int StartAttackSettleFrames = 2;

    /// <summary>
    /// How long the attack waits for a start animation that reports no length,
    /// in seconds.
    /// </summary>
    private const float StartAttackMinimumLength = 0.05f;

    /// <summary>
    /// How far the player may stand beside the line of sight, in world units,
    /// and still count as directly in front of the ram. Half a tile keeps the
    /// neighbouring rows and columns out of the eyesight.
    /// </summary>
    private const float EyesightLineTolerance = 0.5f;

    /// <summary>
    /// The attack speed at which the charge animation plays at its authored
    /// speed. A higher attack speed plays it proportionally faster.
    /// </summary>
    private const float StandardAttackSpeed = 2f;

    /// <summary>
    /// How many times the distance to the spot the target stood on the ram
    /// charges when the target has left that spot, so the charge runs past the
    /// old spot instead of stopping on it.
    /// </summary>
    private const float MovedTargetRunMultiplier = 2f;

    /// <summary>
    /// How far the target may move from the spot it stood on when the attack
    /// started, in world units, before the ram doubles the distance it charges.
    /// Half a tile keeps a target that only jitters in place from stretching
    /// every charge.
    /// </summary>
    private const float MovedTargetTolerance = 0.5f;

    [Header("Eyesight")]
    [SerializeField]
    [SaveField(1, 15, displayName: "eyesight length", description: "How far the ram can see. The ram attacks as soon as the player is in sight and no wall blocks the view.")]
    private float eyesightLength = 8f;

    [Header("Attack")]
    [SerializeField]
    [SaveField(1, 3, displayName: "attack speed", description: "The amount of attack chances per second.")]
    private float attackSpeed = StandardAttackSpeed;

    [SerializeField]
    [FormerlySerializedAs("attackingSpeed")]
    [SaveField(1, 7, displayName: "charge speed", description: "The speed the body has while it charges towards the player during an attack.")]
    private float chargeSpeed = 4f;

    [Header("Knockback")]
    [SerializeField]
    [Range(1f, 10f)]
    [Tooltip("How hard the ram pushes itself back after its charge hits something. This is set per prefab in the inspector and is not saved in the builder.")]
    private float knockbackForce = 5.5f;

    [Header("Damage")]
    [SerializeField]
    [SaveField(1, 100, displayName: "damage", description: "The damage the charge deals to the player on contact.")]
    private float contactDamage = 20f;

    [SerializeField]
    [SaveField(1, 10, displayName: "knockback", description: "How hard the ram pushes the player back when its charge hits.")]
    private float playerKnockback = 5.5f;

    [Header("Animation")]
    [SerializeField]
    private Animator animator;

    private bool isAttacking;
    private bool isCharging;
    private bool chargeExtended;
    private Vector2 attackTargetPosition;
    private Vector2 chargeStartPosition;
    private Vector2 chargeDirection;
    private float chargeDistance;
    private int attackStartFrame;
    private float startAttackEndTime;
    private float nextAttackTime;
    private string currentAnimation;
    private string warnedAnimation;

    /// <summary>
    /// Gets a value indicating whether the ram is attacking, so the body should
    /// face the player.
    /// </summary>
    public bool IsAttacking => this.isAttacking;

    /// <summary>
    /// Gets a value indicating whether the start animation has played, so the
    /// body should charge towards the player.
    /// </summary>
    public bool IsCharging => this.isCharging;

    /// <summary>
    /// Gets the speed the body moves at while it charges.
    /// </summary>
    public float ChargeSpeed => this.chargeSpeed;

    /// <summary>
    /// Gets the playback speed of the body animation while the ram charges. It
    /// follows the effective attack speed of the cooldown, so attack speed
    /// status effects speed up the charge as well.
    /// </summary>
    public float ChargeAnimationSpeed
    {
        get
        {
            float interval = this.ScaleAttackInterval(
                1f / Mathf.Max(this.attackSpeed, 0.01f));

            return interval > 0f
                ? (1f / interval) / StandardAttackSpeed
                : 1f;
        }
    }

    /// <summary>
    /// Gets the eyesight length, including status effect multipliers such as
    /// blindness.
    /// </summary>
    private float EffectiveEyesightLength =>
        this.Body != null && this.Body.StatusEffects != null
            ? this.eyesightLength * this.Body.StatusEffects.VisionMultiplier
            : this.eyesightLength;

    /// <summary>
    /// Gets a value indicating whether the ram still has to wait before it may
    /// attack again.
    /// </summary>
    private bool IsOnCooldown => Time.time < this.nextAttackTime;

    /// <summary>
    /// Gets the spot the target stands on right now, or the position of the ram
    /// when there is no target to look at.
    /// </summary>
    private Vector2 TargetPosition
    {
        get
        {
            Transform target = this.Body != null ? this.Body.PlayerTransform : null;

            return target != null ? (Vector2)target.position : this.Origin;
        }
    }

    /// <summary>
    /// Gets the unit vector of the direction the head faces.
    /// </summary>
    private Vector2 FacingVector => this.FacingDirection switch
    {
        EnemyBody.Direction.Right => Vector2.right,
        EnemyBody.Direction.Left => Vector2.left,
        EnemyBody.Direction.Up => Vector2.up,
        _ => Vector2.down
    };

    /// <summary>
    /// Checks every frame whether the player stands directly in sight and starts
    /// the attack when it does, switches from the start animation to the attack
    /// loop once the start has played, and ends the attack when the charge ran
    /// its distance. The ram no longer stops early when the player leaves the
    /// line of sight. While the cooldown of the last attack runs, the ram
    /// wanders and does not attack.
    /// </summary>
    public override void Tick()
    {
        this.FacePlayerLineWhenAlerted();

        bool canAttack = this.CanSeePlayer() && !this.IsOnCooldown;

        if (this.isAttacking && this.CanEndAttack())
        {
            this.EndAttack();
        }
        else if (!this.isAttacking && canAttack)
        {
            this.BeginAttack();
        }

        if (this.isAttacking)
        {
            this.UpdateAttackAnimation();
        }
    }

    /// <summary>
    /// Ends the attack because the charge hit something, damages the player when
    /// it was the player, pushes the ram back and starts the cooldown before it
    /// may attack again.
    /// </summary>
    /// <param name="player">The player that was hit, or null when the ram hit something else.</param>
    public void OnAttackHit(CrawlerPlayerData player)
    {
        if (!this.isAttacking)
        {
            return;
        }

        this.EndAttack();
        this.DamagePlayer(player);
        this.PushBack();
    }

    /// <summary>
    /// Charges the body along the line that was locked when the charge began,
    /// even after the target left it, and holds the body still during the start
    /// animation. The body itself does not need to know about the ram for this.
    /// </summary>
    /// <param name="direction">The direction the body should move in.</param>
    /// <param name="speed">The speed the body should move at.</param>
    /// <returns>True while the ram attacks.</returns>
    public override bool TryGetMovement(out Vector2 direction, out float speed)
    {
        if (!this.isAttacking)
        {
            direction = Vector2.zero;
            speed = 0f;
            return false;
        }

        direction = this.isCharging ? this.chargeDirection : this.FacingVector;
        speed = this.isCharging ? this.chargeSpeed : 0f;
        return true;
    }

    /// <summary>
    /// Ends the charge on the player and damages it. The body of the ram head
    /// does not have to look for the player itself for this.
    /// </summary>
    /// <param name="player">The player that touches the body.</param>
    public override void OnContactPlayer(CrawlerPlayerData player)
    {
        if (this.isAttacking)
        {
            this.OnAttackHit(player);
        }
    }

    /// <summary>
    /// Ends the charge when the ram runs front-first into an obstacle, without
    /// dealing damage. Side contact and contact during the start animation are
    /// ignored, so grazing a wall does not stop the charge.
    /// </summary>
    /// <param name="collision">The collision with the obstacle.</param>
    public override void OnContactObstacle(Collision2D collision)
    {
        if (!this.isCharging || collision.contactCount == 0)
        {
            return;
        }

        ContactPoint2D contact = collision.GetContact(0);

        // The normal points out of the obstacle. A wall in front of the charge
        // therefore points against the charge direction.
        if (Vector2.Dot(contact.normal, this.chargeDirection) > -0.5f)
        {
            return;
        }

        this.OnAttackHit(null);
    }

    /// <summary>
    /// Ends the charge and bounces the ram back when it is hit during the charge.
    /// </summary>
    /// <param name="damage">The damage the body is about to receive.</param>
    public override void OnDamageReceived(ref DamageInfo damage)
    {
        if (this.isCharging)
        {
            this.OnAttackHit(null);
        }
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
        this.isCharging = false;
        this.startAttackEndTime = 0f;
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
    /// Gets a value indicating whether the player stands directly on the line
    /// the ram faces, within the eyesight, and nothing blocks the view. A
    /// revealed target, such as an alerted one, is seen through walls, but it
    /// still has to stand on that line.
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

        Vector2 origin = this.Origin;
        Vector2 targetPosition = target.position;
        Vector2 facing = this.FacingVector;
        Vector2 toTarget = targetPosition - origin;

        float distanceInFront = Vector2.Dot(toTarget, facing);

        if (distanceInFront <= 0f || distanceInFront > this.EffectiveEyesightLength)
        {
            return false;
        }

        Vector2 sidewaysOffset = toTarget - (facing * distanceInFront);

        if (sidewaysOffset.sqrMagnitude > EyesightLineTolerance * EyesightLineTolerance)
        {
            return false;
        }

        if (this.Body.StatusEffects != null && this.Body.StatusEffects.RevealsTarget)
        {
            return true;
        }

        return EnemyBody.HasClearView(origin, targetPosition);
    }

    /// <summary>
    /// Turns the ram towards the row or column the player stands in while an
    /// alert effect reveals the target, so it finds the line it can charge along
    /// on its own.
    /// </summary>
    private void FacePlayerLineWhenAlerted()
    {
        if (this.Body == null ||
            this.Body.StatusEffects == null ||
            !this.Body.StatusEffects.RevealsTarget)
        {
            return;
        }

        Transform target = this.Body.PlayerTransform;

        if (target == null)
        {
            return;
        }

        this.Body.FaceDirection((Vector2)target.position - this.Origin);
    }

    /// <summary>
    /// Starts the attack and remembers the spot the target stands on, so the
    /// charge keeps running to that spot after the target leaves it.
    /// </summary>
    private void BeginAttack()
    {
        this.isAttacking = true;
        this.isCharging = false;
        this.chargeExtended = false;
        this.attackTargetPosition = this.TargetPosition;
        this.attackStartFrame = Time.frameCount;
        this.startAttackEndTime = 0f;
        this.RefreshAnimation();
    }

    /// <summary>
    /// Ends the attack and starts the cooldown before the ram may attack again.
    /// </summary>
    private void EndAttack()
    {
        this.isAttacking = false;
        this.isCharging = false;
        this.StartCooldown();
        this.RefreshAnimation();
    }

    /// <summary>
    /// Pushes the ram back the way its attack pushes it back after a hit, using
    /// the inspector knockback of the head.
    /// </summary>
    private void PushBack()
    {
        if (this.Body != null)
        {
            this.Body.ApplyKnockback(this.FacingVector * -1f, this.knockbackForce);
        }
    }

    /// <summary>
    /// Gets a value indicating whether the current attack is over: the charge
    /// ran its distance, the body cannot move anymore, or a status effect took
    /// the attack away from the ram.
    /// </summary>
    /// <returns>True when the attack has to end.</returns>
    private bool CanEndAttack()
    {
        if (this.Body == null || !this.Body.CanAttack)
        {
            return true;
        }

        return this.isCharging &&
            (!this.Body.CanMove || this.HasFinishedCharge());
    }

    /// <summary>
    /// Gets a value indicating whether the charge covered the whole distance it
    /// needs: first to the spot the target stood on, and then, when the target
    /// left that spot, twice that distance instead.
    /// </summary>
    /// <returns>True when the ram may stop.</returns>
    private bool HasFinishedCharge()
    {
        float travelled = Vector2.Dot(
            this.Origin - this.chargeStartPosition,
            this.chargeDirection);

        if (travelled < this.chargeDistance)
        {
            return false;
        }

        if (!this.chargeExtended && this.HasTargetMoved())
        {
            this.chargeExtended = true;
            this.chargeDistance =
                this.chargeDistance * MovedTargetRunMultiplier;
            return false;
        }

        return true;
    }

    /// <summary>
    /// Gets a value indicating whether the target left the spot it stood on when
    /// the attack started.
    /// </summary>
    /// <returns>True when the target is no longer on that spot.</returns>
    private bool HasTargetMoved()
    {
        return Vector2.Distance(this.TargetPosition, this.attackTargetPosition) >
            MovedTargetTolerance;
    }

    /// <summary>
    /// Switches to the attack loop once the start animation has played for its
    /// whole length. The start animation may loop in the animator, so the switch
    /// is timed with the length of the state instead of its normalized time,
    /// which starts over on every loop.
    /// </summary>
    private void UpdateAttackAnimation()
    {
        if (this.isCharging ||
            this.attackStartFrame + StartAttackSettleFrames > Time.frameCount)
        {
            return;
        }

        if (this.animator == null)
        {
            this.BeginCharging();
            return;
        }

        AnimatorStateInfo state = this.animator.GetCurrentAnimatorStateInfo(0);

        if (state.shortNameHash != Animator.StringToHash("StartAttack" + this.FacingDirection))
        {
            // The animator already moved on, or the start animation does not
            // exist, so the attack loop is shown right away.
            this.BeginCharging();
            return;
        }

        if (this.startAttackEndTime <= 0f)
        {
            this.startAttackEndTime = Time.time + Mathf.Max(state.length, StartAttackMinimumLength);
            return;
        }

        if (Time.time >= this.startAttackEndTime)
        {
            this.BeginCharging();
        }
    }

    /// <summary>
    /// Shows the attack loop, lets the body start charging and locks the line
    /// the charge runs along together with the distance to the spot the target
    /// stood on when the attack started.
    /// </summary>
    private void BeginCharging()
    {
        this.isCharging = true;
        this.chargeStartPosition = this.Origin;
        this.chargeDirection = this.FacingVector;
        this.chargeDistance = Mathf.Max(
            0f,
            Vector2.Dot(
                this.attackTargetPosition - this.chargeStartPosition,
                this.chargeDirection));
        this.RefreshAnimation();
    }

    /// <summary>
    /// Starts the wait before the ram may attack again. The attack speed is the
    /// amount of attacks per second, and the attack speed multiplier of status
    /// effects stretches the wait.
    /// </summary>
    private void StartCooldown()
    {
        this.nextAttackTime = Time.time +
            this.ScaleAttackInterval(1f / Mathf.Max(this.attackSpeed, 0.01f));
    }

    /// <summary>
    /// Damages the player the charge just hit, scaled by the damage dealt
    /// multiplier of the body, like the egg of the chicken.
    /// </summary>
    /// <param name="player">The player that was hit, or null when the ram hit something else.</param>
    private void DamagePlayer(CrawlerPlayerData player)
    {
        if (player == null || this.contactDamage <= 0f || this.Body == null)
        {
            return;
        }

        CrawlerPlayerHandler handler = player.GetComponent<CrawlerPlayerHandler>();

        if (handler == null)
        {
            return;
        }

        handler.TakeDamage(new DamageInfo(
            this.contactDamage * this.Body.DamageMultiplier,
            this.FacingVector,
            Team.Enemy,
            true,
            this.Body,
            this.playerKnockback));
    }

    /// <summary>
    /// Shows the attack start once, then the attack loop while the ram attacks,
    /// and the idle animation of the facing direction otherwise.
    /// </summary>
    private void RefreshAnimation()
    {
        if (!this.isAttacking)
        {
            this.Play("Idle" + this.FacingDirection);
            return;
        }

        this.Play((this.isCharging ? "Attack" : "StartAttack") + this.FacingDirection);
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
            "The ram head has no animation state '" + stateName + "'. The head expects Idle, StartAttack and Attack plus the direction, like the chicken.",
            this);
    }
}
