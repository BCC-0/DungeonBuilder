using UnityEngine;

/// <summary>
/// Draws one line from an entity to a target for a status effect, such as the
/// alert line to an enemy. Place this on a prefab together with a
/// <see cref="LineRenderer"/>: the width, the colours, the material, the
/// sorting and every child effect are edited on that prefab, and
/// <see cref="AlertLineRenderer"/> only moves the line.
/// </summary>
public class StatusEffectLineVisual : MonoBehaviour
{
    [SerializeField]
    [Tooltip("The renderer that draws this line. Leave empty to use the renderer on this object.")]
    private LineRenderer line;

    [SerializeField]
    [Tooltip("How far above the feet of the entity the line starts, in world units.")]
    private float startHeight = 0.5f;

    [SerializeField]
    [Tooltip("How far above the feet of the target the line ends, in world units.")]
    private float endHeight = 0.5f;

    [SerializeField]
    [Range(0f, 1f)]
    [Tooltip("How much more transparent every line after the first one is. 0.3 draws the second line at 70 percent opacity.")]
    private float opacityFalloffPerExtraLine = 0.3f;

    [SerializeField]
    [Tooltip("The particle system that sheds particles along the line. Leave empty to use the system on this object or on a child. Everything it emits is configured on the prefab.")]
    private ParticleSystem particles;

    private Color startColor;
    private Color endColor;
    private bool colorsStored;
    private Vector3 shapeScale;
    private bool shapeScaleStored;
    private float shownOpacity = 1f;

    /// <summary>
    /// Shows this line between the entity and its target.
    /// </summary>
    /// <param name="from">The position of the entity the line starts at.</param>
    /// <param name="to">The position of the target the line ends at.</param>
    /// <param name="targetIndex">
    /// The index of this line among the lines of the effect, starting at zero.
    /// </param>
    public void Show(Vector3 from, Vector3 to, int targetIndex)
    {
        LineRenderer renderer = this.GetLine();

        if (renderer == null)
        {
            return;
        }

        this.gameObject.SetActive(true);
        this.StoreColors(renderer);

        renderer.useWorldSpace = true;
        renderer.positionCount = 2;
        renderer.SetPosition(0, from + (Vector3.up * this.startHeight));
        renderer.SetPosition(1, to + (Vector3.up * this.endHeight));

        this.shownOpacity = Mathf.Clamp01(
            1f - (this.opacityFalloffPerExtraLine * targetIndex));

        this.ApplyColors(renderer, this.shownOpacity);

        this.PlaceParticles(from, to);
    }

    /// <summary>
    /// Hides this line until it is shown again.
    /// </summary>
    public void Hide()
    {
        this.gameObject.SetActive(false);
    }

    /// <summary>
    /// Sets how transparent this line is drawn, where zero hides it and one
    /// draws it at the opacity it was shown with. The hue of the prefab is
    /// never changed, so a fade only touches the alpha of its colours.
    /// </summary>
    /// <param name="opacity">The opacity from zero to one.</param>
    public void SetOpacity(float opacity)
    {
        LineRenderer renderer = this.GetLine();

        if (renderer == null)
        {
            return;
        }

        this.StoreColors(renderer);
        this.ApplyColors(renderer, Mathf.Clamp01(opacity) * this.shownOpacity);
    }

    /// <summary>
    /// Draws the colours of the prefab with the given opacity.
    /// </summary>
    /// <param name="renderer">The renderer to colour.</param>
    /// <param name="opacity">The opacity from zero to one.</param>
    private void ApplyColors(LineRenderer renderer, float opacity)
    {
        renderer.startColor = new Color(
            this.startColor.r,
            this.startColor.g,
            this.startColor.b,
            this.startColor.a * opacity);

        renderer.endColor = new Color(
            this.endColor.r,
            this.endColor.g,
            this.endColor.b,
            this.endColor.a * opacity);
    }

    /// <summary>
    /// Gets the renderer that draws this line.
    /// </summary>
    /// <returns>The renderer, or null when this object has none.</returns>
    private LineRenderer GetLine()
    {
        if (this.line == null)
        {
            this.line = this.GetComponent<LineRenderer>();
        }

        return this.line;
    }

    /// <summary>
    /// Remembers the colours of the prefab, so showing the line only changes
    /// their opacity and never their hue.
    /// </summary>
    /// <param name="renderer">The renderer to read the colours from.</param>
    private void StoreColors(LineRenderer renderer)
    {
        if (this.colorsStored)
        {
            return;
        }

        this.colorsStored = true;
        this.startColor = renderer.startColor;
        this.endColor = renderer.endColor;
    }

    /// <summary>
    /// Gets the particle system that is spread along this line.
    /// </summary>
    /// <returns>The particle system, or null when this object has none.</returns>
    private ParticleSystem GetParticles()
    {
        if (this.particles == null)
        {
            this.particles = this.GetComponentInChildren<ParticleSystem>();
        }

        return this.particles;
    }

    /// <summary>
    /// Moves the particle system onto the middle of the line and stretches its
    /// emission shape along the line, so the system sheds particles over the
    /// whole line with the settings of the prefab.
    /// </summary>
    /// <param name="from">The position the line starts at.</param>
    /// <param name="to">The position the line ends at.</param>
    private void PlaceParticles(Vector3 from, Vector3 to)
    {
        ParticleSystem system = this.GetParticles();

        if (system == null)
        {
            return;
        }

        Vector3 start = from + (Vector3.up * this.startHeight);
        Vector3 end = to + (Vector3.up * this.endHeight);

        Vector3 direction = end - start;
        float length = Mathf.Max(direction.magnitude, 0.01f);

        system.transform.position = (start + end) * 0.5f;
        system.transform.rotation = Quaternion.Euler(
            0f,
            0f,
            Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);

        this.StoreShapeScale(system);

        ParticleSystem.ShapeModule shape = system.shape;
        shape.scale = new Vector3(length, this.shapeScale.y, this.shapeScale.z);
    }

    /// <summary>
    /// Remembers the shape scale of the prefab, so the line only stretches
    /// the shape along its length and never touches the other axes.
    /// </summary>
    /// <param name="system">The system to read the shape scale from.</param>
    private void StoreShapeScale(ParticleSystem system)
    {
        if (this.shapeScaleStored)
        {
            return;
        }

        this.shapeScaleStored = true;
        this.shapeScale = system.shape.scale;
    }
}
