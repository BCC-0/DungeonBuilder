
using System.Collections;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Handles player movement and using tools/weapons.
/// </summary>
[RequireComponent(typeof(CrawlerInputHandler))]
[RequireComponent(typeof(CrawlerPlayerData))]
public class CrawlerPlayerHandler : MonoBehaviour, IDamageable, IKnockbackable
{
    private const string UseAnimationState = "Use";

    private const string BaseAnimationState = "Base";

    private const float SuffocationDamageFraction = 0.1f;

    private const float SuffocationInterval = 1f;

    private const float StuckPenetrationDepth = 0.05f;

    private const float StuckGraceDuration = 0.2f;

    private CrawlerPlayerData playerData;

    private Rigidbody2D rigidbody2d;
    private Vector2 movementDirection;

    private int movementLockCount = 0;
    private Vector2 lastFacingDirection = Vector2.down;

    private Animator animator;
    private AnimatorOverrideController overrideController;
    private CrawlerInputHandler inputHandler;

    private AnimatorUpdateMode originalAnimatorUpdateMode;

    private bool inventoryTransitioning;
    private Tween inventoryTween;

    private Vector3 originalCameraLocalPosition;
    private float originalCameraSize;

    private Vector2 previousFacingDirection;

    [Header("Inventory Transition")]
    [SerializeField]
    private Camera playerCamera;

    [SerializeField]
    private CanvasGroup inventoryCanvasGroup;

    [SerializeField]
    private float cameraZoomDuration = 0.8f;

    [SerializeField]
    private float inventoryFadeDuration = 0.4f;

    [SerializeField]
    private float inventoryZoomSize = 2f;

    [SerializeField]
    private Vector3 inventoryCameraLocalPosition;

    [Header("Inventory Background Breathing")]
    [SerializeField]
    private Image inventoryBackground;

    [SerializeField]
    private Sprite[] inventoryBreathingSprites;

    [SerializeField]
    private float minBreathingInterval = 5f;

    [SerializeField]
    private float maxBreathingInterval = 12f;

    [SerializeField]
    private float breathingFrameDuration = 0.15f;

    private Coroutine inventoryBreathingCoroutine;
    private float suffocationTimer;
    private float stuckTimer;
    private bool isSuffocating;
    private Collider2D playerCollider;
    private int stuckLayerMask;

    [Header("World")]
    [SerializeField]
    private SaveableTilemap tilemap;

    [Header("Death Animation")]
    [SerializeField]
    private SpriteRenderer playerSpriteRenderer;

    [SerializeField]
    private AnimationClip deathAnimation;

    [SerializeField]
    private float deathAnimationTimeout = 5f;

    [SerializeField]
    [Tooltip("The animation clip played when the player falls to their death.")]
    private AnimationClip fallAnimation;

    [SerializeField]
    private float fallAnimationTimeout = 5f;

    [Header("Death UI")]
    [SerializeField]
    private CanvasGroup deathCanvasGroup;

    [SerializeField]
    private float deathFadeDuration = 1f;

    [SerializeField]
    private float deathSpriteFadeDuration = 1f;

    [Header("End Screen")]
    [SerializeField]
    private GameOver endScreen;

    [Header("Confirmation Popup")]
    [SerializeField]
    private ConfirmationPopup confirmationPopupPrefab;

    [Header("Status Effects")]
    [SerializeField]
    private GameObject statusEffectUIPrefab;

    [SerializeField]
    private Vector2 statusEffectUIOffset = new Vector2(0f, 1.5f);

    [SerializeField]
    [Tooltip("How far above the player the blindness circle is centred, in world units. The sprite pivots at its feet.")]
    private float blindnessCircleOffset = 0.65f;

    [Header("Interaction Highlight")]
    [SerializeField]
    private Color interactionHighlightColor = new Color(1f, 0.9f, 0.5f, 1f);

    [Header("Pickup Animation")]
    [SerializeField]
    private AnimationClip pickupAnimation;

    [SerializeField]
    [Range(0f, 300f)]
    [Tooltip("How long the last frame of the pickup animation stays on screen, in seconds.")]
    private float pickupHoldDuration = 5f;

    [SerializeField]
    private SpriteRenderer pickedItemRenderer;

    [SerializeField]
    [Tooltip("The object in the pickup animation whose position marks the bottom of the item.")]
    private Transform pickupPlaceholder;

    [SerializeField]
    [Tooltip("The SpriteRenderer of the WeaponplaceHolder child. The script clears its sprite when a use ends.")]
    private SpriteRenderer weaponPlaceholderRenderer;

    private bool isDead;

    private bool isWon;

    private bool isPickedItemShown;

    private Coroutine useAnimationRestore;

    private Coroutine pickupRoutine;

    private EntityWorldUI statusWorldUI;

    private BlindnessOverlay blindnessOverlay;

    private AlertLineRenderer alertLines;

    private Transform fearSource;

    private Vector2? fearOrigin;

    private Vector2 lastFleeDirection;

    private IInteractable currentInteractable;
    private SpriteRenderer highlightedRenderer;
    private Color highlightedOriginalColor;

    /// <summary>
    /// Gets the last direction this player was facing.
    /// </summary>
    public Vector2 LastFacingDirection => this.lastFacingDirection;

    /// <summary>
    /// Gets a value indicating whether the player is not locked by a pause, a
    /// stun or an open inventory. Status effects that prevent movement stop
    /// the player by setting its move speed to zero instead.
    /// </summary>
    public bool CanMove => this.movementLockCount <= 0;

    /// <summary>
    /// Gets the team of the player.
    /// </summary>
    public Team Team => Team.Player;

    /// <summary>
    /// Gets the multiplier on the damage this player deals, including status
    /// effects such as strength.
    /// </summary>
    public float DamageMultiplier =>
        this.playerData != null && this.playerData.StatusEffects != null
            ? this.playerData.StatusEffects.DamageDealtMultiplier
            : 1f;

    /// <summary>
    /// Gets a value indicating whether the player is confused. Confusion turns
    /// the movement sideways and swaps the attack and the tool buttons.
    /// </summary>
    private bool IsConfused =>
        this.playerData != null &&
        this.playerData.StatusEffects != null &&
        this.playerData.StatusEffects.ConfusesMovement;

    /// <summary>
    /// Gets a value indicating whether a status effect makes the player run
    /// away from the thing that frightened it.
    /// </summary>
    private bool IsFleeing =>
        this.playerData != null &&
        this.playerData.StatusEffects != null &&
        this.playerData.StatusEffects.FleesFromAttacker;

    /// <summary>
    /// Gets the position the player runs away from, or null while there is
    /// nothing to run from. A source that still exists is followed; a source
    /// that is gone, such as an egg that broke on impact or a picked-up potion,
    /// leaves the last place it was at.
    /// </summary>
    private Vector2? FearSourcePosition
    {
        get
        {
            if (this.fearSource != null)
            {
                return (Vector2)this.fearSource.position;
            }

            return this.fearOrigin;
        }
    }

    /// <summary>
    /// Applies damage to the player if the attacking team is allowed to
    /// damage the player. Applies knockback when specified.
    /// </summary>
    /// <param name="info">The damage details.</param>
    public void TakeDamage(DamageInfo info)
    {
        if (this.isDead ||
            this.isWon ||
            !TeamUtility.CanDamage(info.Team, this.Team))
        {
            return;
        }

        this.RememberFearSource(info);

        DamageInfo scaled = info.WithAmount(
            info.Amount * this.playerData.StatusEffects.DamageTakenMultiplier);

        this.playerData.ProcessIncomingDamage(scaled);

        this.playerData.TakeDamage(scaled.Amount);

        if (info.Knockback > 0f)
        {
            this.ApplyKnockback(info.Direction, info.Knockback);
        }

        if (this.playerData.CurrentHealth <= 0)
        {
            this.Die();
        }
    }

    /// <summary>
    /// Applies a knockback impulse and temporarily pauses player movement.
    /// </summary>
    /// <param name="direction">The direction to push the player.</param>
    /// <param name="force">The strength of the push.</param>
    public void ApplyKnockback(Vector2 direction, float force)
    {
        if (force <= 0f || this.isDead)
        {
            return;
        }

        KnockbackUtility.Apply(this.rigidbody2d, direction, force);
        this.PausePlayerMovement(0.2f);
    }

    /// <summary>
    /// Sets the current movement direction of the player.
    /// </summary>
    /// <param name="move">The movement direction.</param>
    public void SetMovement(Vector2 move)
    {
        if (this.playerData != null &&
            this.playerData.StatusEffects != null &&
            this.playerData.StatusEffects.ConfusesMovement)
        {
            // Confusion turns the movement of the player ninety degrees.
            move = new Vector2(move.y, -move.x);
        }

        this.movementDirection = move.normalized;
    }

    /// <summary>
    /// Interacts with the ready object in the cell the player faces.
    /// </summary>
    public void Interact()
    {
        if (!this.CanMove ||
            this.isDead ||
            this.playerData.StatusEffects.PreventsItemUse)
        {
            return;
        }

        IInteractable interactable = this.FindInteractable();

        if (interactable != null)
        {
            interactable.Interact(this);
        }
    }

    /// <summary>
    /// Starts an attack by calling our current weapon's attack function. A
    /// confused player uses its tool instead.
    /// </summary>
    public void Attack()
    {
        if (this.IsConfused)
        {
            this.UseToolAction();
            return;
        }

        this.AttackAction();
    }

    /// <summary>
    /// Starts using a tool by calling our current tool's use function. A
    /// confused player attacks with its weapon instead.
    /// </summary>
    public void UseTool()
    {
        if (this.IsConfused)
        {
            this.AttackAction();
            return;
        }

        this.UseToolAction();
    }

    /// <summary>
    /// Opens or closes the inventory with a camera and UI transition.
    /// </summary>
    /// <returns>Returns whether the inventory will be open after this call.</returns>
    public bool OpenInventory()
    {
        if (this.inventoryTransitioning || this.isDead || this.isWon)
        {
            return this.playerData.IsInventoryOpen;
        }

        bool open = !this.playerData.IsInventoryOpen;

        this.inventoryTransitioning = true;

        // Pause the entire game immediately.
        Time.timeScale = 0f;

        if (open)
        {
            EntityWorldUI.SetGlobalEnabled(false);
            this.SetCanMove(false);
            this.movementDirection = Vector2.zero;

            this.previousFacingDirection = this.lastFacingDirection;

            // Allow the player's animator to update while the game is paused.
            this.originalAnimatorUpdateMode = this.animator.updateMode;
            this.animator.updateMode = AnimatorUpdateMode.UnscaledTime;
            this.EndUseAnimation();

            // Make the player face down towards the camera.
            this.lastFacingDirection = Vector2.down;

            this.animator.SetFloat("MoveX", 0f);
            this.animator.SetFloat("MoveY", -1f);
            this.animator.SetFloat("Speed", 0f);

            this.OpenInventorySequence();
        }
        else
        {
            this.CloseInventorySequence();
        }

        return open;
    }

    /// <summary>
    /// Asks for confirmation, then leaves the crawler and returns to the map
    /// list when the map was started from the map list.
    /// </summary>
    public void ExitToMapList()
    {
        if (MapSession.CameFromMapList)
        {
            ConfirmationPopup.Show(
                this.confirmationPopupPrefab,
                "Leave this map and return to the map list?",
                MapOutcome.ReturnToMapList);
        }
    }

    /// <summary>
    /// Sets whether the player can do anything.
    /// Used for pausing, animating, stuns, etc.
    /// </summary>
    /// <param name="canMove">Whether the player can move after this.</param>
    public void SetCanMove(bool canMove)
    {
        if (canMove)
        {
            // Removes this lock.
            this.movementLockCount--;
            return;
        }

        // Adds a lock, since the player shouldn't move now.
        this.movementLockCount++;
    }

    /// <summary>
    /// Plays a weapon/tool animation dynamically via override controller.
    /// </summary>
    /// <param name="clip">The clip to set.</param>
    /// <param name="duration">
    /// How long the animation should take in seconds. The clip is played at the
    /// speed that fits this duration, so it matches the attack interval.
    /// </param>
    public void PlayUseAnimation(AnimationClip clip, float duration)
    {
        this.overrideController[UseAnimationState] = clip;

        float clampedDuration = Mathf.Max(0.01f, duration);

        this.animator.speed = clip.length / clampedDuration;
        this.animator.SetTrigger(UseAnimationState);

        if (this.useAnimationRestore != null)
        {
            this.StopCoroutine(this.useAnimationRestore);
        }

        this.useAnimationRestore = this.StartCoroutine(
            this.RestoreAnimatorSpeed(clampedDuration));
    }

    /// <summary>
    /// Pauses the player's movement for the given time.
    /// </summary>
    /// <param name="time">The time to pause the player.</param>
    public void PausePlayerMovement(float time)
    {
        if (!this.isDead)
        {
            this.StartCoroutine(this.PlayerPauser(time));
        }
    }

    /// <summary>
    /// Handles the player's death and starts the death sequence.
    /// </summary>
    public void Die()
    {
        if (this.isDead)
        {
            return;
        }

        this.BeginDeath();

        this.StartCoroutine(this.DeathSequence());
    }

    /// <summary>
    /// Starts the fall-to-death sequence when the player is not standing on a tile.
    /// </summary>
    private void FallToDeath()
    {
        if (this.isDead || this.isWon)
        {
            return;
        }

        this.BeginDeath();

        this.StartCoroutine(this.FallDeathSequence());
    }

    /// <summary>
    /// Sets the shared death state and stops player control and effects.
    /// </summary>
    private void BeginDeath()
    {
        this.isDead = true;

        this.playerData.StatusEffects?.ClearAll();

        if (this.statusWorldUI != null)
        {
            this.statusWorldUI.Destroy();
            this.statusWorldUI = null;
        }

        this.SetCanMove(false);
        this.movementDirection = Vector2.zero;
        this.rigidbody2d.linearVelocity = Vector2.zero;

        // Ensure gameplay isn't paused from an open inventory.
        Time.timeScale = 1f;

        if (this.inventoryBreathingCoroutine != null)
        {
            this.StopCoroutine(this.inventoryBreathingCoroutine);
            this.inventoryBreathingCoroutine = null;
        }

        this.inventoryTween?.Kill();
        this.inventoryTween = null;

        // The close sequence re-enables the world UI in its completion
        // callback. Killing it here would leave every world UI hidden.
        EntityWorldUI.SetGlobalEnabled(true);

        this.playerData.HideInventory();
        this.inventoryTransitioning = false;

        this.inventoryCanvasGroup.interactable = false;
        this.inventoryCanvasGroup.blocksRaycasts = false;
    }

    /// <summary>
    /// Handles reaching the win book: marks the map completed, hides the
    /// player, and disables its controls. Ignored when the player is dead
    /// or has already won.
    /// </summary>
    public void Win()
    {
        if (this.isDead || this.isWon)
        {
            return;
        }

        this.isWon = true;

        MapOutcome.MarkComplete();

        this.playerData.StatusEffects?.ClearAll();

        if (this.statusWorldUI != null)
        {
            this.statusWorldUI.Destroy();
            this.statusWorldUI = null;
        }

        this.SetCanMove(false);
        this.movementDirection = Vector2.zero;
        this.rigidbody2d.linearVelocity = Vector2.zero;

        // Ensure gameplay isn't paused from an open inventory.
        Time.timeScale = 1f;

        if (this.inventoryBreathingCoroutine != null)
        {
            this.StopCoroutine(this.inventoryBreathingCoroutine);
            this.inventoryBreathingCoroutine = null;
        }

        this.inventoryTween?.Kill();
        this.inventoryTween = null;

        // The close sequence re-enables the world UI in its completion
        // callback. Killing it here would leave every world UI hidden.
        EntityWorldUI.SetGlobalEnabled(true);

        this.playerData.HideInventory();
        this.inventoryTransitioning = false;

        this.inventoryCanvasGroup.interactable = false;
        this.inventoryCanvasGroup.blocksRaycasts = false;

        if (this.playerSpriteRenderer != null)
        {
            this.playerSpriteRenderer.enabled = false;
        }

        this.animator.enabled = false;
        this.inputHandler.enabled = false;
    }

    /// <summary>
    /// Uses the equipped weapon, when the player is allowed to attack.
    /// </summary>
    private void AttackAction()
    {
        if (this.CanMove &&
            !this.isDead &&
            !this.playerData.StatusEffects.PreventsAttack)
        {
            this.playerData.UseWeapon(this);
        }
    }

    /// <summary>
    /// Uses the equipped tool, when the player is allowed to use items.
    /// </summary>
    private void UseToolAction()
    {
        if (this.CanMove &&
            !this.isDead &&
            !this.playerData.StatusEffects.PreventsItemUse)
        {
            this.playerData.UseTool(this);
        }
    }

    /// <summary>
    /// Plays the death animation, hides the player,
    /// and fades in the game over screen.
    /// </summary>
    /// <returns>The coroutine enumerator.</returns>
    private IEnumerator DeathSequence()
    {
        this.endScreen?.ShowGameOver();

        yield return this.PlayEndSequence(
            this.deathAnimation,
            this.deathAnimationTimeout,
            "Game Over",
            this.deathCanvasGroup,
            this.deathFadeDuration,
            true,
            this.deathSpriteFadeDuration);
    }

    /// <summary>
    /// Plays the fall death animation, hides the player,
    /// and fades in the game over screen.
    /// </summary>
    /// <returns>The coroutine enumerator.</returns>
    private IEnumerator FallDeathSequence()
    {
        this.endScreen?.ShowGameOver();

        yield return this.PlayEndSequence(
            this.fallAnimation,
            this.fallAnimationTimeout,
            "Game Over",
            this.deathCanvasGroup,
            this.deathFadeDuration,
            false,
            this.deathSpriteFadeDuration);
    }

    /// <summary>
    /// Plays an end animation directly on the player, fades out the player,
    /// and fades in the screen that ends the level.
    /// </summary>
    /// <param name="animationClip">The animation clip to play.</param>
    /// <param name="animationTimeout">How long to wait for the animation, in seconds.</param>
    /// <param name="screenName">The name of the screen, used in log messages.</param>
    /// <param name="screenCanvasGroup">The canvas group of the screen to fade in.</param>
    /// <param name="fadeDuration">How long the screen fades in, in seconds.</param>
    /// <param name="fadeSprite">Whether the player sprite fades out.</param>
    /// <param name="spriteFadeDuration">How long the player sprite fades out, in seconds.</param>
    /// <returns>The coroutine enumerator.</returns>
    private IEnumerator PlayEndSequence(
        AnimationClip animationClip,
        float animationTimeout,
        string screenName,
        CanvasGroup screenCanvasGroup,
        float fadeDuration,
        bool fadeSprite,
        float spriteFadeDuration)
    {
        this.animator.enabled = false;

        if (animationClip == null)
        {
            Debug.LogError(
                $"{screenName} animation clip is not assigned. " +
                $"Skipping the animation and continuing to {screenName}."
            );
        }
        else
        {
            float elapsed = 0f;
            float duration = Mathf.Min(animationClip.length, animationTimeout);

            while (elapsed < duration)
            {
                animationClip.SampleAnimation(this.gameObject, elapsed);
                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }

            animationClip.SampleAnimation(this.gameObject, duration);
        }

        // Pause gameplay before fading out the player.
        Time.timeScale = 0f;

        // Fade out the player using unscaled time.
        if (this.playerSpriteRenderer != null)
        {
            if (fadeSprite)
            {
                yield return this.playerSpriteRenderer
                    .DOFade(0f, spriteFadeDuration)
                    .SetEase(Ease.OutSine)
                    .SetUpdate(true)
                    .WaitForCompletion();
            }

            this.playerSpriteRenderer.enabled = false;
        }

        this.ShowEndScreen(screenCanvasGroup, fadeDuration);
    }

    /// <summary>
    /// Fades in the screen that ends the level.
    /// </summary>
    /// <param name="screenCanvasGroup">The canvas group of the screen to fade in.</param>
    /// <param name="fadeDuration">How long the screen fades in, in seconds.</param>
    private void ShowEndScreen(CanvasGroup screenCanvasGroup, float fadeDuration)
    {
        screenCanvasGroup.alpha = 0f;
        screenCanvasGroup.interactable = false;
        screenCanvasGroup.blocksRaycasts = false;
        screenCanvasGroup.gameObject.SetActive(true);

        screenCanvasGroup
            .DOFade(1f, fadeDuration)
            .SetEase(Ease.OutSine)
            .SetUpdate(true)
            .OnComplete(() =>
            {
                screenCanvasGroup.interactable = true;
                screenCanvasGroup.blocksRaycasts = true;
            });
    }

    private void OpenInventorySequence()
    {
        this.inventoryCanvasGroup.alpha = 0f;
        this.inventoryCanvasGroup.interactable = false;
        this.inventoryCanvasGroup.blocksRaycasts = false;

        Sequence sequence = DOTween.Sequence()
            .SetUpdate(true);

        // Give the player time to face the camera.
        sequence.AppendInterval(0.15f);

        // Zoom the camera towards the player's body.
        sequence.Append(
            this.playerCamera.transform
                .DOLocalMove(this.inventoryCameraLocalPosition, this.cameraZoomDuration)
                .SetEase(Ease.InOutSine)
        );

        sequence.Join(
            this.playerCamera
                .DOOrthoSize(this.inventoryZoomSize, this.cameraZoomDuration)
                .SetEase(Ease.InOutSine)
        );

        // Show and populate the inventory after the camera zoom.
        sequence.AppendCallback(() =>
        {
            this.playerData.ShowInventory();
        });

        // Fade in the inventory.
        sequence.Append(
            this.inventoryCanvasGroup
                .DOFade(1f, this.inventoryFadeDuration)
                .SetEase(Ease.OutSine)
        );

        sequence.OnComplete(() =>
        {
            this.inventoryCanvasGroup.interactable = true;
            this.inventoryCanvasGroup.blocksRaycasts = true;

            this.inventoryTransitioning = false;
            this.inventoryTween = null;

            this.inventoryBreathingCoroutine = this.StartCoroutine(
                this.InventoryBreathingAnimation()
            );
        });

        this.inventoryTween = sequence;
    }

    private void CloseInventorySequence()
    {
        if (this.inventoryBreathingCoroutine != null)
        {
            this.StopCoroutine(this.inventoryBreathingCoroutine);
            this.inventoryBreathingCoroutine = null;
        }

        if (this.inventoryBreathingSprites.Length > 0)
        {
            this.inventoryBackground.sprite = this.inventoryBreathingSprites[0];
        }

        this.inventoryCanvasGroup.interactable = false;
        this.inventoryCanvasGroup.blocksRaycasts = false;

        Sequence sequence = DOTween.Sequence()
            .SetUpdate(true);

        // Fade out the inventory.
        sequence.Append(
            this.inventoryCanvasGroup
                .DOFade(0f, this.inventoryFadeDuration)
                .SetEase(Ease.InSine)
        );

        // Hide the inventory after fading out.
        sequence.AppendCallback(() =>
        {
            this.playerData.HideInventory();
        });

        // Restore the original camera position.
        sequence.Append(
            this.playerCamera.transform
                .DOLocalMove(this.originalCameraLocalPosition, this.cameraZoomDuration)
                .SetEase(Ease.InOutSine)
        );

        sequence.Join(
            this.playerCamera
                .DOOrthoSize(this.originalCameraSize, this.cameraZoomDuration)
                .SetEase(Ease.InOutSine)
        );

        sequence.OnComplete(() =>
        {
            // Restore the player's previous facing direction.
            this.lastFacingDirection = this.previousFacingDirection;

            this.animator.SetFloat("MoveX", this.lastFacingDirection.x);
            this.animator.SetFloat("MoveY", this.lastFacingDirection.y);
            this.animator.SetFloat("Speed", 0f);

            // Restore the original animator update mode.
            this.animator.updateMode = this.originalAnimatorUpdateMode;

            // Allow the player to move again.
            this.SetCanMove(true);

            this.inventoryTransitioning = false;
            this.inventoryTween = null;

            // Resume gameplay.
            Time.timeScale = 1f;
            EntityWorldUI.SetGlobalEnabled(true);
        });

        this.inventoryTween = sequence;
    }

    private IEnumerator InventoryBreathingAnimation()
    {
        while (this.playerData.IsInventoryOpen)
        {
            // Wait a random amount of real-world time.
            float waitTime = Random.Range(
                this.minBreathingInterval,
                this.maxBreathingInterval
            );

            yield return new WaitForSecondsRealtime(waitTime);

            if (!this.playerData.IsInventoryOpen)
            {
                break;
            }

            // Play through the breathing sprites.
            for (int i = 0; i < this.inventoryBreathingSprites.Length; i++)
            {
                this.inventoryBackground.sprite = this.inventoryBreathingSprites[i];

                yield return new WaitForSecondsRealtime(this.breathingFrameDuration);
            }

            // Return to the default background sprite.
            if (this.inventoryBreathingSprites.Length > 0)
            {
                this.inventoryBackground.sprite = this.inventoryBreathingSprites[0];
            }
        }

        this.inventoryBreathingCoroutine = null;
    }

    private IEnumerator RestoreAnimatorSpeed(float delay)
    {
        yield return new WaitForSeconds(delay);

        this.useAnimationRestore = null;

        this.EndUseAnimation();
    }

    /// <summary>
    /// Ends a use animation right away: hides the weapon, restores the normal
    /// animation speed and returns the animator to the base state when the Use
    /// state is still playing.
    /// </summary>
    private void EndUseAnimation()
    {
        if (this.weaponPlaceholderRenderer != null)
        {
            this.weaponPlaceholderRenderer.sprite = null;
        }

        this.animator.speed = 1f;

        if (this.animator.enabled &&
            this.animator.GetCurrentAnimatorStateInfo(0).shortNameHash ==
                Animator.StringToHash(UseAnimationState))
        {
            this.animator.Play(BaseAnimationState, 0, 0f);
        }
    }

    /// <summary>
    /// Plays the pickup animation when a pickup animation clip is assigned,
    /// shows the picked-up item sprite and holds the last frame of the
    /// animation for the configured time.
    /// </summary>
    /// <param name="icon">The sprite of the item that was picked up.</param>
    private void PlayPickupSequence(Sprite icon)
    {
        if (this.pickupAnimation == null)
        {
            return;
        }

        if (this.pickupRoutine != null)
        {
            this.StopCoroutine(this.pickupRoutine);
            this.animator.enabled = true;
            this.HidePickedItem();
        }

        if (this.useAnimationRestore != null)
        {
            this.StopCoroutine(this.useAnimationRestore);
            this.useAnimationRestore = null;
        }

        this.EndUseAnimation();

        this.animator.ResetTrigger(UseAnimationState);

        this.PausePlayerMovement(this.pickupAnimation.length + this.pickupHoldDuration);
        this.pickupRoutine = this.StartCoroutine(this.PickupSequence(icon));
    }

    /// <summary>
    /// Plays the pickup animation in the Use state, holds its last frame and
    /// shows the picked-up item sprite while the last frame stays on screen.
    /// </summary>
    /// <param name="icon">The sprite of the item that was picked up.</param>
    /// <returns>The coroutine enumerator.</returns>
    private IEnumerator PickupSequence(Sprite icon)
    {
        this.animator.speed = 1f;
        this.overrideController[UseAnimationState] = this.pickupAnimation;
        this.animator.Play(UseAnimationState, 0, 0f);

        int useStateHash = Animator.StringToHash(UseAnimationState);
        float clipLength = Mathf.Max(0.01f, this.pickupAnimation.length);

        // Wait until the animator has entered the pickup animation state.
        float elapsed = 0f;

        while (elapsed < 1f &&
               this.animator.GetCurrentAnimatorStateInfo(0).shortNameHash != useStateHash)
        {
            elapsed += Time.deltaTime;
            yield return null;
        }

        if (elapsed >= 1f)
        {
            Debug.LogWarning("Pickup animation state 'Use' was not entered.", this);
        }
        else
        {
            this.ShowPickedItem(icon);

            // Wait until the last frame of the animation.
            elapsed = 0f;

            while (elapsed < clipLength &&
                   this.animator.GetCurrentAnimatorStateInfo(0).shortNameHash == useStateHash)
            {
                elapsed += Time.deltaTime;
                yield return null;
            }
        }

        // The animator is stopped, so the last frame is sampled from the clip
        // and stays on screen while the item is shown.
        this.animator.enabled = false;
        this.pickupAnimation.SampleAnimation(this.gameObject, clipLength);
        this.ShowPickedItem(icon);

        yield return new WaitForSeconds(this.pickupHoldDuration);

        this.HidePickedItem();
        this.animator.enabled = true;
        this.pickupRoutine = null;
    }

    /// <summary>
    /// Shows the sprite of the picked-up item in the item display renderer.
    /// </summary>
    /// <param name="icon">The sprite of the picked-up item.</param>
    private void ShowPickedItem(Sprite icon)
    {
        if (this.pickedItemRenderer == null || icon == null)
        {
            return;
        }

        this.pickedItemRenderer.sprite = icon;
        this.pickedItemRenderer.enabled = true;
        this.isPickedItemShown = true;
        this.UpdatePickedItemPosition();
    }

    /// <summary>
    /// Hides the item display renderer.
    /// </summary>
    private void HidePickedItem()
    {
        this.isPickedItemShown = false;

        if (this.pickedItemRenderer == null)
        {
            return;
        }

        this.pickedItemRenderer.enabled = false;
    }

    /// <summary>
    /// Puts the bottom center of the picked-up item sprite on the pickup
    /// placeholder, so the item follows the placeholder during the animation.
    /// </summary>
    private void UpdatePickedItemPosition()
    {
        if (!this.isPickedItemShown ||
            this.pickedItemRenderer == null ||
            this.pickupPlaceholder == null ||
            this.pickedItemRenderer.sprite == null)
        {
            return;
        }

        // Put the bottom center of the sprite on the placeholder.
        Transform itemTransform = this.pickedItemRenderer.transform;
        Sprite icon = this.pickedItemRenderer.sprite;
        float bottomOffset = icon.bounds.min.y * Mathf.Abs(itemTransform.lossyScale.y);
        Vector3 position = this.pickupPlaceholder.position;
        position.y -= bottomOffset;
        itemTransform.position = position;
    }

    private IEnumerator PlayerPauser(float time)
    {
        this.SetCanMove(false);
        yield return new WaitForSeconds(time);
        this.SetCanMove(true);
        this.rigidbody2d.linearVelocity = Vector2.zero;
    }

    private void CreateStatusEffectUI()
    {
        if (this.statusEffectUIPrefab == null)
        {
            return;
        }

        Canvas canvas = EntityWorldUI.FindWorldUICanvas(this.gameObject);
        Camera worldCamera = this.playerCamera != null
            ? this.playerCamera
            : FindAnyObjectByType<Camera>();

        if (canvas == null || worldCamera == null)
        {
            Debug.LogWarning(
                "Could not initialize the player status effect UI: Canvas or Camera not found.",
                this);

            return;
        }

        this.statusWorldUI = new EntityWorldUI(
            this.statusEffectUIPrefab,
            canvas,
            worldCamera,
            this.statusEffectUIOffset,
            includeVitals: false);

        this.playerData.WorldUI = this.statusWorldUI;
    }

    /// <summary>
    /// Creates the overlay that limits how far the player can see while an
    /// effect blinds it.
    /// </summary>
    private void CreateBlindnessOverlay()
    {
        Canvas canvas = EntityWorldUI.FindWorldUICanvas(this.gameObject);
        Camera worldCamera = this.playerCamera != null
            ? this.playerCamera
            : FindAnyObjectByType<Camera>();

        if (canvas == null || worldCamera == null)
        {
            Debug.LogWarning(
                "Could not initialize the blindness overlay: Canvas or Camera not found.",
                this);

            return;
        }

        this.blindnessOverlay = BlindnessOverlay.Create(
            worldCamera,
            this.playerData,
            canvas,
            this.blindnessCircleOffset);
    }

    private void Start()
    {
        this.rigidbody2d = this.GetComponent<Rigidbody2D>();
        this.playerData = this.GetComponent<CrawlerPlayerData>();
        this.animator = this.GetComponent<Animator>();
        this.inputHandler = this.GetComponent<CrawlerInputHandler>();
        this.playerCollider = this.GetComponent<Collider2D>();
        this.stuckLayerMask = LayerMask.GetMask("Wall", "Default");

        if (this.tilemap == null)
        {
            this.tilemap = FindAnyObjectByType<SaveableTilemap>();
        }

        this.overrideController = new AnimatorOverrideController(this.animator.runtimeAnimatorController);
        this.animator.runtimeAnimatorController = this.overrideController;

        if (this.weaponPlaceholderRenderer == null)
        {
            Transform weaponPlaceholder = this.transform.Find("WeaponplaceHolder");

            if (weaponPlaceholder != null)
            {
                this.weaponPlaceholderRenderer =
                    weaponPlaceholder.GetComponent<SpriteRenderer>();
            }
        }

        this.HidePickedItem();

        this.originalCameraLocalPosition = this.playerCamera.transform.localPosition;
        this.originalCameraSize = this.playerCamera.orthographicSize;

        this.inventoryCanvasGroup.alpha = 0f;
        this.inventoryCanvasGroup.interactable = false;
        this.inventoryCanvasGroup.blocksRaycasts = false;

        this.deathCanvasGroup.alpha = 0f;
        this.deathCanvasGroup.interactable = false;
        this.deathCanvasGroup.blocksRaycasts = false;
        this.deathCanvasGroup.gameObject.SetActive(false);

        // The world UI is switched off while the inventory is open and can
        // stay off when a playtest ends during that transition, so every
        // playtest starts with it enabled again.
        EntityWorldUI.SetGlobalEnabled(true);

        this.CreateStatusEffectUI();
        this.CreateBlindnessOverlay();
        this.alertLines = AlertLineRenderer.Create(this.playerData);
    }

    private void Update()
    {
        this.UpdateAnimator();
        this.UpdateInteractionHighlight();
        this.UpdateStuckSuffocation();
        this.UpdateFalling();
    }

    private void UpdateStuckSuffocation()
    {
        if (this.isDead || this.isWon || !this.IsStuckInCollision())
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
            this.playerData.ApplyStatusDamage(
                this.playerData.MaxHealth * SuffocationDamageFraction);
            return;
        }

        this.suffocationTimer += Time.deltaTime;

        if (this.suffocationTimer < SuffocationInterval)
        {
            return;
        }

        this.suffocationTimer -= SuffocationInterval;
        this.playerData.ApplyStatusDamage(
            this.playerData.MaxHealth * SuffocationDamageFraction);
    }

    private bool IsStuckInCollision()
    {
        if (this.playerCollider == null)
        {
            return false;
        }

        Bounds bounds = this.playerCollider.bounds;
        float radius = Mathf.Max(bounds.extents.x, bounds.extents.y);

        Collider2D[] hits = Physics2D.OverlapCircleAll(
            bounds.center,
            radius,
            this.stuckLayerMask);

        foreach (Collider2D hit in hits)
        {
            if (hit.isTrigger ||
                Physics2D.GetIgnoreCollision(this.playerCollider, hit))
            {
                continue;
            }

            ColliderDistance2D distance = this.playerCollider.Distance(hit);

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
        if (this.isDead || this.isWon || this.tilemap == null ||
            !this.tilemap.IsLoaded || this.playerCollider == null)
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
        Bounds bounds = this.playerCollider.bounds;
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

    private void LateUpdate()
    {
        this.statusWorldUI?.UpdateUIPosition(this.transform.position);
        this.UpdatePickedItemPosition();
    }

    private void OnDestroy()
    {
        this.RestoreHighlight();
        this.blindnessOverlay?.Destroy();
        this.alertLines?.Destroy();
        this.statusWorldUI?.Destroy();
    }

    private void FixedUpdate()
    {
        this.UpdateFearSource();

        if (this.CanMove && !this.isDead)
        {
            Vector2 targetPosition = this.rigidbody2d.position +
                (this.GetMovementDirection() * this.playerData.MoveSpeed * Time.fixedDeltaTime);

            this.rigidbody2d.MovePosition(targetPosition);
        }
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (this.isDead)
        {
            return;
        }

        GameObject gameObject = collision.gameObject;

        if (gameObject.CompareTag("Item"))
        {
            ItemObject itemObject = gameObject.GetComponent<ItemObject>();

            if (itemObject == null)
            {
                Debug.LogError("Item object doesn't include ItemObject script!");
                return;
            }

            Item item = itemObject.TakeItem();
            Sprite itemIcon = item.Icon;

            if (item is ConsumableItem consumable)
            {
                bool wasFleeing = this.IsFleeing;

                consumable.Use(this, this.playerData);

                // A potion that frightens the player is the thing it runs
                // from, so it runs away from where the potion was picked up.
                if (!wasFleeing && this.IsFleeing)
                {
                    this.fearSource = null;
                    this.fearOrigin = (Vector2)gameObject.transform.position;
                }

                Destroy(item);
            }
            else
            {
                this.playerData.AddToInventory(item);
            }

            this.PlayPickupSequence(itemIcon);

            Destroy(gameObject);
        }
    }

    private void UpdateAnimator()
    {
        if (this.isDead)
        {
            return;
        }

        Vector2 dir = this.CanMove
            ? this.GetMovementDirection()
            : Vector2.zero;

        if (dir != Vector2.zero)
        {
            this.lastFacingDirection = dir;
        }

        this.animator.SetFloat("MoveX", this.lastFacingDirection.x);
        this.animator.SetFloat("MoveY", this.lastFacingDirection.y);

        // A rooted player still turns, but its move speed is zero, so it keeps
        // the idle animation instead of walking on the spot.
        bool isWalking =
            dir.sqrMagnitude > 0f &&
            this.playerData.MoveSpeed > 0f;

        this.animator.SetFloat("Speed", isWalking ? 1f : 0f);
    }

    /// <summary>
    /// Finds the ready interactable object in the cell in front of the player.
    /// </summary>
    /// <returns>The ready interactable, or null when there is none.</returns>
    private IInteractable FindInteractable()
    {
        Vector2 direction = this.GetCardinalFacingDirection();

        // Player and entity roots sit at the bottom-center of their cells, so
        // add half a cell up to check the center of the cell in front.
        Vector2 cellCenter =
            (Vector2)this.transform.position +
            new Vector2(0f, 0.5f) +
            direction;

        Collider2D[] hits = Physics2D.OverlapPointAll(cellCenter);

        foreach (Collider2D hit in hits)
        {
            IInteractable interactable =
                hit.GetComponentInParent<IInteractable>();

            if (interactable != null && interactable.CanInteract(this))
            {
                return interactable;
            }
        }

        return null;
    }

    /// <summary>
    /// Gets the facing direction snapped to one of the four cardinal
    /// directions.
    /// </summary>
    /// <returns>The cardinal direction the player faces.</returns>
    private Vector2 GetCardinalFacingDirection()
    {
        Vector2 facing = this.lastFacingDirection;

        if (facing == Vector2.zero)
        {
            return Vector2.down;
        }

        if (Mathf.Abs(facing.x) > Mathf.Abs(facing.y))
        {
            return facing.x >= 0f ? Vector2.right : Vector2.left;
        }

        return facing.y >= 0f ? Vector2.up : Vector2.down;
    }

    /// <summary>
    /// Tints the ready interactable object and restores the color of the
    /// previous one.
    /// </summary>
    private void UpdateInteractionHighlight()
    {
        IInteractable interactable = this.isDead || !this.CanMove
            ? null
            : this.FindInteractable();

        if (interactable == this.currentInteractable)
        {
            return;
        }

        this.RestoreHighlight();
        this.currentInteractable = interactable;

        if (interactable == null)
        {
            return;
        }

        SpriteRenderer renderer = interactable.HighlightRenderer;

        if (renderer == null)
        {
            return;
        }

        this.highlightedRenderer = renderer;
        this.highlightedOriginalColor = renderer.color;
        renderer.color = this.interactionHighlightColor;
    }

    /// <summary>
    /// Restores the color of the highlighted renderer.
    /// </summary>
    private void RestoreHighlight()
    {
        if (this.highlightedRenderer != null)
        {
            this.highlightedRenderer.color = this.highlightedOriginalColor;
        }

        this.highlightedRenderer = null;
    }

    /// <summary>
    /// Gets the direction the player moves in. A feared player walks away from
    /// the source of the fear, whatever direction it presses, until the effect
    /// is over.
    /// </summary>
    /// <returns>The direction to move in.</returns>
    private Vector2 GetMovementDirection()
    {
        return this.IsFleeing
            ? this.GetFleeDirection()
            : this.movementDirection;
    }

    /// <summary>
    /// Gets the direction that leads away from the source of the fear.
    /// </summary>
    /// <returns>
    /// The direction to run away in, or the pressed direction when there is
    /// nothing left to run from.
    /// </returns>
    private Vector2 GetFleeDirection()
    {
        Vector2? source = this.FearSourcePosition;

        if (!source.HasValue)
        {
            return this.movementDirection;
        }

        Vector2 position = this.rigidbody2d != null
            ? this.rigidbody2d.position
            : (Vector2)this.transform.position;

        Vector2 away = position - source.Value;

        if (away.sqrMagnitude < 0.0001f)
        {
            // Standing on the source leaves no direction away from it, so the
            // player keeps running the way it already ran instead of steering.
            return this.lastFleeDirection != Vector2.zero
                ? this.lastFleeDirection
                : this.movementDirection;
        }

        this.lastFleeDirection = away.normalized;

        return this.lastFleeDirection;
    }

    /// <summary>
    /// Keeps the position the player runs away from up to date. A source that
    /// still exists is followed, and the last place it was at is kept when it
    /// disappears, so a fear never ends early because its source broke.
    /// </summary>
    private void UpdateFearSource()
    {
        if (!this.IsFleeing)
        {
            // Forget the source once the fear is over, so the next fear starts
            // from whatever applies it.
            this.fearSource = null;
            this.fearOrigin = null;
            this.lastFleeDirection = Vector2.zero;
            return;
        }

        if (this.fearSource != null)
        {
            this.fearOrigin = (Vector2)this.fearSource.position;
        }
    }

    /// <summary>
    /// Remembers where a fear came from, so the player runs away from the
    /// entity or trap that applied it.
    /// </summary>
    /// <param name="damage">The damage that may apply fear.</param>
    private void RememberFearSource(DamageInfo damage)
    {
        if (damage.Effects == null || !(damage.Source is Component source))
        {
            return;
        }

        foreach (StatusEffectApplication application in damage.Effects)
        {
            if (application.Definition != null &&
                application.Definition.FleesFromAttacker)
            {
                this.fearSource = source.transform;

                // Keep the place the source was at, so a source that breaks on
                // impact still leaves something to run away from.
                this.fearOrigin = (Vector2)source.transform.position;
                return;
            }
        }
    }
}
