using System;

namespace Glasswork.Backend;

/// <summary>
/// The one place widgets ask for a token adjusted by the Look's accessibility switches. Without a switch on, every
/// function returns the Look's token unchanged, so a Look that sets none draws exactly as its tokens say. Under
/// <see cref="Look.IncreaseContrast"/> fills and surfaces turn opaque, separators strengthen and every filled control
/// gains a border; under <see cref="Look.ReduceTransparency"/> surfaces lose their translucency. Springs go through
/// <c>Gw.Drive</c>, which snaps under <see cref="Look.ReduceMotion"/>, and materials through <see cref="Paint.Material"/>.
/// </summary>
public static class Accessible
{
    /// <summary>The least opacity a separator keeps under increased contrast.</summary>
    public const float ContrastSeparatorAlpha = 0.8f;

    /// <summary>The thickness, in logical units, of the border filled controls gain under increased contrast.</summary>
    public const float ContrastBorderThickness = 1f;

    /// <summary>The least opacity a surface keeps under reduced transparency.</summary>
    public const float OpaqueSurfaceAlpha = 0.95f;

    /// <summary>The Look's control fill, opaque under increased contrast.</summary>
    public static Color Fill(Look look)
    {
        ArgumentNullException.ThrowIfNull(look);
        return look.IncreaseContrast ? look.Fill.WithAlpha(1f) : look.Fill;
    }

    /// <summary>The Look's quieter fill, opaque under increased contrast.</summary>
    public static Color SecondaryFill(Look look)
    {
        ArgumentNullException.ThrowIfNull(look);
        return look.IncreaseContrast ? look.SecondaryFill.WithAlpha(1f) : look.SecondaryFill;
    }

    /// <summary>The Look's separator, with its opacity raised to at least <see cref="ContrastSeparatorAlpha"/> under increased contrast.</summary>
    public static Color Separator(Look look)
    {
        ArgumentNullException.ThrowIfNull(look);
        return look.IncreaseContrast ? look.Separator.WithAlpha(MathF.Max(look.Separator.A, ContrastSeparatorAlpha)) : look.Separator;
    }

    /// <summary>The border every filled control gains under increased contrast: the separator at full opacity; transparent otherwise.</summary>
    public static Color Border(Look look)
    {
        ArgumentNullException.ThrowIfNull(look);
        return look.IncreaseContrast ? look.Separator.WithAlpha(1f) : Color.Transparent;
    }

    /// <summary>The thickness of that border in logical units: <see cref="ContrastBorderThickness"/> under increased contrast, zero otherwise.</summary>
    public static float BorderThickness(Look look)
    {
        ArgumentNullException.ThrowIfNull(look);
        return look.IncreaseContrast ? ContrastBorderThickness : 0f;
    }

    /// <summary>
    /// A background colour adjusted by the switches: opaque under increased contrast, its opacity floored at
    /// <see cref="OpaqueSurfaceAlpha"/> under reduced transparency, and unchanged otherwise.
    /// </summary>
    public static Color Surface(Look look, Color surface)
    {
        ArgumentNullException.ThrowIfNull(look);
        if (look.IncreaseContrast)
        {
            return surface.WithAlpha(1f);
        }

        return look.ReduceTransparency ? surface.WithAlpha(MathF.Max(surface.A, OpaqueSurfaceAlpha)) : surface;
    }
}
