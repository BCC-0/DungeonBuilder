using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Draws the black ring of the blindness overlay: transparent around its
/// middle, fading to solid black towards its edge.
/// </summary>
[RequireComponent(typeof(CanvasRenderer))]
public class VisionMask : MaskableGraphic
{
    private const int SegmentCount = 64;
    private const int FadeSteps = 8;
    private const float RebuildTolerance = 0.25f;

    private float visibleRadius;
    private float fadeRadius;
    private float coverageRadius;

    /// <summary>
    /// Sets the sizes of the visible hole and of the fade around it, in the
    /// units of the canvas.
    /// </summary>
    /// <param name="visibleRadius">The radius that stays completely visible.</param>
    /// <param name="fadeRadius">The radius where the black is solid.</param>
    /// <param name="coverageRadius">The radius the black reaches at least.</param>
    public void SetRadii(
        float visibleRadius,
        float fadeRadius,
        float coverageRadius)
    {
        bool changed =
            Mathf.Abs(this.visibleRadius - visibleRadius) > RebuildTolerance ||
            Mathf.Abs(this.fadeRadius - fadeRadius) > RebuildTolerance ||
            Mathf.Abs(this.coverageRadius - coverageRadius) > RebuildTolerance;

        this.visibleRadius = visibleRadius;
        this.fadeRadius = fadeRadius;
        this.coverageRadius = coverageRadius;

        if (changed)
        {
            this.SetVerticesDirty();
        }
    }

    /// <summary>
    /// Builds the ring, with smoothly increasing opacity along its inner edge.
    /// </summary>
    /// <param name="vh">The vertices to fill.</param>
    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();

        if (this.visibleRadius <= 0f || this.coverageRadius <= 0f)
        {
            return;
        }

        float fadeEnd = Mathf.Max(
            this.fadeRadius,
            this.visibleRadius + 0.01f);

        int ringCount = FadeSteps + 2;

        for (int segment = 0; segment <= SegmentCount; segment++)
        {
            float angle = (Mathf.PI * 2f * segment) / SegmentCount;
            Vector2 direction = new Vector2(
                Mathf.Cos(angle),
                Mathf.Sin(angle));

            this.AddVertex(vh, direction * this.visibleRadius, 0f);

            for (int step = 1; step <= FadeSteps; step++)
            {
                float progress = step / (float)FadeSteps;
                float radius = Mathf.Lerp(
                    this.visibleRadius,
                    fadeEnd,
                    progress);

                this.AddVertex(
                    vh,
                    direction * radius,
                    Mathf.SmoothStep(0f, 1f, progress));
            }

            this.AddVertex(vh, direction * this.coverageRadius, 1f);
        }

        for (int segment = 0; segment < SegmentCount; segment++)
        {
            int column = segment * ringCount;

            for (int ring = 0; ring < ringCount - 1; ring++)
            {
                int start = column + ring;
                int nextColumn = start + ringCount;

                vh.AddTriangle(start, start + 1, nextColumn);
                vh.AddTriangle(nextColumn, start + 1, nextColumn + 1);
            }
        }
    }

    /// <summary>
    /// Adds one vertex of the ring in black, with the given opacity.
    /// </summary>
    /// <param name="vh">The vertices to add to.</param>
    /// <param name="position">The position in the canvas.</param>
    /// <param name="alpha">The opacity from zero to one.</param>
    private void AddVertex(VertexHelper vh, Vector2 position, float alpha)
    {
        UIVertex vertex = UIVertex.simpleVert;
        vertex.position = position;
        vertex.color = new Color32(
            0,
            0,
            0,
            (byte)Mathf.RoundToInt(Mathf.Clamp01(alpha) * 255f));

        vh.AddVert(vertex);
    }
}
