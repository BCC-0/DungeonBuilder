using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Direction = EnemyBody.Direction;

/// <summary>
/// The pig head. It only attacks when the enemy is attacked: it turns to
/// whatever hit the body, plays its attack animation and then alerts every
/// enemy within the detection range of the body.
/// </summary>
public class PigHead : EnemyHead
{
    private readonly List<StatusEffectLineVisual> alertLines = new List<StatusEffectLineVisual>();
    private readonly List<EnemyBody> alertTargets = new List<EnemyBody>();

    [Header("Alert")]
    [SerializeField]
    [Min(0f)]
    [SaveField(0, 300, displayName: "alert duration (s)", description: "How long the alerted enemies stay alerted, in seconds. Zero lasts until the effect is removed, like the potion.")]
    private float alertDuration = 5f;

    [SerializeField]
    [Tooltip("The status effect the alerted enemies receive, such as the alert effect.")]
    private StatusEffectDefinition alertEffect;

    [Header("Alert Lines")]
    [SerializeField]
    [Tooltip("The line that is briefly faded in from this enemy to every enemy it alerts. Leave empty to alert without lines.")]
    private StatusEffectLineVisual alertLinePrefab;

    [SerializeField]
    [Tooltip("How long the alert lines take to fade in, in seconds.")]
    private float alertLineFadeInDuration = 0.15f;

    [SerializeField]
    [Tooltip("How long the alert lines take to fade out after the alert ends, in seconds.")]
    private float alertLineFadeOutDuration = 0.25f;

    [Header("Animation")]
    [SerializeField]
    private Animator animator;

    private bool isAttacking;
    private Direction attackDirection;
    private float alertLinesShownTime;
    private string currentAnimation;
    private string warnedAnimation;

    /// <summary>
    /// Gets the direction used for sorting, including the locked attack
    /// direction while the pig attacks.
    /// </summary>
    protected override Direction SortingDirection => this.HeadDirection;

    /// <summary>
    /// Gets the direction the head is actually looking: the locked attack
    /// direction while attacking, otherwise the body's facing direction.
    /// </summary>
    private Direction HeadDirection =>
        this.isAttacking ? this.attackDirection : this.FacingDirection;

    /// <summary>
    /// Attacks when the enemy is hit, towards whatever hit it. A hit during
    /// the attack is ignored, so the alert is never interrupted.
    /// </summary>
    /// <param name="damage">The damage the body is about to receive.</param>
    public override void OnDamageReceived(ref DamageInfo damage)
    {
        if (this.isAttacking || this.Body == null)
        {
            return;
        }

        this.StartCoroutine(this.AttackAndAlert(damage.Direction));
    }

    /// <summary>
    /// Keeps the alert lines following their targets every frame.
    /// </summary>
    public override void Tick()
    {
        this.UpdateAlertLines();
    }

    /// <summary>
    /// Removes the alert lines when the enemy dies.
    /// </summary>
    public override void OnDeath()
    {
        this.ClearAlertLines();
    }

    /// <summary>
    /// Initializes the head, shows the idle animation and hides any lines.
    /// </summary>
    protected override void OnAttached()
    {
        if (this.animator == null)
        {
            this.animator = this.GetComponent<Animator>();
        }

        this.isAttacking = false;
        this.currentAnimation = null;
        this.HideAlertLines();

        this.UpdateSortingOrder();
        this.RefreshAnimation();
    }

    /// <summary>
    /// Updates the head when its facing direction changes.
    /// </summary>
    protected override void OnFacingDirectionChanged()
    {
        this.UpdateSortingOrder();

        if (!this.isAttacking)
        {
            this.RefreshAnimation();
        }
    }

    /// <summary>
    /// Snaps a vector to the nearest of the four cardinal directions.
    /// </summary>
    /// <param name="vector">The vector to snap.</param>
    /// <returns>The closest direction.</returns>
    private static Direction GetCardinalDirection(Vector2 vector)
    {
        if (Mathf.Abs(vector.x) > Mathf.Abs(vector.y))
        {
            return vector.x >= 0f ? Direction.Right : Direction.Left;
        }

        return vector.y >= 0f ? Direction.Up : Direction.Down;
    }

    /// <summary>
    /// Turns to the attacker, plays the attack animation and then alerts the
    /// enemies around this one.
    /// </summary>
    /// <param name="damageDirection">The direction the damage travels in.</param>
    /// <returns>An enumerator for the attack coroutine.</returns>
    private IEnumerator AttackAndAlert(Vector2 damageDirection)
    {
        // The damage travels away from the attacker, so the head turns back.
        Vector2 toAttacker = -damageDirection;

        this.attackDirection = toAttacker.sqrMagnitude > 0.01f
            ? GetCardinalDirection(toAttacker)
            : this.FacingDirection;

        this.isAttacking = true;

        string attackAnimation = "Attack" + this.attackDirection;

        this.Play(attackAnimation, true);
        this.UpdateSortingOrder();

        if (this.HasAnimation(attackAnimation))
        {
            yield return this.WaitForAttackAnimation(attackAnimation);
        }

        this.isAttacking = false;

        this.UpdateSortingOrder();
        this.RefreshAnimation();

        this.AlertEnemies();
    }

    /// <summary>
    /// Waits until the attack animation has been entered and has finished.
    /// </summary>
    /// <param name="animationName">The attack animation that is played.</param>
    /// <returns>An enumerator for the waiting.</returns>
    private IEnumerator WaitForAttackAnimation(string animationName)
    {
        // Unity enters the state on the next frame, so wait at most two.
        for (int frame = 0;
             frame < 2 && this.animator != null &&
             !this.animator.GetCurrentAnimatorStateInfo(0).IsName(animationName);
             frame++)
        {
            yield return null;
        }

        // Let the attack animation finish.
        while (this.animator != null &&
               this.animator.GetCurrentAnimatorStateInfo(0).IsName(animationName) &&
               this.animator.GetCurrentAnimatorStateInfo(0).normalizedTime < 1f)
        {
            yield return null;
        }
    }

    /// <summary>
    /// Applies the alert effect to every enemy within the detection range of
    /// the body and starts the alert lines towards them.
    /// </summary>
    private void AlertEnemies()
    {
        this.alertTargets.Clear();

        if (this.alertEffect == null || this.Body == null)
        {
            return;
        }

        float range = this.Body.DetectionRange;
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

            if (Vector2.Distance(origin, enemy.transform.position) > range)
            {
                continue;
            }

            enemy.ApplyStatusEffect(
                this.alertEffect,
                this.alertDuration);

            this.alertTargets.Add(enemy);
        }

        this.ShowAlertLines();
    }

    /// <summary>
    /// Starts the alert lines, fading in from this enemy to every alerted
    /// enemy.
    /// </summary>
    private void ShowAlertLines()
    {
        this.alertLinesShownTime = Time.time;

        if (this.alertLinePrefab == null || this.alertTargets.Count == 0)
        {
            this.HideAlertLines();
            return;
        }

        while (this.alertLines.Count < this.alertTargets.Count)
        {
            this.alertLines.Add(Instantiate(
                this.alertLinePrefab,
                this.transform));
        }

        this.UpdateAlertLines();
    }

    /// <summary>
    /// Fades the alert lines in, holds them while the alert lasts and fades
    /// them out again. Extra lines of an earlier, longer alert are hidden.
    /// </summary>
    private void UpdateAlertLines()
    {
        if (this.alertTargets.Count == 0)
        {
            return;
        }

        float elapsed = Time.time - this.alertLinesShownTime;

        float fadeIn = Mathf.Max(0f, this.alertLineFadeInDuration);

        // A duration of zero lasts until the effect is removed, so the lines never fade out.
        float hold = this.alertDuration > 0f
            ? this.alertDuration
            : float.PositiveInfinity;

        float fadeOut = Mathf.Max(0f, this.alertLineFadeOutDuration);

        float opacity;

        if (elapsed < fadeIn)
        {
            opacity = fadeIn > 0f ? elapsed / fadeIn : 1f;
        }
        else if (elapsed < fadeIn + hold)
        {
            opacity = 1f;
        }
        else if (elapsed < fadeIn + hold + fadeOut)
        {
            opacity = fadeOut > 0f
                ? 1f - ((elapsed - fadeIn - hold) / fadeOut)
                : 0f;
        }
        else
        {
            opacity = 0f;
        }

        // The first frame has an opacity of zero, so only clear the lines after the fade out.
        if (elapsed >= fadeIn + hold + fadeOut)
        {
            this.ClearAlertLines();
            return;
        }

        Vector3 from = this.transform.position;

        for (int i = 0; i < this.alertLines.Count; i++)
        {
            StatusEffectLineVisual line = this.alertLines[i];

            if (line == null)
            {
                continue;
            }

            EnemyBody target = i < this.alertTargets.Count
                ? this.alertTargets[i]
                : null;

            if (target == null)
            {
                line.Hide();
                continue;
            }

            line.Show(from, target.transform.position, i);
            line.SetOpacity(opacity);
        }
    }

    /// <summary>
    /// Hides the alert lines without destroying them.
    /// </summary>
    private void HideAlertLines()
    {
        foreach (StatusEffectLineVisual line in this.alertLines)
        {
            if (line != null)
            {
                line.Hide();
            }
        }
    }

    /// <summary>
    /// Destroys the alert lines and forgets the alerted enemies.
    /// </summary>
    private void ClearAlertLines()
    {
        foreach (StatusEffectLineVisual line in this.alertLines)
        {
            if (line != null)
            {
                Destroy(line.gameObject);
            }
        }

        this.alertLines.Clear();
        this.alertTargets.Clear();
    }

    /// <summary>
    /// Shows the attack animation while attacking, and the idle animation of
    /// the facing direction otherwise.
    /// </summary>
    private void RefreshAnimation()
    {
        if (this.isAttacking)
        {
            this.Play("Attack" + this.attackDirection);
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
            "The pig head has no animation state '" + stateName + "'. The head expects Idle and Attack plus the direction, like the chicken.",
            this);
    }
}
