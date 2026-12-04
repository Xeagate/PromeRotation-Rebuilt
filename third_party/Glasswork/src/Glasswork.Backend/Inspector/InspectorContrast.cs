using System;

namespace Glasswork.Backend;

/// <summary>How a colour's contrast against what is behind it reads: green, amber or red on the inspector's card.</summary>
internal enum ContrastGrade : byte
{
    /// <summary>Meets the minimum for what it is: 4.5:1 for text, 3:1 for anything else.</summary>
    Pass,

    /// <summary>Text between 3:1 and 4.5:1 (enough for large text only), or a shape under 3:1.</summary>
    Caution,

    /// <summary>Text under 3:1.</summary>
    Fail,
}

/// <summary>
/// The colour arithmetic behind the inspector's swatches: what a recorded colour sits on, its contrast ratio against
/// that, and the grade the card shows. Pure, so the thresholds and the layering are tested without a frame.
/// </summary>
internal static class InspectorContrast
{
    /// <summary>The ratio text needs (WCAG 2 level AA for body text).</summary>
    public const float TextMinimum = 4.5f;

    /// <summary>The ratio large text and user interface shapes need (WCAG 2 level AA).</summary>
    public const float ShapeMinimum = 3f;

    /// <summary>The most backdrop layers <see cref="Behind"/> composites under one colour; the frontmost ones are kept.</summary>
    public const int MaxLayers = 16;

    /// <summary>The grade of <paramref name="ratio"/> for text (<paramref name="text"/>) or for a shape.</summary>
    public static ContrastGrade Grade(float ratio, bool text)
    {
        if (ratio >= (text ? TextMinimum : ShapeMinimum))
        {
            return ContrastGrade.Pass;
        }

        return !text || ratio >= ShapeMinimum ? ContrastGrade.Caution : ContrastGrade.Fail;
    }

    /// <summary><paramref name="top"/> blended over an opaque <paramref name="bottom"/> by its opacity, as the draw list blends it; the result is opaque.</summary>
    public static Color Over(Color top, Color bottom)
    {
        var amount = Math.Clamp(top.A, 0f, 1f);
        var rest = 1f - amount;
        return new Color(top.R * amount + bottom.R * rest, top.G * amount + bottom.G * rest, top.B * amount + bottom.B * rest);
    }

    /// <summary>The contrast ratio of <paramref name="color"/>, blended over the opaque <paramref name="behind"/>, against <paramref name="behind"/>.</summary>
    public static float Ratio(Color color, Color behind) => Color.ContrastRatio(Over(color, behind), behind);

    /// <summary>
    /// The opaque colour behind the paint at <paramref name="paintIndex"/>: <paramref name="windowBackground"/> with
    /// every fill of the same window that holds the paint's rect blended over it, the largest first, as the screen
    /// stacks them. A fill exactly as large as the paint counts only when it was painted before it, so a colour never
    /// sits on itself or on what was painted over it.
    /// </summary>
    public static Color Behind(ReadOnlySpan<InspectorPaint> paints, int paintIndex, Color windowBackground)
    {
        ref readonly var paint = ref paints[paintIndex];
        var area = Area(paint.Rect);
        Span<int> layers = stackalloc int[MaxLayers];
        Span<float> areas = stackalloc float[MaxLayers];
        var count = 0;
        for (var index = 0; index < paints.Length; index++)
        {
            ref readonly var candidate = ref paints[index];
            if (index == paintIndex || !candidate.IsBackdrop || candidate.Window != paint.Window || !InspectorBuffer.Holds(candidate.Rect, paint.Rect))
            {
                continue;
            }

            var candidateArea = Area(candidate.Rect);
            if (candidateArea < area || (candidateArea == area && index > paintIndex))
            {
                continue;
            }

            count = InsertLayer(layers, areas, count, index, candidateArea);
        }

        var color = windowBackground with { A = 1f };
        for (var layer = 0; layer < count; layer++)
        {
            color = Over(Color.FromAbgr(paints[layers[layer]].Color), color);
        }

        return color;
    }

    /// <summary>
    /// Writes the indices of the paints <paramref name="owner"/> owns into <paramref name="destination"/>, one per
    /// distinct role and colour in paint order, as many as fit; returns how many it wrote.
    /// </summary>
    public static int Swatches(ReadOnlySpan<InspectorPaint> paints, int owner, Span<int> destination)
    {
        var count = 0;
        for (var index = 0; index < paints.Length && count < destination.Length; index++)
        {
            ref readonly var paint = ref paints[index];
            if (paint.Owner != owner || Listed(paints, destination[..count], in paint))
            {
                continue;
            }

            destination[count] = index;
            count++;
        }

        return count;
    }

    private static bool Listed(ReadOnlySpan<InspectorPaint> paints, ReadOnlySpan<int> listed, in InspectorPaint paint)
    {
        for (var index = 0; index < listed.Length; index++)
        {
            ref readonly var other = ref paints[listed[index]];
            if (other.Role == paint.Role && other.Color == paint.Color)
            {
                return true;
            }
        }

        return false;
    }

    // Layers stay sorted back to front: larger areas first, and among equal areas the earlier paint first. A full list
    // drops its backmost layer, since the frontmost ones decide what the colour sits on.
    private static int InsertLayer(Span<int> layers, Span<float> areas, int count, int index, float area)
    {
        if (count == layers.Length)
        {
            if (area >= areas[0])
            {
                return count;
            }

            layers[1..].CopyTo(layers);
            areas[1..].CopyTo(areas);
            count--;
        }

        var position = count;
        while (position > 0 && (areas[position - 1] < area || (areas[position - 1] == area && layers[position - 1] > index)))
        {
            layers[position] = layers[position - 1];
            areas[position] = areas[position - 1];
            position--;
        }

        layers[position] = index;
        areas[position] = area;
        return count + 1;
    }

    private static float Area(Rect rect) => MathF.Max(0f, rect.Width) * MathF.Max(0f, rect.Height);
}
