using UnityEngine;

/// <summary>
/// A wave of particles that spreads from its own position out to a range in a
/// fixed time and fades out on the way. Put it on a prefab and give that prefab
/// to a head, so every attack that sends out a wave reuses the same particles,
/// material and timing.
/// </summary>
[RequireComponent(typeof(ParticleSystem))]
public class ParticleWave : MonoBehaviour
{
    [SerializeField]
    [Min(0.01f)]
    [Tooltip("How many seconds the wave takes to reach the range it is asked to reach, and to fade out. The particle speed is calculated from it.")]
    private float travelTime = 0.5f;

    [SerializeField]
    [Tooltip("Whether the wave removes its own object when its particles are gone.")]
    private bool destroyWhenFinished = true;

    private ParticleSystem particles;
    private float playTime = -1f;

    /// <summary>
    /// Gets the particle system that draws the wave.
    /// </summary>
    private ParticleSystem Particles
    {
        get
        {
            if (this.particles == null)
            {
                this.particles = this.GetComponent<ParticleSystem>();
            }

            return this.particles;
        }
    }

    /// <summary>
    /// Plays the wave so that it reaches the range at the end of the travel
    /// time, fully faded out at that moment.
    /// </summary>
    /// <param name="range">The distance the wave has to reach, in world units.</param>
    public void Play(float range)
    {
        ParticleSystem wave = this.Particles;

        if (wave == null || range <= 0f)
        {
            return;
        }

        wave.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        this.LockWaveMotion();

        float time = Mathf.Max(0.01f, this.travelTime);
        float distance = Mathf.Max(0.01f, range - this.GetStartRadius());

        ParticleSystem.MainModule main = wave.main;
        main.startLifetime = time;
        main.startSpeed = distance / time / this.GetSpeedScale();

        ParticleSystem.ColorOverLifetimeModule fade = wave.colorOverLifetime;
        fade.enabled = true;
        fade.color = new ParticleSystem.MinMaxGradient(BuildFade());

        wave.Play();

        this.playTime = Time.time;
    }

    /// <summary>
    /// Builds the colour fade that turns the wave invisible by the end of its
    /// life, which is when it reaches the range.
    /// </summary>
    /// <returns>The gradient of the wave over its lifetime.</returns>
    private static Gradient BuildFade()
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
    /// Gets the distance the particles start away from the centre of the wave,
    /// which the wave does not have to travel to reach the range.
    /// </summary>
    /// <returns>The radius of the emission shape in world units.</returns>
    private float GetStartRadius()
    {
        ParticleSystem.ShapeModule shape = this.Particles.shape;

        if (shape.shapeType != ParticleSystemShapeType.Circle)
        {
            return 0f;
        }

        Vector3 lossyScale = this.Particles.transform.lossyScale;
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
        ParticleSystem.MainModule main = this.Particles.main;

        if (main.simulationSpace == ParticleSystemSimulationSpace.World ||
            main.scalingMode == ParticleSystemScalingMode.Shape)
        {
            return 1f;
        }

        Vector3 scale = main.scalingMode == ParticleSystemScalingMode.Local
            ? this.Particles.transform.localScale
            : this.Particles.transform.lossyScale;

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
        ParticleSystem wave = this.Particles;

        ParticleSystem.MainModule main = wave.main;
        main.gravityModifier = 0f;
        main.simulationSpeed = 1f;

        ParticleSystem.VelocityOverLifetimeModule velocity =
            wave.velocityOverLifetime;
        velocity.enabled = false;

        ParticleSystem.LimitVelocityOverLifetimeModule limit =
            wave.limitVelocityOverLifetime;
        limit.enabled = false;

        ParticleSystem.ForceOverLifetimeModule force = wave.forceOverLifetime;
        force.enabled = false;

        ParticleSystem.NoiseModule noise = wave.noise;
        noise.enabled = false;
    }

    /// <summary>
    /// Removes the wave when its particles are gone, so a head does not have to
    /// clean up after every wave.
    /// </summary>
    private void Update()
    {
        if (!this.destroyWhenFinished || this.playTime < 0f)
        {
            return;
        }

        // The particles need a moment to start, so check only after the travel.
        if (Time.time - this.playTime < this.travelTime)
        {
            return;
        }

        if (!this.Particles.IsAlive(true))
        {
            Destroy(this.gameObject);
        }
    }
}
