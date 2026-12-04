using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Glasswork.Backend.Effects;
using Glasswork.Effects;

namespace Glasswork.Backend;

public static partial class Paint
{
    private const int WireSegments = 24;
    private const float WireThickness = 1f;
    private const float BulbHang = 3f;
    private const float DefaultSag = 16f;
    private const float DefaultSway = 3f;
    private const float DefaultBulbSize = 5.5f;
    private const float DefaultGlow = 13f;
    private const float AdditiveHalo = 0.55f;
    private const float AlphaHalo = 0.38f;
    private const float AlphaHaloLift = 0.3f;
    private const float AuroraColumnPixels = 6f;
    private const int AuroraMinimumColumns = 8;
    private const int AuroraMaximumColumns = 256;
    private const int AuroraRows = 5;
    private const float AlphaAurora = 0.75f;
    private const float FlashAdditive = 0.6f;
    private const float FlashAlpha = 0.3f;
    private const float RocketSize = 10f;
    private const float GlintPeriodSeconds = 4.5f;
    private const float GlintBandLines = 1.2f;
    private const float GlintBandShare = 0.12f;
    private const int GlintSparkles = 4;
    private const float GlintSparkleSize = 0.42f;

    private static readonly Color[] DefaultBulbs =
    [
        Color.FromHex(0xFF6054), Color.FromHex(0xFFCE6E), Color.FromHex(0x78DC8C), Color.FromHex(0x78AAFF), Color.FromHex(0xFFECC8),
    ];

    private static readonly Color[] DefaultAurora = [Color.FromHex(0x4DF2C0), Color.FromHex(0x3FB8E0), Color.FromHex(0x7A5CFF)];
    private static readonly Color DefaultWire = new(0.08f, 0.12f, 0.09f, 0.85f);
    private static readonly Color RocketColor = Color.FromHex(0xFFE6B4);

    /// <summary>
    /// Starts additive light in <paramref name="drawList"/> through <paramref name="glass"/>
    /// (<see cref="GlassLayer.BeginAdditive"/>) for a using block; the scope's <see cref="AdditiveScope.IsAdditive"/>
    /// says whether it took, and is false without a layer, so a painter can pick its colours for the path it is on.
    /// </summary>
    public static AdditiveScope BeginAdditive(ImDrawListPtr drawList, GlassLayer? glass) =>
        new(drawList, glass, glass is not null && glass.BeginAdditive(drawList));

    /// <summary>
    /// Draws a strand of lights from <paramref name="start"/> to <paramref name="end"/> (screen pixels): the wire as a
    /// parabola sagging by the spec's sag and pushed sideways by <paramref name="lean"/> (-1 to 1, the wind's
    /// <see cref="WindField.Sway"/>) times its sway, each bulb hanging from it as a small lamp in its colour, brighter as
    /// its mode's brightness at <paramref name="time"/> rises, with a glow around it. With
    /// <see cref="LightBlend.Additive"/> and a layer that records it, the glows add light; otherwise they take lighter,
    /// fainter colours under plain blending. Lengths are logical units at <paramref name="scale"/>.
    /// </summary>
    public static void LightString(ImDrawListPtr drawList, Vector2 start, Vector2 end, in LightStringSpec spec, float lean, double time, float scale, GlassLayer? glass, LightBlend blend = LightBlend.Additive)
    {
        if (drawList.IsNull)
        {
            return;
        }

        var unit = scale > 0f ? scale : 1f;
        var sag = (spec.Sag > 0f ? spec.Sag : DefaultSag) * unit;
        var swing = Math.Clamp(lean, -1f, 1f) * (spec.Sway > 0f ? spec.Sway : DefaultSway) * unit;
        var wire = spec.Wire.A > 0f ? spec.Wire : DefaultWire;
        Span<Vector2> points = stackalloc Vector2[WireSegments + 1];
        for (var point = 0; point <= WireSegments; point++)
        {
            points[point] = Glasswork.Effects.LightString.Point(start, end, sag, swing, point / (float)WireSegments);
        }

        drawList.AddPolyline(ref points[0], points.Length, wire.ToAbgr(), ImDrawFlags.None, WireThickness * unit);
        var bulbs = Math.Clamp(spec.Bulbs > 0 ? spec.Bulbs : Glasswork.Effects.LightString.DefaultBulbs, 1, Glasswork.Effects.LightString.MaxBulbs);
        var colors = spec.Colors.IsEmpty ? DefaultBulbs : spec.Colors.Span;
        var bulbSize = (spec.BulbSize > 0f ? spec.BulbSize : DefaultBulbSize) * unit;
        var speed = spec.Speed > 0f ? spec.Speed : 1f;
        Span<float> brightness = stackalloc float[bulbs];
        Span<Vector2> centers = stackalloc Vector2[bulbs];
        for (var bulb = 0; bulb < bulbs; bulb++)
        {
            brightness[bulb] = Glasswork.Effects.LightString.Brightness(spec.Mode, bulb, time, speed);
            centers[bulb] = Glasswork.Effects.LightString.Point(start, end, sag, swing, Glasswork.Effects.LightString.BulbAlong(bulb, bulbs)) + new Vector2(0f, BulbHang * unit);
        }

        var bodies = new AmbientMesh(drawList, AmbientMesh.WhitePixelTexture(drawList), bulbs * WinterMesh.EllipseIndices * 2, bulbs * WinterMesh.EllipseVertices * 2);
        var written = 0;
        for (var bulb = 0; bulb < bulbs; bulb++)
        {
            var color = colors[bulb % colors.Length];
            var socket = centers[bulb] - new Vector2(0f, bulbSize * 0.45f);
            WinterMesh.Ellipse(ref bodies, ref written, socket, new Vector2(bulbSize * 0.18f, bulbSize * 0.14f), wire.ToAbgr());
            WinterMesh.Ellipse(ref bodies, ref written, centers[bulb], new Vector2(bulbSize * 0.34f, bulbSize * 0.5f), color.WithAlpha(0.75f + 0.25f * brightness[bulb]).ToAbgr());
        }

        bodies.Close();
        if (spec.Glow < 0f)
        {
            return;
        }

        var glow = (spec.Glow > 0f ? spec.Glow : DefaultGlow) * unit;
        using var additive = blend == LightBlend.Additive ? BeginAdditive(drawList, glass) : default;
        Halos(drawList, centers, brightness, colors, glow, glass, additive.IsAdditive);
    }

    /// <summary>
    /// Draws aurora curtains over <paramref name="rect"/>: each curtain a strip of columns about six pixels apart, clear
    /// at its top, rising through the spec's colours from its folded lower edge, brightest along that edge with fine rays
    /// that shimmer, and fading out just under it, the curtains behind first. Additive where the layer records it, and
    /// three quarters as bright under plain blending. The folds and rays move on <paramref name="time"/>; hold it to
    /// hold them.
    /// </summary>
    public static void Aurora(ImDrawListPtr drawList, Rect rect, in AuroraSpec spec, double time, GlassLayer? glass, LightBlend blend = LightBlend.Additive)
    {
        if (drawList.IsNull || rect.IsEmpty || !(spec.Intensity > 0f))
        {
            return;
        }

        var curtains = AuroraField.Curtains(in spec);
        var columns = Math.Clamp((int)(rect.Width / AuroraColumnPixels) + 1, AuroraMinimumColumns, AuroraMaximumColumns);
        var colors = spec.Colors.IsEmpty ? DefaultAurora : spec.Colors.Span;
        var low = colors[0];
        var middle = colors[Math.Min(1, colors.Length - 1)];
        var high = colors[Math.Min(2, colors.Length - 1)];
        var height = AuroraField.Height(in spec) * rect.Height;
        using var additive = blend == LightBlend.Additive ? BeginAdditive(drawList, glass) : default;
        var strength = MathF.Min(spec.Intensity, 1f) * (additive.IsAdditive ? 1f : AlphaAurora);
        var mesh = new AmbientMesh(drawList, AmbientMesh.WhitePixelTexture(drawList), curtains * (columns - 1) * (AuroraRows - 1) * 6, curtains * columns * AuroraRows);
        var written = 0;
        for (var curtain = curtains - 1; curtain >= 0; curtain--)
        {
            var first = written;
            for (var column = 0; column < columns; column++)
            {
                var across = column / (float)(columns - 1);
                var x = rect.Min.X + across * rect.Width;
                var edge = rect.Min.Y + AuroraField.Edge(in spec, curtain, across, time) * rect.Height;
                var light = AuroraField.Brightness(in spec, curtain, across, time) * strength;
                mesh.Vertex(new Vector2(x, edge - height), high.WithAlpha(0f).ToAbgr());
                mesh.Vertex(new Vector2(x, edge - height * 0.62f), WinterMesh.Packed(high, light * 0.35f));
                mesh.Vertex(new Vector2(x, edge - height * 0.28f), WinterMesh.Packed(middle, light * 0.6f));
                mesh.Vertex(new Vector2(x, edge), WinterMesh.Packed(low, light));
                mesh.Vertex(new Vector2(x, edge + height * 0.07f), low.WithAlpha(0f).ToAbgr());
                written += AuroraRows;
            }

            for (var column = 0; column < columns - 1; column++)
            {
                var left = first + column * AuroraRows;
                var right = left + AuroraRows;
                for (var row = 0; row < AuroraRows - 1; row++)
                {
                    mesh.Quad(left + row, right + row, right + row + 1, left + row + 1);
                }
            }
        }

        mesh.Close();
    }

    /// <summary>
    /// Draws a fireworks show with its top left at <paramref name="origin"/>: a flash where each shell opened, the
    /// stars, and every rocket in flight as a short warm streak. Additive where the layer records it (the flashes
    /// fainter under plain blending). <paramref name="frameIndex"/> is the host's frame count, which rolls the
    /// <see cref="ParticleBudget"/> the stars draw against.
    /// </summary>
    public static void Fireworks(ImDrawListPtr drawList, Fireworks show, Vector2 origin, GlassLayer? glass, int frameIndex, LightBlend blend = LightBlend.Additive, float opacity = 1f)
    {
        ArgumentNullException.ThrowIfNull(show);
        if (drawList.IsNull || !(opacity > 0f) || (show.Stars.Count == 0 && show.RocketCount == 0 && show.FlashCount == 0))
        {
            return;
        }

        using var additive = blend == LightBlend.Additive ? BeginAdditive(drawList, glass) : default;
        Flashes(drawList, show, origin, glass, (additive.IsAdditive ? FlashAdditive : FlashAlpha) * MathF.Min(opacity, 1f));
        ParticlePaint.Draw(drawList, show.Stars, origin, opacity, frameIndex);
        Rockets(drawList, show, origin, opacity);
    }

    /// <summary>
    /// Draws <paramref name="text"/> at <paramref name="position"/> with a glint: in frost, pale ice ink on a dark Look
    /// and a deep ice blue on a light one; in gold, ink graded from a deep gold at its foot to a pale gold at its top.
    /// While <paramref name="moving"/>, a bright band leaning like a forward slash crosses it every four and a half
    /// seconds of <paramref name="time"/> and four star glints twinkle over it; still, it is the ink alone. Text breaks
    /// at newlines and nothing wraps, as <see cref="TextPaint.Draw"/> draws it.
    /// </summary>
    public static void GlintText(ImDrawListPtr drawList, Vector2 position, ReadOnlySpan<char> text, TextStyle style, GlintStyle glint, Look look, float scale, double time, bool moving = true)
    {
        ArgumentNullException.ThrowIfNull(look);
        if (drawList.IsNull || text.IsEmpty)
        {
            return;
        }

        var size = TextPaint.Measure(text, style, look, scale);
        var area = Rect.FromSize(position, size);
        var (foot, top, shine) = GlintInks(glint, look);
        var firstVertex = drawList.VtxBuffer.Size;
        TextPaint.Draw(drawList, position, text, style, foot, look, scale);
        var lineHeight = TextPaint.LineHeight(style, look, scale);
        var bandWidth = MathF.Max(lineHeight * GlintBandLines, area.Width * GlintBandShare);
        var span = area.Width + area.Height * ShimmerBand.Lean;
        var band = new ShimmerBand(area.Min, ShimmerMath.BandCenter(time, span, bandWidth, GlintPeriodSeconds), bandWidth);
        ref var vertices = ref drawList.VtxBuffer;
        for (var index = firstVertex; index < vertices.Size; index++)
        {
            ref var vertex = ref vertices.Ref(index);
            var height = area.Height > 0f ? Math.Clamp((vertex.Pos.Y - area.Min.Y) / area.Height, 0f, 1f) : 0f;
            var ink = Color.Lerp(top, foot, height);
            if (moving)
            {
                ink = Color.Lerp(ink, shine, band.Intensity(vertex.Pos));
            }

            var alpha = vertex.Col >> 24;
            vertex.Col = (ink.ToAbgr() & WinterMesh.RgbMask) | (alpha << 24);
        }

        if (moving)
        {
            Sparkles(drawList, area, lineHeight, shine, time);
        }
    }

    private static (Color Foot, Color Top, Color Shine) GlintInks(GlintStyle glint, Look look)
    {
        if (glint == GlintStyle.Gold)
        {
            return look.IsLight
                ? (Color.FromHex(0x7A5414), Color.FromHex(0xC9962E), Color.FromHex(0xE8C25A))
                : (Color.FromHex(0xB8862B), Color.FromHex(0xF5DB8A), Color.FromHex(0xFFF4D0));
        }

        return look.IsLight
            ? (Color.FromHex(0x2D5C88), Color.FromHex(0x3F78AA), Color.FromHex(0x8FC4F0))
            : (Color.FromHex(0xBFD6EE), Color.FromHex(0xE4EFFA), Color.White);
    }

    private static void Sparkles(ImDrawListPtr drawList, Rect area, float lineHeight, Color shine, double time)
    {
        var whitePixel = ImGui.GetFontTexUvWhitePixel();
        drawList.PushTextureID(AmbientMesh.WhitePixelTexture(drawList));
        drawList.PrimReserve(GlintSparkles * ParticleGeometry.StarIndices, GlintSparkles * ParticleGeometry.StarVertices);
        var mesh = new ParticleMesh(drawList, whitePixel);
        var clock = (float)(time % 3600.0);
        for (var sparkle = 0; sparkle < GlintSparkles; sparkle++)
        {
            var at = new Vector2(area.Min.X + (0.12f + 0.76f * Hash(sparkle * 3.7f)) * area.Width, area.Min.Y + (0.2f + 0.6f * Hash(sparkle * 5.3f + 7f)) * area.Height);
            var alpha = MathF.Max(0f, MathF.Sin(clock * 2.5f + sparkle * 1.7f));
            if (alpha > MinVisibleAlpha)
            {
                ParticleGeometry.Star(ref mesh, at, lineHeight * GlintSparkleSize, 0f, shine.WithAlpha(alpha).ToAbgr());
            }
        }

        mesh.Commit(drawList);
        drawList.PrimUnreserve(GlintSparkles * ParticleGeometry.StarIndices - mesh.IndicesWritten, GlintSparkles * ParticleGeometry.StarVertices - mesh.VerticesWritten);
        drawList.PopTextureID();
    }

    private static void Halos(ImDrawListPtr drawList, ReadOnlySpan<Vector2> centers, ReadOnlySpan<float> brightness, ReadOnlySpan<Color> colors, float glow, GlassLayer? glass, bool additive)
    {
        var atlas = glass?.WinterAtlas ?? 0;
        var count = centers.Length;
        var mesh = atlas != 0
            ? new AmbientMesh(drawList, WinterMesh.Texture(atlas), count * WinterMesh.SpriteIndices, count * WinterMesh.SpriteVertices)
            : new AmbientMesh(drawList, AmbientMesh.WhitePixelTexture(drawList), count * WinterMesh.SoftDotIndices, count * WinterMesh.SoftDotVertices);
        var uv = SnowAtlas.Uv(SnowAtlas.Glow);
        var written = 0;
        for (var bulb = 0; bulb < count; bulb++)
        {
            var color = colors[bulb % colors.Length];
            var shade = additive ? color.WithAlpha(AdditiveHalo * brightness[bulb]) : color.Lighten(AlphaHaloLift).WithAlpha(AlphaHalo * brightness[bulb]);
            var radius = glow * (0.7f + 0.3f * brightness[bulb]);
            if (atlas != 0)
            {
                WinterMesh.Sprite(ref mesh, ref written, centers[bulb], radius * 2f, 0f, uv, shade.ToAbgr());
            }
            else
            {
                WinterMesh.SoftDot(ref mesh, ref written, centers[bulb], radius, shade.ToAbgr());
            }
        }

        mesh.Close();
    }

    private static void Flashes(ImDrawListPtr drawList, Fireworks show, Vector2 origin, GlassLayer? glass, float strength)
    {
        var count = show.FlashCount;
        if (count == 0)
        {
            return;
        }

        var atlas = glass?.WinterAtlas ?? 0;
        var mesh = atlas != 0
            ? new AmbientMesh(drawList, WinterMesh.Texture(atlas), count * WinterMesh.SpriteIndices, count * WinterMesh.SpriteVertices)
            : new AmbientMesh(drawList, AmbientMesh.WhitePixelTexture(drawList), count * WinterMesh.SoftDotIndices, count * WinterMesh.SoftDotVertices);
        var uv = SnowAtlas.Uv(SnowAtlas.Glow);
        var positions = show.FlashPositions;
        var sizes = show.FlashSizes;
        var alphas = show.FlashAlphas;
        var colors = show.FlashColors;
        var written = 0;
        for (var flash = 0; flash < count; flash++)
        {
            var color = WinterMesh.Packed(colors[flash].Lighten(0.4f), alphas[flash] * strength);
            if (atlas != 0)
            {
                WinterMesh.Sprite(ref mesh, ref written, origin + positions[flash], sizes[flash], 0f, uv, color);
            }
            else
            {
                WinterMesh.SoftDot(ref mesh, ref written, origin + positions[flash], sizes[flash] * 0.5f, color);
            }
        }

        mesh.Close();
    }

    private static void Rockets(ImDrawListPtr drawList, Fireworks show, Vector2 origin, float opacity)
    {
        var count = show.RocketCount;
        if (count == 0)
        {
            return;
        }

        var whitePixel = ImGui.GetFontTexUvWhitePixel();
        drawList.PushTextureID(AmbientMesh.WhitePixelTexture(drawList));
        drawList.PrimReserve(count * ParticleGeometry.StreakIndices, count * ParticleGeometry.StreakVertices);
        var mesh = new ParticleMesh(drawList, whitePixel);
        var positions = show.RocketPositions;
        var velocities = show.RocketVelocities;
        var color = RocketColor.WithAlpha(MathF.Min(opacity, 1f)).ToAbgr();
        for (var rocket = 0; rocket < count; rocket++)
        {
            ParticleGeometry.Streak(ref mesh, origin + positions[rocket], velocities[rocket], RocketSize, color);
        }

        mesh.Commit(drawList);
        drawList.PrimUnreserve(count * ParticleGeometry.StreakIndices - mesh.IndicesWritten, count * ParticleGeometry.StreakVertices - mesh.VerticesWritten);
        drawList.PopTextureID();
    }
}
