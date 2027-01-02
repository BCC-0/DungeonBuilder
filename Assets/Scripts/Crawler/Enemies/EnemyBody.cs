using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Base class for all enemies. The body is the enemy itself: it has the
/// health, moves, takes damage and reacts when the player touches it. It
/// consumes an <see cref="EnemyHead"/> that decides when and how it acts.
/// </summary>
[RequireComponent(typeof(SortingGroup))]
public abstract class EnemyBody : StatusEffectEntity, IDamageable
{
    /// <summary>
    /// How much of the normal movement speed an enemy uses while it wanders.
    /// </summary>
    private const float WanderSpeedMultiplier = 0.5f;

    private const float SuffocationDamageFraction = 0.1f;

    private const float SuffocationInterval = 1f;

    private const float StuckPenetrationDepth = 0.05f;

    private const float StuckGraceDuration = 0.2f;

    private const float FallShrinkDuration = 0.5f;

    private const float DamageAlertDuration = 5f;

    private static int wallLayerMask;

    private static List<EnemyBody> activeEnemies = new List<EnemyBody>();

    /// <summary>
    /// The colliders that are read by the overlap check for the player.
    /// </summary>
    private readonly Collider2D[] contactBuffer = new Collider2D[8];

    [SaveField(priority: 10, displayName: "Name", description: "The name of this enemy.")]
    private string displayName;

    /// <summary>
    /// The maximum health.
    /// </summary>
    [SerializeField]
    [SaveField(1, 100, priority: 7, displayName: "health", description: "The max amount of health the enemy can have.")]
    private float maxHealth = 50f;

    /// <summary>
    /// The movement speed.
    /// </summary>
    [SerializeField]
    [SaveField(1, 7, priority: 6, displayName: "speed", description: "The speed the enemy moves at.")]
    private float moveSpeed = 4f;

    /// <summary>
    /// The distance within which the enemy detects the player. Outside of
    /// this range the enemy wanders instead of reacting to the player.
    /// </summary>
    [SerializeField]
    [SaveField(1, 15, priority: 5, displayName: "range", description: "The range from where the enemy can spot the player.")]
    private float detectionRange = 8f;

    /// <summary>
    /// The head that is attached to this body.
    /// </summary>
    [SerializeField]
    [SaveField(referenceMode: ReferenceMode.Consuming, priority: 9, description: "The head attached to this body. Each enemy needs a body and a head.")]
    private EnemyHead head;

    /// <summary>
    /// The transform under which the head is instantiated.
    /// </summary>
    [SerializeField]
    private Transform headAnchor;

    [Header("Head Anchor Positions")]
    [SerializeField]
    private Vector3 headDownPosition;

    [SerializeField]
    private Vector3 headRightPosition;

    [SerializeField]
    private Vector3 headUpPosition;

    [SerializeField]
    private Vector3 headLeftPosition;

    [Header("Direction Switching")]
    [SerializeField]
    private float directionSwitchDelay = 0.2f;

    [Header("Bobbing")]
    [SerializeField]
    private Transform visualRoot;
    [SerializeField]
    private float bobHeight = 0.05f;
    [SerializeField]
    private float bobSpeed = 12f;

    [Header("Knockback")]
    [SerializeField]
    private bool canReceiveKnockback = true;

    [Header("World UI")]
    [SerializeField]
    private GameObject worldUIPrefab;

    [SerializeField]
    private Vector2 worldUIOffset = new Vector2(0f, 2f);

    private EntityWorldUI entityWorldUI;

    [Header("Death")]
    [SerializeField]
    [Tooltip("Optional effect that bursts into the pixels of this enemy when it dies.")]
    private PixelBurstEffect deathBurstPrefab;

    [Header("World")]
    [SerializeField]
    private SaveableTilemap tilemap;

    private Transform redirectedPlayerTarget;

    private float bobTime;

    private float currentHealth;
    private float damageMultiplier = 1f;
    private CrawlerPlayerData player;
    private Transform threat;
    private float damageAlertTimer;
    private Direction direction = Direction.Down;
    private Direction visibleDirection = Direction.Down;
    private bool directionSwitchPending;
    private float directionSwitchTime;

    private Collider2D bodyCollider;
    private ContactFilter2D contactFilter;
    private bool isFalling;
    private bool isSuffocating;
    private float suffocationTimer;
    private float stuckTimer;
    private int stuckLayerMask;

    private Animator bodyAnimator;
    private bool bodyAnimationInitialized;
    private bool lastBodyAnimationMoving;
    private Direction lastBodyAnimationDirection;

    /// <summary>
    /// The four directions an enemy can face.
    /// Values correspond to the Animator direction parameter.
    /// </summary>
    public enum Direction
    {
        /// <summary>
        /// The down direction.
        /// </summary>
        Down = 0,

        /// <summary>
        /// The right direction.
        /// </summary>
        Right = 1,

        /// <summary>
        /// The up direction.
        /// </summary>
        Up = 2,

        /// <summary>
        /// The left direction.
        /// </summary>
        Left = 3,
    }

    /// <summary>
    /// Gets all enemies that are currently active, for range checks such as
    /// alerting or buffing other enemies.
    /// </summary>
    public static IReadOnlyList<EnemyBody> ActiveEnemies => activeEnemies;

    /// <summary>
    /// Gets the name of this enemy.
    /// </summary>
    public string DisplayName => this.displayName;

    /// <summary>
    /// Gets the local position of the head when the body faces down.
    /// </summary>
    public Vector3 HeadDownPosition => this.headDownPosition;

    /// <summary>
    /// Gets the team of this enemy.
    /// </summary>
    public override Team Team => Team.Enemy;

    /// <summary>
    /// Gets or sets the multiplier applied to all damage this enemy deals.
    /// Used for buffs.
    /// </summary>
    public float DamageMultiplier
    {
        get => this.damageMultiplier * (this.StatusEffects != null
            ? this.StatusEffects.DamageDealtMultiplier
            : 1f);
        set => this.damageMultiplier = Mathf.Max(0f, value);
    }

    /// <summary>
    /// Gets a value indicating whether this enemy can receive knockback.
    /// </summary>
    public bool CanReceiveKnockback => this.canReceiveKnockback;

    /// <summary>
    /// Gets a value indicating whether this enemy may attack. It may not while
    /// an effect prevents attacks or makes it run away.
    /// </summary>
    public bool CanAttack =>
        this.StatusEffects == null ||
        (!this.StatusEffects.PreventsAttack &&
         !this.StatusEffects.FleesFromAttacker);

    /// <summary>
    /// Gets a value indicating whether this enemy may walk. An effect can
    /// stop the movement without preventing anything else.
    /// </summary>
    public bool CanMove =>
        this.StatusEffects == null ||
        !this.StatusEffects.PreventsMovement;

    /// <summary>
    /// Gets the transform the enemy should react to. Usually the player, or
    /// null when there is no player. Status effects can move it to another
    /// position, so every enemy reacts to fear and confusion without extra
    /// code of its own.
    /// </summary>
    public Transform PlayerTransform
    {
        get
        {
            CrawlerPlayerData currentPlayer = this.Player;

            if (currentPlayer == null)
            {
                return null;
            }

            if (this.StatusEffects == null ||
                !this.StatusEffects.ChangesTargetPosition)
            {
                return currentPlayer.transform;
            }

            Vector3 targetPosition = currentPlayer.transform.position;
            float radius = Mathf.Clamp(this.detectionRange * 0.5f, 1f, 4f);

            if (this.StatusEffects.FleesFromAttacker)
            {
                Vector2 threatPosition = this.threat != null
                    ? (Vector2)this.threat.position
                    : (Vector2)targetPosition;

                Vector2 awayFromThreat = this.Origin - threatPosition;

                if (awayFromThreat.sqrMagnitude < 0.01f)
                {
                    awayFromThreat = Vector2.right;
                }

                // Keep running from the threat instead of walking to a point
                // next to it, which would move this enemy towards it again.
                targetPosition = this.Origin + (awayFromThreat.normalized *
                    (this.DetectionRange * 0.9f));
            }

            if (this.StatusEffects.ConfusesMovement)
            {
                targetPosition += Quaternion.Euler(0f, 0f, Time.time * 90f) *
                    (Vector3.right * radius);
            }

            this.RedirectedPlayerTarget.position = targetPosition;

            return this.RedirectedPlayerTarget;
        }
    }

    /// <summary>
    /// Gets the distance within which this enemy detects the player.
    /// </summary>
    public float DetectionRange => this.StatusEffects != null
        ? this.detectionRange * this.StatusEffects.VisionMultiplier
        : this.detectionRange;

    /// <summary>
    /// Gets a value indicating whether the player is within the detection
    /// range and no wall blocks the view. False when there is no player.
    /// </summary>
    public bool IsPlayerDetected
    {
        get
        {
            Transform playerTransform = this.PlayerTransform;

            if (playerTransform == null)
            {
                return false;
            }

            if (this.StatusEffects != null && this.StatusEffects.RevealsTarget)
            {
                return true;
            }

            if (this.damageAlertTimer > 0f)
            {
                return true;
            }

            Vector2 position = this.Rb != null
                ? this.Rb.position
                : this.Origin;

            Vector2 targetPosition = playerTransform.position;

            return Vector2.Distance(position, targetPosition)
                <= this.DetectionRange &&
                HasClearView(position, targetPosition);
        }
    }

    /// <summary>
    /// Gets the direction that is actually shown by the body and the head.
    /// It follows <see cref="FacingDirection"/> after a short delay, so the
    /// enemy does not flicker between directions when the player is close to
    /// the angle where two directions switch.
    /// </summary>
    public Direction VisibleDirection => this.visibleDirection;

    /// <summary>
    /// Gets or sets the direction this enemy wants to face. The visible
    /// direction of the body and head follows this with a delay.
    /// </summary>
    protected Direction FacingDirection
    {
        get => this.direction;
        set => this.direction = value;
    }

    /// <summary>
    /// Gets the movement speed, including status effect multipliers. It is
    /// zero while a status effect prevents movement.
    /// </summary>
    protected float MoveSpeed
    {
        get
        {
            if (this.StatusEffects == null)
            {
                return this.moveSpeed;
            }

            if (this.StatusEffects.PreventsMovement)
            {
                return 0f;
            }

            return this.moveSpeed * this.StatusEffects.MoveSpeedMultiplier;
        }
    }

    /// <summary>
    /// Gets the speed the enemy walks at while it wanders, which is half of the
    /// normal movement speed. A movement that reacts to the player, such as
    /// walking towards it, keeps the full speed.
    /// </summary>
    protected float WanderSpeed => this.MoveSpeed * WanderSpeedMultiplier;

    /// <summary>
    /// Gets the maximum health.
    /// </summary>
    protected float MaxHealth => this.maxHealth;

    /// <summary>
    /// Gets the current health. Only the enemy itself can change it.
    /// </summary>
    protected float CurrentHealth => this.currentHealth;

    /// <summary>
    /// Gets the head of this enemy.
    /// </summary>
    protected EnemyHead Head => this.head;

    /// <summary>
    /// Gets the animator of the body sprite. The derived bodies use this
    /// property, so the animator is not declared a second time on a body.
    /// </summary>
    protected Animator BodyAnimator => this.bodyAnimator;

    /// <summary>
    /// Gets or sets a value indicating whether this enemy is moving.
    /// </summary>
    protected bool IsMoving { get; set; }

    /// <summary>
    /// Gets the rigidbody of this enemy.
    /// </summary>
    protected Rigidbody2D Rb { get; private set; }

    /// <summary>
    /// Gets the player data, or null when there is no player. It is looked
    /// up the first time it is needed.
    /// </summary>
    protected CrawlerPlayerData Player
    {
        get
        {
            if (this.player == null)
            {
                this.player = FindAnyObjectByType<CrawlerPlayerData>();
            }

            return this.player;
        }
    }

    /// <summary>
    /// Gets the position of this enemy.
    /// </summary>
    protected Vector2 Origin => this.transform.position;

    /// <summary>
    /// Gets a hidden transform used as the player position while a status
    /// effect redirects this enemy.
    /// </summary>
    private Transform RedirectedPlayerTarget
    {
        get
        {
            if (this.redirectedPlayerTarget == null)
            {
                this.redirectedPlayerTarget =
                    new GameObject("RedirectedPlayerTarget").transform;

                this.redirectedPlayerTarget.hideFlags = HideFlags.HideAndDontSave;
            }

            return this.redirectedPlayerTarget;
        }
    }

    /// <summary>
    /// Gets a value indicating whether no wall blocks the view between two
    /// points.
    /// </summary>
    /// <param name="from">The position the view starts at.</param>
    /// <param name="to">The position that is looked at.</param>
    /// <returns>True when no wall is between the two positions.</returns>
    public static bool HasClearView(Vector2 from, Vector2 to)
    {
        if (wallLayerMask == 0)
        {
            wallLayerMask = LayerMask.GetMask("Wall");
        }

        RaycastHit2D[] hits = Physics2D.LinecastAll(from, to, wallLayerMask);

        foreach (RaycastHit2D hit in hits)
        {
            if (hit.collider == null)
            {
                continue;
            }

            Door door = hit.collider.GetComponentInParent<Door>();

            if (door != null && door.IsOpen)
            {
                continue;
            }

            return false;
        }

        return true;
    }

    /// <summary>
    /// Snaps a vector to the cardinal direction it points to most.
    /// </summary>
    /// <param name="vector">The vector to snap.</param>
    /// <returns>The closest cardinal direction.</returns>
    public static Direction ToCardinalDirection(Vector2 vector)
    {
        if (Mathf.Abs(vector.x) > Mathf.Abs(vector.y))
        {
            return vector.x >= 0f ? Direction.Right : Direction.Left;
        }

        return vector.y >= 0f ? Direction.Up : Direction.Down;
    }

    /// <summary>
    /// Damages this enemy. The body and head can change or block the damage
    /// first, and react to being hit.
    /// </summary>
    /// <param name="damage">The damage to apply.</param>
    public void TakeDamage(DamageInfo damage)
    {
        if (this.isFalling)
        {
            return;
        }

        this.RememberAttacker(damage);

        if (damage.Team == Team.Player)
        {
            this.damageAlertTimer = DamageAlertDuration;

            Vector2 toPlayer = this.Player != null
                ? (Vector2)this.Player.transform.position - this.Origin
                : -damage.Direction;

            this.FaceDirectionImmediately(toPlayer);
        }
        else
        {
            // Damage travels away from its source, so the enemy turns back to it.
            this.FaceDirection(-damage.Direction);
        }

        this.OnDamageReceived(ref damage);

        if (this.head != null)
        {
            this.head.OnDamageReceived(ref damage);
        }

        if (this.StatusEffects != null)
        {
            damage = damage.WithAmount(
                damage.Amount * this.StatusEffects.DamageTakenMultiplier);
        }

        this.ProcessIncomingDamage(damage);

        if (damage.Amount <= 0)
        {
            return;
        }

        this.currentHealth = Mathf.Max(
            this.currentHealth - damage.Amount,
            0f);

        this.entityWorldUI?.UpdateUI(
            this.DisplayName,
            this.currentHealth,
            this.maxHealth);

        this.FlashHurtEffect();

        if (damage.Knockback > 0f)
        {
            this.ApplyKnockback(damage.Direction, damage.Knockback);
        }

        if (this.currentHealth <= 0f)
        {
            this.Die();
        }
    }

    /// <summary>
    /// Applies damage that comes from a status effect, such as poison, or from
    /// reflected damage. It does not go through the damage multipliers, so
    /// effects can never feed into each other.
    /// </summary>
    /// <param name="amount">The amount of damage.</param>
    public override void ApplyStatusDamage(float amount)
    {
        if (amount <= 0f || !this.ExistsInWorld || this.isFalling)
        {
            return;
        }

        this.currentHealth = Mathf.Max(
            this.currentHealth - amount,
            0f);

        this.entityWorldUI?.UpdateUI(
            this.DisplayName,
            this.currentHealth,
            this.maxHealth);

        this.FlashHurtEffect();

        if (this.currentHealth <= 0f)
        {
            this.Die();
        }
    }

    /// <summary>
    /// Applies knockback if this enemy can receive it.
    /// </summary>
    /// <param name="direction">The direction to give knockback in.</param>
    /// <param name="force">The force to give knockback in.</param>
    public void ApplyKnockback(Vector2 direction, float force)
    {
        if (!this.canReceiveKnockback ||
            this.isFalling ||
            !this.ExistsInWorld ||
            !KnockbackUtility.Apply(this.Rb, direction, force))
        {
            return;
        }

        this.OnKnockbackApplied(direction, force);
    }

    /// <summary>
    /// Turns the enemy towards the given direction. The visible direction and the
    /// head follow with the usual switch delay. A vector that is too small to
    /// mean anything is ignored.
    /// </summary>
    /// <param name="direction">The direction to face.</param>
    public void FaceDirection(Vector2 direction)
    {
        if (direction.sqrMagnitude < 0.01f)
        {
            return;
        }

        this.FacingDirection = ToCardinalDirection(direction);
    }

    /// <summary>
    /// Called after knockback has been successfully applied.
    /// Override for enemy-specific reactions.
    /// </summary>
    /// <param name="direction">The direction to give knockback in.</param>
    /// <param name="force">The force to give knockback in.</param>
    protected virtual void OnKnockbackApplied(
        Vector2 direction,
        float force)
    {
    }

    /// <summary>
    /// Called when the map is finished loading. Attaches the head and draws
    /// it on this enemy.
    /// </summary>
    /// <summary>
    /// Called when the map is finished loading. Attaches the head to this enemy.
    /// </summary>
    public override void OnFinishMapLoad()
    {
        base.OnFinishMapLoad();

        this.currentHealth = this.maxHealth;
        this.damageAlertTimer = 0f;

        // Start with the wanted direction, without any delay.
        this.visibleDirection = this.direction;
        this.directionSwitchPending = false;

        if (this.head == null)
        {
            return;
        }

        Transform parent = this.headAnchor != null
            ? this.headAnchor
            : this.transform;

        this.head.transform.SetParent(parent, false);
        this.head.transform.localRotation = Quaternion.identity;
        this.head.transform.localScale = Vector3.one;
        this.head.transform.localPosition = Vector3.zero;

        this.UpdateHeadAnchorPosition();

        this.head.Attach(this);
        this.head.SetFacingDirection(this.visibleDirection);
    }

    /// <summary>
    /// Each enemy implementation defines its own movement behaviour for when
    /// the player is detected, so within the detection range.
    /// </summary>
    protected abstract void UpdateMovement();

    /// <summary>
    /// Called instead of <see cref="UpdateMovement"/> while the player is not
    /// detected. By default the enemy stands still. Override it to give the
    /// enemy its own wander behaviour.
    /// </summary>
    protected virtual void UpdateWander()
    {
        this.IsMoving = false;
    }

    /// <summary>
    /// Called when the body touches the player, every physics step for as long
    /// as the contact lasts. Passes the contact on to the head.
    /// </summary>
    /// <param name="player">The player that touches the body.</param>
    protected virtual void OnPlayerContact(CrawlerPlayerData player)
    {
        if (this.head != null)
        {
            this.head.OnContactPlayer(player);
        }
    }

    /// <summary>
    /// Passes a collision on to the head: the player is a contact, anything else
    /// is an obstacle such as a wall.
    /// </summary>
    /// <param name="collision">The collision with the player or another object.</param>
    protected virtual void OnCollisionEnter2D(Collision2D collision)
    {
        CrawlerPlayerData player =
            collision.collider.GetComponentInParent<CrawlerPlayerData>();

        if (player != null)
        {
            this.OnPlayerContact(player);
            return;
        }

        if (this.head != null)
        {
            this.head.OnContactObstacle(collision);
        }
    }

    /// <summary>
    /// Applies the status effects that change the movement of the body to a
    /// speed, so a head cannot move a body that is rooted or slowed.
    /// </summary>
    /// <param name="speed">The speed the head wants to move at.</param>
    /// <returns>The speed after the movement effects of the body.</returns>
    protected float ApplyMovementEffects(float speed)
    {
        if (this.StatusEffects == null)
        {
            return speed;
        }

        if (this.StatusEffects.PreventsMovement)
        {
            return 0f;
        }

        return speed * this.StatusEffects.MoveSpeedMultiplier;
    }

    /// <summary>
    /// Moves the body the way its head wants. A body that has its own knockback
    /// pause or animation overrides this and moves itself instead.
    /// </summary>
    /// <param name="direction">The direction to move in.</param>
    /// <param name="speed">The speed to move at. Zero holds the body still.</param>
    protected virtual void ApplyHeadMovement(Vector2 direction, float speed)
    {
        if (this.Rb == null || this.isFalling)
        {
            return;
        }

        speed = this.ApplyMovementEffects(speed);
        this.IsMoving = speed > 0f;

        if (direction != Vector2.zero)
        {
            this.FacingDirection = ToCardinalDirection(direction);
        }

        this.Rb.MovePosition(this.Rb.position +
            (direction * speed * Time.fixedDeltaTime));

        this.OnHeadMovementApplied(direction, speed);
    }

    /// <summary>
    /// Called after the head moved the body, so the body can show its walking
    /// animation the same way it does while it moves itself. Bodies that keep
    /// their own animation, like the ram, still override
    /// <see cref="ApplyHeadMovement"/>.
    /// </summary>
    /// <param name="direction">The direction the head moved the body in.</param>
    /// <param name="speed">The speed the head moved the body at, after the movement effects of the body.</param>
    protected virtual void OnHeadMovementApplied(Vector2 direction, float speed)
    {
    }

    /// <summary>
    /// Gets the rigidbody, and keeps health valid before the map is loaded.
    /// </summary>
    protected override void Awake()
    {
        base.Awake();

        this.Rb = this.GetComponent<Rigidbody2D>();
        this.bodyCollider = this.GetComponent<Collider2D>();
        this.stuckLayerMask = LayerMask.GetMask("Wall", "Default");

        if (this.tilemap == null)
        {
            this.tilemap = FindAnyObjectByType<SaveableTilemap>();
        }

        this.contactFilter = default(ContactFilter2D);
        this.contactFilter.useTriggers = true;
        this.bodyAnimator = this.SpriteRenderer != null
            ? this.SpriteRenderer.GetComponent<Animator>()
            : null;
        this.currentHealth = this.maxHealth;
    }

    private void Start()
    {
        if (this.worldUIPrefab == null)
        {
            return;
        }

        // The loading overlay outlives scene changes and carries its own canvas on
        // top of everything, so searching for any canvas can put this UI inside it,
        // where it only shows while the overlay does.
        Canvas canvas = EntityWorldUI.FindWorldUICanvas(this.gameObject);
        Camera camera = FindAnyObjectByType<Camera>();

        if (canvas == null || camera == null)
        {
            Debug.LogWarning(
                "Could not initialize EntityWorldUI: Canvas or Camera not found.",
                this);

            return;
        }

        this.entityWorldUI = new EntityWorldUI(
            this.worldUIPrefab,
            canvas,
            camera,
            this.worldUIOffset
        );

        this.entityWorldUI.UpdateUI(
            this.DisplayName,
            this.currentHealth,
            this.maxHealth);

        this.WorldUI = this.entityWorldUI;
    }

    /// <summary>
    /// Called when this enemy is about to receive damage. Change the amount
    /// to block or scale the damage, or react to being hit.
    /// </summary>
    /// <param name="damage">The damage that is about to be applied.</param>
    protected virtual void OnDamageReceived(ref DamageInfo damage)
    {
    }

    /// <summary>
    /// Called when this enemy dies, before it is removed from the world.
    /// </summary>
    protected virtual void OnDeath()
    {
    }

    /// <summary>
    /// Called when the visible direction changed, after the head anchor and
    /// the head were updated. Use it to switch the body animation.
    /// </summary>
    protected virtual void OnVisibleDirectionChanged()
    {
    }

    /// <summary>
    /// Removes the enemy, after the body and head had their say.
    /// </summary>
    protected virtual void Die()
    {
        this.OnDeath();

        if (this.head != null)
        {
            this.head.OnDeath();
        }

        this.SpawnDeathBurst();

        this.DropItems();

        Destroy(this.gameObject);
    }

    private void SpawnDeathBurst()
    {
        if (this.deathBurstPrefab == null)
        {
            return;
        }

        List<SpriteRenderer> renderers = new List<SpriteRenderer>();

        foreach (SpriteRenderer renderer in this.GetComponentsInChildren<SpriteRenderer>(true))
        {
            if (renderer == null ||
                !renderer.enabled ||
                renderer.sprite == null ||
                renderer.GetComponent<EntitySelectionOutline>() != null)
            {
                continue;
            }

            renderers.Add(renderer);
        }

        if (renderers.Count == 0)
        {
            return;
        }

        PixelBurstEffect burst = Instantiate(
            this.deathBurstPrefab,
            this.transform.position,
            Quaternion.identity);

        burst.Play(renderers);
    }

    private void OnEnable()
    {
        if (!activeEnemies.Contains(this))
        {
            activeEnemies.Add(this);
        }
    }

    private void OnDisable()
    {
        activeEnemies.Remove(this);
    }

    private void Update()
    {
        if (!this.ExistsInWorld || this.isFalling)
        {
            return;
        }

        if (this.damageAlertTimer > 0f)
        {
            this.damageAlertTimer -= Time.deltaTime;
        }

        this.UpdateStuckSuffocation();

        if (this.currentHealth <= 0f)
        {
            return;
        }

        this.UpdateFalling();

        if (this.isFalling)
        {
            return;
        }

        this.UpdateVisibleDirection();

        if (this.head != null)
        {
            this.head.Tick();
        }
    }

    private void UpdateStuckSuffocation()
    {
        if (this.isFalling || !this.IsStuckInCollision())
        {
            this.suffocationTimer = 0f;
            this.stuckTimer = 0f;
            this.isSuffocating = false;
            return;
        }

        if (!this.isSuffocating)
        {
            this.stuckTimer += Time.deltaTime;

            if (this.stuckTimer < StuckGraceDuration)
            {
                return;
            }

            this.stuckTimer = 0f;
            this.isSuffocating = true;
            this.suffocationTimer = 0f;
            this.ApplyStatusDamage(
                this.MaxHealth * SuffocationDamageFraction);
            return;
        }

        this.suffocationTimer += Time.deltaTime;

        if (this.suffocationTimer < SuffocationInterval)
        {
            return;
        }

        this.suffocationTimer -= SuffocationInterval;
        this.ApplyStatusDamage(
            this.MaxHealth * SuffocationDamageFraction);
    }

    private bool IsStuckInCollision()
    {
        if (this.bodyCollider == null)
        {
            return false;
        }

        Bounds bounds = this.bodyCollider.bounds;
        float radius = Mathf.Max(bounds.extents.x, bounds.extents.y);

        Collider2D[] hits = Physics2D.OverlapCircleAll(
            bounds.center,
            radius,
            this.stuckLayerMask);

        foreach (Collider2D hit in hits)
        {
            if (hit.isTrigger ||
                Physics2D.GetIgnoreCollision(this.bodyCollider, hit))
            {
                continue;
            }

            ColliderDistance2D distance = this.bodyCollider.Distance(hit);

            if (distance.isValid &&
                distance.distance < -StuckPenetrationDepth)
            {
                return true;
            }
        }

        return false;
    }

    private void UpdateFalling()
    {
        if (this.isFalling || this.tilemap == null || !this.tilemap.IsLoaded)
        {
            return;
        }

        if (!this.IsTouchingTile())
        {
            this.FallToDeath();
        }
    }

    private bool IsTouchingTile()
    {
        if (this.bodyCollider == null || this.tilemap.Tilemap == null)
        {
            return true;
        }

        Bounds bounds = this.bodyCollider.bounds;
        Vector3Int minCell = this.tilemap.Tilemap.WorldToCell(bounds.min);
        Vector3Int maxCell = this.tilemap.Tilemap.WorldToCell(bounds.max);

        for (int x = minCell.x; x <= maxCell.x; x++)
        {
            for (int y = minCell.y; y <= maxCell.y; y++)
            {
                if (this.tilemap.GetTileData(new Vector2Int(x, y)) != null)
                {
                    return true;
                }
            }
        }

        return false;
    }

    private void FallToDeath()
    {
        if (this.isFalling || !this.ExistsInWorld)
        {
            return;
        }

        this.isFalling = true;
        this.IsMoving = false;
        this.DropItems();

        if (this.bodyCollider != null)
        {
            this.bodyCollider.enabled = false;
        }

        if (this.Rb != null)
        {
            this.Rb.linearVelocity = Vector2.zero;
            this.Rb.simulated = false;
        }

        this.transform
            .DOScale(Vector3.zero, FallShrinkDuration)
            .SetEase(Ease.InQuad)
            .OnComplete(() => Destroy(this.gameObject));
    }

    private void FixedUpdate()
    {
        if (!this.ExistsInWorld || this.isFalling)
        {
            return;
        }

        // Contact is checked before the movement, also while the head moves the body.
        this.UpdateContact();

        if (this.head != null &&
            this.head.TryGetMovement(out Vector2 direction, out float speed))
        {
            this.ApplyHeadMovement(direction, speed);
            return;
        }

        // React to the player when detected, otherwise wander.
        if (this.IsPlayerDetected)
        {
            this.UpdateMovement();
        }
        else
        {
            this.UpdateWander();
        }
    }

    /// <summary>
    /// Shows the walk animation while the body moves and the idle animation
    /// while it stands still, in the direction that is shown. Every movement of
    /// every body ends up in <see cref="IsMoving"/> and <see cref="VisibleDirection"/>,
    /// so a new enemy animates without any animation code of its own, also
    /// while a head moves it.
    /// </summary>
    private void UpdateBodyAnimation()
    {
        if (this.bodyAnimator == null)
        {
            return;
        }

        if (this.bodyAnimationInitialized &&
            this.IsMoving == this.lastBodyAnimationMoving &&
            this.VisibleDirection == this.lastBodyAnimationDirection)
        {
            return;
        }

        this.bodyAnimationInitialized = true;
        this.lastBodyAnimationMoving = this.IsMoving;
        this.lastBodyAnimationDirection = this.VisibleDirection;

        string stateName = (this.IsMoving ? "Walk" : "Idle") +
            this.VisibleDirection;

        if (!this.bodyAnimator.HasState(0, Animator.StringToHash(stateName)))
        {
            return;
        }

        this.bodyAnimator.Play(stateName);
    }

    private void LateUpdate()
    {
        this.UpdateBodyAnimation();

        if (this.visualRoot != null)
        {
            float offset = 0f;

            if (this.IsMoving)
            {
                this.bobTime += Time.deltaTime * this.bobSpeed;
                offset = Mathf.Abs(Mathf.Sin(this.bobTime)) * this.bobHeight;
            }
            else
            {
                this.bobTime = 0f;
            }

            this.visualRoot.localPosition = new Vector3(0f, offset, 0f);
        }

        if (this.entityWorldUI != null && this.ExistsInWorld)
        {
            this.entityWorldUI.UpdateUIPosition(this.transform.position);
        }
    }

    /// <inheritdoc/>
    protected override void OnDestroy()
    {
        base.OnDestroy();

        this.entityWorldUI?.Destroy();

        if (this.redirectedPlayerTarget != null)
        {
            Destroy(this.redirectedPlayerTarget.gameObject);
        }
    }

    /// <summary>
    /// Checks the contact with the player every physics step. The player and the
    /// enemies do not collide in the physics settings, so the overlap is checked
    /// with a query instead of collision callbacks.
    /// </summary>
    private void UpdateContact()
    {
        if (this.bodyCollider == null)
        {
            return;
        }

        int count = this.bodyCollider.Overlap(this.contactFilter, this.contactBuffer);

        for (int i = 0; i < count; i++)
        {
            CrawlerPlayerData player =
                this.contactBuffer[i].GetComponent<CrawlerPlayerData>();

            if (player != null)
            {
                this.OnPlayerContact(player);
            }
        }
    }

    /// <summary>
    /// Remembers where the damage came from, so fear can run away from the
    /// entity that hit this enemy instead of from the player.
    /// </summary>
    /// <param name="damage">The damage this enemy just received.</param>
    private void RememberAttacker(DamageInfo damage)
    {
        if (damage.Source is Component source)
        {
            this.threat = source.transform;
        }
    }

    /// <summary>
    /// Makes the visible direction follow the wanted direction after the
    /// switch delay. If the wanted direction returns to the visible one
    /// before the delay is over, nothing changes.
    /// </summary>
    private void FaceDirectionImmediately(Vector2 direction)
    {
        if (direction.sqrMagnitude < 0.01f)
        {
            return;
        }

        this.direction = ToCardinalDirection(direction);
        this.visibleDirection = this.direction;
        this.directionSwitchPending = false;
        this.UpdateHeadAnchorPosition();

        if (this.head != null)
        {
            this.head.SetFacingDirection(this.visibleDirection);
        }

        this.OnVisibleDirectionChanged();
    }

    private void UpdateVisibleDirection()
    {
        if (this.direction == this.visibleDirection)
        {
            this.directionSwitchPending = false;
            return;
        }

        if (!this.directionSwitchPending)
        {
            this.directionSwitchPending = true;
            this.directionSwitchTime = Time.time + this.directionSwitchDelay;
        }

        if (Time.time < this.directionSwitchTime)
        {
            return;
        }

        // Apply the latest wanted direction. The body moves the head anchor
        // and the head in the same moment, so they never disagree.
        this.directionSwitchPending = false;
        this.visibleDirection = this.direction;

        this.UpdateHeadAnchorPosition();

        if (this.head != null)
        {
            this.head.SetFacingDirection(this.visibleDirection);
        }

        this.OnVisibleDirectionChanged();
    }

    private void UpdateHeadAnchorPosition()
    {
        Vector3 position = this.visibleDirection switch
        {
            Direction.Down => this.headDownPosition,
            Direction.Right => this.headRightPosition,
            Direction.Up => this.headUpPosition,
            Direction.Left => this.headLeftPosition,
            _ => Vector3.zero
        };

        if (this.headAnchor != null)
        {
            this.headAnchor.localPosition = position;
        }
        else if (this.head != null)
        {
            this.head.transform.localPosition = position;
        }
    }
}
