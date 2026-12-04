using System;
using System.Numerics;

namespace Glasswork.Effects;

/// <summary>
/// The pure mesh gradient field: where each colour point sits at a moment, and the colour the field has at any point of
/// the rect, both in coordinates from 0 to 1 across and down. Points start on a ring around the centre, spread evenly
/// and turned by the seed, and drift on closed Lissajous paths whose period is <c>60 / Speed</c> seconds. Colours mix
/// by normalised Gaussian weights in linear light; <see cref="MeshGradientSpec.Softness"/> sets the Gaussian's width.
/// For many evaluations at one moment, prepare a <see cref="MeshGradientSampler"/> once instead.
/// </summary>
public static class MeshGradientField
{
    /// <summary>Where colour <paramref name="index"/> of <paramref name="spec"/> sits at <paramref name="time"/> seconds, 0 to 1 in the rect.</summary>
    public static Vector2 Point(in MeshGradientSpec spec, int index, double time)
    {
        var count = Math.Min(spec.Colors.Length, MeshGradientSpec.MaxColors);
        if ((uint)index >= (uint)count)
        {
            throw new ArgumentOutOfRangeException(nameof(index), index, "The index must name one of the spec's first six colours.");
        }

        var placement = MeshGradientPaths.Place(in spec, time);
        return MeshGradientPaths.Point(in spec, in placement, index);
    }

    /// <summary>The field's colour at <paramref name="position"/> (0 to 1 in the rect) at <paramref name="time"/> seconds, mixed in linear light and returned in sRGB; transparent when the spec has no colours.</summary>
    public static Color Evaluate(in MeshGradientSpec spec, Vector2 position, double time) =>
        new MeshGradientSampler(in spec, time).Evaluate(position);
}
