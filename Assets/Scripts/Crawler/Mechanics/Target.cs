using UnityEngine;

/// <summary>
/// A target that triggers when it takes damage from the player or an enemy.
/// It stays triggered for the trigger duration. A duration of zero stays
/// triggered forever. New damage restarts the timer.
/// </summary>
public class Target : PuzzleElement, IDamageable
{
    [SaveField(0, 300, displayName: "trigger duration (s)", description: "How long the target stays triggered after it takes damage, in seconds. Zero stays triggered forever.")]
    [SerializeField]
    private float triggerDuration = 5f;

    private bool isTriggered;
    private float remainingTime;

    /// <summary>
    /// Gets a value indicating whether the target is triggered.
    /// </summary>
    public bool IsTriggered => this.isTriggered;

    /// <inheritdoc/>
    public Team Team => Team.Neutral;

    /// <inheritdoc/>
    public void TakeDamage(DamageInfo info)
    {
        if (info.Amount <= 0f)
        {
            return;
        }

        this.remainingTime = Mathf.Max(0f, this.triggerDuration);

        if (this.isTriggered)
        {
            return;
        }

        this.isTriggered = true;
        this.SetTriggered(true);
    }

    private void Update()
    {
        if (!this.isTriggered || this.triggerDuration <= 0f)
        {
            return;
        }

        this.remainingTime -= Time.deltaTime;

        if (this.remainingTime > 0f)
        {
            return;
        }

        this.isTriggered = false;
        this.SetTriggered(false);
    }
}
