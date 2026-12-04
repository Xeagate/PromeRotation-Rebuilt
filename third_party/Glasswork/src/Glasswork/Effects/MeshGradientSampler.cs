using System;
using System.Numerics;
using System.Runtime.CompilerServices;

namespace Glasswork.Effects;

/// <summary>
/// A mesh gradient frozen at one moment: the colour points placed and the colours linearised once, so a painter that
/// colours many vertices pays for that once. <see cref="Evaluate"/> returns exactly what
/// <see cref="MeshGradientField.Evaluate"/> returns for the same spec and time. Allocates nothing.
/// </summary>
public readonly struct MeshGradientSampler
{
    private const float MinWidth = 0.05f;
    private const float MaxWidth = 0.6f;

    private readonly PointBuffer points;
    private readonly ColorBuffer colors;
    private readonly int count;
    private readonly float inverseSpread;

    /// <summary>Places the points of <paramref name="spec"/> at <paramref name="time"/> seconds and linearises its colours.</summary>
    public MeshGradientSampler(in MeshGradientSpec spec, double time)
    {
        var source = spec.Colors.Span;
        count = Math.Min(source.Length, MeshGradientSpec.MaxColors);
        var width = MinWidth + (MaxWidth - MinWidth) * MeshGradientPaths.Clamp01(spec.Softness);
        inverseSpread = 1f / (2f * width * width);
        var placement = MeshGradientPaths.Place(in spec, time);
        for (var index = 0; index < count; index++)
        {
            points[index] = MeshGradientPaths.Point(in spec, in placement, index);
            colors[index] = MeshGradientColor.Premultiplied(source[index]);
        }
    }

    /// <summary>How many colours the field mixes: the spec's, at most <see cref="MeshGradientSpec.MaxColors"/>.</summary>
    public int Count => count;

    /// <summary>Where colour <paramref name="index"/> sits at this moment, 0 to 1 across and down the rect.</summary>
    public Vector2 Point(int index)
    {
        if ((uint)index >= (uint)count)
        {
            throw new ArgumentOutOfRangeException(nameof(index), index, "The index must name one of the sampler's colours.");
        }

        return points[index];
    }

    /// <summary>
    /// The field's colour at <paramref name="position"/> (0 to 1 across and down the rect): every colour weighted by a
    /// Gaussian of its distance, the weights normalised, mixed with premultiplied alpha in linear light and returned in
    /// sRGB. Each channel stays between the smallest and largest of the inputs. No colours give transparent.
    /// </summary>
    public Color Evaluate(Vector2 position)
    {
        if (count == 0)
        {
            return Color.Transparent;
        }

        var nearest = float.MaxValue;
        for (var index = 0; index < count; index++)
        {
            nearest = MathF.Min(nearest, Vector2.DistanceSquared(position, points[index]));
        }

        var weightSum = 0f;
        var mixed = Vector4.Zero;
        for (var index = 0; index < count; index++)
        {
            var weight = MathF.Exp((nearest - Vector2.DistanceSquared(position, points[index])) * inverseSpread);
            weightSum += weight;
            mixed += colors[index] * weight;
        }

        return MeshGradientColor.ToColor(mixed / weightSum);
    }

    [InlineArray(MeshGradientSpec.MaxColors)]
    private struct PointBuffer
    {
        private Vector2 element;
    }

    [InlineArray(MeshGradientSpec.MaxColors)]
    private struct ColorBuffer
    {
        private Vector4 element;
    }
}
