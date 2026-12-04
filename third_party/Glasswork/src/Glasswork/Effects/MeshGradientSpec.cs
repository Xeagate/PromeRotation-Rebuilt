using System;

namespace Glasswork.Effects;

/// <summary>
/// A mesh gradient: two to six colours, each pinned to a point that drifts on a slow closed path inside the rect, mixed
/// by smooth weights in linear light. <see cref="MeshGradientField"/> evaluates it; the backend paints it as a vertex
/// coloured mesh. Build a spec once and keep it, since it holds an array of colours.
/// </summary>
public struct MeshGradientSpec
{
    /// <summary>The most colours a field mixes; colours past the sixth are ignored, and a single colour fills flat.</summary>
    public const int MaxColors = 6;

    private const float DefaultSpeed = 2f;
    private const float DefaultSoftness = 0.4f;
    private const int DefaultSeed = 7;
    private const float AccentReach = 0.62f;
    private const float InfoReach = 0.5f;
    private const float DarkDepthStep = 0.45f;
    private const float LightDepthStep = 0.08f;

    /// <summary>Two to six colours, in sRGB with straight alpha; empty takes <see cref="FromLook"/>'s when a painter has a Look, and is transparent in the field.</summary>
    public ReadOnlyMemory<Color> Colors;

    /// <summary>The drift in cycles per minute: every point is back where it started after <c>60 / Speed</c> seconds; 0 holds the field still.</summary>
    public float Speed;

    /// <summary>0 to 1: how far each colour reaches before the next one takes over, from nearly crisp regions at 0 to a broad blend at 1.</summary>
    public float Softness;

    /// <summary>Places the colour points and their paths; the same seed draws the same field.</summary>
    public int Seed;

    /// <summary>
    /// The Look's default field: its <c>Accent</c> and <c>Info</c> drawn most of the way out of its <c>Background</c>,
    /// the background itself, and a darker step of the background for depth (a deep one on a dark Look, a slight shade
    /// on a light one), at a medium softness, drifting once every thirty seconds. Allocates the four colours; keep the
    /// result, and build it again when the Look changes.
    /// </summary>
    public static MeshGradientSpec FromLook(Look look)
    {
        ArgumentNullException.ThrowIfNull(look);
        var background = look.Background with { A = 1f };
        var depth = look.IsLight ? background.Darken(LightDepthStep) : background.Darken(DarkDepthStep);
        Color[] colors =
        [
            Color.Lerp(background, look.Accent with { A = 1f }, AccentReach),
            depth,
            Color.Lerp(background, look.Info with { A = 1f }, InfoReach),
            background,
        ];
        return new MeshGradientSpec
        {
            Colors = colors,
            Speed = DefaultSpeed,
            Softness = DefaultSoftness,
            Seed = DefaultSeed,
        };
    }
}
