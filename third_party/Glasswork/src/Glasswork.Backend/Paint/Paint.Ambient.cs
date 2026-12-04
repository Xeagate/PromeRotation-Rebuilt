using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Glasswork.Backend.Effects;
using Glasswork.Effects;

namespace Glasswork.Backend;

public static partial class Paint
{
    private const float DefaultGlowRadius = 16f;
    private const int MinGlowRings = 2;

    /// <summary>
    /// Fills a rounded rectangle with a mesh gradient: the outline from <see cref="Outline"/>, resampled every 40 pixels
    /// and inset in rings toward the centre, each vertex coloured by the field at its place, as one indexed mesh on the
    /// font atlas's white pixel with an anti-aliased edge. Empty <see cref="MeshGradientSpec.Colors"/> take
    /// <see cref="MeshGradientSpec.FromLook"/>'s colours from the frame's Look. Under the frame's
    /// <see cref="Look.ReduceMotion"/> the field holds its first frame; under <see cref="Look.IncreaseContrast"/> the
    /// Look's <see cref="Look.Background"/> fills the shape instead. A 1280 by 800 rect takes about two thousand
    /// vertices and well under a millisecond of CPU.
    /// </summary>
    /// <param name="drawList">The draw list to paint into.</param>
    /// <param name="rect">The rectangle, in screen pixels.</param>
    /// <param name="radius">The corner radii, in pixels.</param>
    /// <param name="style">The corner curve.</param>
    /// <param name="spec">The field.</param>
    /// <param name="time">Seconds on the frame clock: <see cref="Frame.Time"/>, or the surface's time.</param>
    /// <param name="opacity">Multiplies every vertex's alpha.</param>
    public static void MeshGradient(ImDrawListPtr drawList, Rect rect, Corners radius, CornerStyle style, in MeshGradientSpec spec, double time, float opacity = 1f) =>
        MeshGradientUnder(drawList, rect, radius, style, in spec, time, opacity, AmbientLook.Current);

    /// <summary>
    /// Soft coloured rings around a rounded rectangle: the shape filled at the glow's edge alpha, then rings out to
    /// <see cref="GlowSpec.Radius"/> times <paramref name="scale"/> pixels whose alpha falls off on the curve
    /// <see cref="Shadow"/> uses, as one indexed mesh. A transparent colour takes the frame Look's
    /// <see cref="Look.Accent"/>; a pulse breathes between 60 and 100 percent of the intensity on
    /// <paramref name="time"/>, and holds at 100 percent under <see cref="Look.ReduceMotion"/>. Nothing is drawn under
    /// <see cref="Look.IncreaseContrast"/> or at zero intensity. Draw it before the shape it lights.
    /// </summary>
    /// <param name="drawList">The draw list to paint into.</param>
    /// <param name="rect">The shape, in screen pixels.</param>
    /// <param name="radius">The shape's corner radii, in pixels.</param>
    /// <param name="style">The corner curve.</param>
    /// <param name="glow">The glow.</param>
    /// <param name="scale">Pixels per logical unit, for the reach.</param>
    /// <param name="time">Seconds on the frame clock, for the pulse.</param>
    public static void Glow(ImDrawListPtr drawList, Rect rect, Corners radius, CornerStyle style, in GlowSpec glow, float scale, double time) =>
        GlowUnder(drawList, rect, radius, style, in glow, scale, time, AmbientLook.Current);

    /// <summary>
    /// Grain over a rounded rectangle: <paramref name="glass"/>'s <see cref="GlassLayer.NoiseTexture"/> tiled at one
    /// texel per pixel from the rect's whole-pixel corner, light and dark specks at an alpha of up to
    /// <paramref name="amount"/> (0.04 to 0.08 reads as film grain). Grain over a mesh gradient hides the bands eight
    /// bit colour leaves in a wide smooth area. Nothing is drawn without a layer whose device made the texture, or under
    /// the frame Look's <see cref="Look.ReduceTransparency"/> or <see cref="Look.IncreaseContrast"/>.
    /// </summary>
    /// <param name="drawList">The draw list to paint into.</param>
    /// <param name="rect">The rectangle, in screen pixels.</param>
    /// <param name="radius">The corner radii, in pixels.</param>
    /// <param name="style">The corner curve.</param>
    /// <param name="amount">The strongest speck's alpha, 0 to 1.</param>
    /// <param name="glass">The layer that holds the noise texture, or null to draw nothing.</param>
    public static void Grain(ImDrawListPtr drawList, Rect rect, Corners radius, CornerStyle style, float amount, GlassLayer? glass)
    {
        if (!CanDraw(drawList, rect) || glass is null || !(amount > 0f))
        {
            return;
        }

        var look = AmbientLook.Current;
        if (look is not null && (look.ReduceTransparency || look.IncreaseContrast))
        {
            return;
        }

        var texture = glass.NoiseTexture;
        if (texture == 0)
        {
            return;
        }

        Span<Vector2> outline = stackalloc Vector2[RoundedOutline.MaxPoints];
        var count = RoundedOutline.Build(outline, rect, radius, style);
        var color = Color.White.WithAlpha(MathF.Min(amount, 1f)).ToAbgr();
        GrainTiles.Emit(drawList, rect, radius.Clamped(rect.Size), outline[..count], new ImTextureID(texture), color);
    }

    internal static void MeshGradientUnder(ImDrawListPtr drawList, Rect rect, Corners radius, CornerStyle style, in MeshGradientSpec spec, double time, float opacity, Look? look)
    {
        if (!CanDraw(drawList, rect) || !(opacity > 0f))
        {
            return;
        }

        opacity = MathF.Min(opacity, 1f);
        if (look is not null && look.IncreaseContrast)
        {
            Fill(drawList, rect, radius, style, look.Background.MultiplyAlpha(opacity));
            return;
        }

        var field = spec;
        if (field.Colors.IsEmpty)
        {
            if (look is null)
            {
                return;
            }

            field.Colors = AmbientLook.Colors(look);
        }

        var fieldTime = look is not null && look.ReduceMotion ? 0.0 : time;
        if (Inspector.Recording)
        {
            InspectorRecorder.Paint(InspectorRole.Fill, MeshGradientField.Evaluate(in field, new Vector2(0.5f), fieldTime).MultiplyAlpha(opacity), rect);
        }

        var sampler = new MeshGradientSampler(in field, fieldTime);
        Span<Vector2> outline = stackalloc Vector2[RoundedOutline.MaxPoints];
        var count = RoundedOutline.Build(outline, rect, radius, style);
        Span<Vector2> ring = stackalloc Vector2[MeshGradientMesh.MaxRingPoints];
        var points = MeshGradientMesh.Resample(outline[..count], ring, MeshGradientMesh.PointSpacing);
        var antiAliased = (drawList.Flags & ImDrawListFlags.AntiAliasedFill) != 0;
        MeshGradientMesh.Emit(drawList, rect, ring[..points], in sampler, opacity, antiAliased);
    }

    internal static void GlowUnder(ImDrawListPtr drawList, Rect rect, Corners radius, CornerStyle style, in GlowSpec glow, float scale, double time, Look? look)
    {
        if (!CanDraw(drawList, rect) || !(glow.Intensity > 0f) || (look is not null && look.IncreaseContrast))
        {
            return;
        }

        var color = glow.Color.IsVisible ? glow.Color : look?.Accent ?? Color.Transparent;
        var reach = (glow.Radius > 0f ? glow.Radius : DefaultGlowRadius) * scale;
        if (!color.IsVisible || !(reach > 0f) || !float.IsFinite(reach))
        {
            return;
        }

        var pulse = look is not null && look.ReduceMotion ? 1f : GlowPulse.Factor(glow.PulseHertz, time);
        var edgeAlpha = MathF.Min(glow.Intensity, 1f) * pulse * MathF.Min(color.A, 1f);
        if (Inspector.Recording)
        {
            InspectorRecorder.Paint(InspectorRole.Shadow, color.WithAlpha(edgeAlpha), rect.Inflate(reach));
        }

        GlowRings(drawList, rect, radius, style, color, edgeAlpha, reach);
    }

    private static void GlowRings(ImDrawListPtr drawList, Rect rect, Corners radius, CornerStyle style, Color color, float edgeAlpha, float reach)
    {
        var rings = Math.Max(MinGlowRings, ShadowRings.Count(reach));
        var segments = RoundedOutline.SegmentCount(radius.Max + reach, style == CornerStyle.Circular);
        var perRing = RoundedOutline.FixedPointCount(segments);
        Span<Vector2> points = stackalloc Vector2[perRing];
        var mesh = new AmbientMesh(drawList, AmbientMesh.WhitePixelTexture(drawList), 3 * perRing + 6 * perRing * rings, 1 + perRing * (rings + 1));
        mesh.Vertex(rect.Center, color.WithAlpha(edgeAlpha).ToAbgr());
        for (var ring = 0; ring <= rings; ring++)
        {
            var inflation = reach * ring / rings;
            var ringColor = color.WithAlpha(edgeAlpha * ShadowRings.Falloff(ring / (float)rings)).ToAbgr();
            RoundedOutline.BuildFixed(points, rect.Inflate(inflation), Grow(radius, inflation), style, segments);
            for (var index = 0; index < perRing; index++)
            {
                mesh.Vertex(points[index], ringColor);
            }
        }

        for (var index = 0; index < perRing; index++)
        {
            mesh.Triangle(0, 1 + index, 1 + (index + 1) % perRing);
        }

        for (var ring = 0; ring < rings; ring++)
        {
            var inner = 1 + ring * perRing;
            var outer = inner + perRing;
            for (var index = 0; index < perRing; index++)
            {
                var next = (index + 1) % perRing;
                mesh.Quad(inner + index, inner + next, outer + next, outer + index);
            }
        }

        mesh.Close();
    }
}
