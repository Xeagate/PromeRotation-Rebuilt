using System;

namespace Glasswork.Themes;

/// <summary>
/// The contrast audit of a <see cref="Look"/>: every pair of tokens its components draw one over the other, measured
/// as WCAG 2 contrast ratios after blending each translucent token over what is behind it. Text needs 4.5:1 and
/// tertiary text 3:1; the ink on the accent, the status colours, the focus ring and the switch's on track need 3:1.
/// Pure arithmetic over the tokens: it allocates nothing, so a theme designer can run it every frame.
/// </summary>
public static class LookAudit
{
    /// <summary>The most checks <see cref="Check"/> writes; a span this long always holds them all.</summary>
    public const int MaxChecks = 32;

    /// <summary>The name a check gives the panel material's solid fill as its background.</summary>
    public const string PanelFillName = nameof(Look.PanelMaterial);

    internal const float TextMinimum = 4.5f;
    internal const float LargeTextMinimum = 3f;
    internal const float ControlMinimum = 3f;

    // MaterialMapping.GlassFallbackAlpha in Glasswork.Backend: the opacity a glass panel's solid stand-in keeps.
    private const float GlassFallbackAlpha = 0.85f;

    // Accessible.OpaqueSurfaceAlpha in Glasswork.Backend: the least opacity a surface keeps under reduced transparency.
    private const float OpaqueSurfaceAlpha = 0.95f;

    /// <summary>
    /// Writes the pairs components rely on into <paramref name="results"/>, in this order, as many as fit: Label,
    /// SecondaryLabel and TertiaryLabel on Background, on SecondaryBackground (blended over Background) and on
    /// TertiaryBackground (blended over that); OnAccent on Accent; Link on Background; Destructive, Success, Warning and
    /// Info on Background; FocusRing and ToggleOn on Background; and, when the panel material draws a solid fill (a
    /// solid kind, or any glass kind under <see cref="Look.IncreaseContrast"/>), the three labels on that fill.
    /// </summary>
    /// <param name="look">The Look to audit.</param>
    /// <param name="results">Where the checks go; <see cref="MaxChecks"/> long holds every one.</param>
    /// <returns>How many checks it wrote.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="look"/> is null.</exception>
    public static int Check(Look look, Span<ContrastCheck> results)
    {
        ArgumentNullException.ThrowIfNull(look);
        var writer = new CheckWriter(results);
        var background = look.Background with { A = 1f };
        var card = Over(look.SecondaryBackground, background);
        var input = Over(look.TertiaryBackground, card);
        AddLabels(ref writer, look, nameof(Look.Background), background);
        AddLabels(ref writer, look, nameof(Look.SecondaryBackground), card);
        AddLabels(ref writer, look, nameof(Look.TertiaryBackground), input);
        writer.Add(nameof(Look.OnAccent), look.OnAccent, nameof(Look.Accent), Over(look.Accent, background), ControlMinimum);
        writer.Add(nameof(Look.Link), look.Link, nameof(Look.Background), background, TextMinimum);
        writer.Add(nameof(Look.Destructive), look.Destructive, nameof(Look.Background), background, ControlMinimum);
        writer.Add(nameof(Look.Success), look.Success, nameof(Look.Background), background, ControlMinimum);
        writer.Add(nameof(Look.Warning), look.Warning, nameof(Look.Background), background, ControlMinimum);
        writer.Add(nameof(Look.Info), look.Info, nameof(Look.Background), background, ControlMinimum);
        writer.Add(nameof(Look.FocusRing), look.FocusRing, nameof(Look.Background), background, ControlMinimum);
        writer.Add(nameof(Look.ToggleOn), look.ToggleOn, nameof(Look.Background), background, ControlMinimum);
        if (TryPanelFill(look, out var panel))
        {
            AddLabels(ref writer, look, PanelFillName, Over(panel, background));
        }

        return writer.Count;
    }

    /// <summary><paramref name="top"/> blended over an opaque <paramref name="bottom"/> by its opacity, as a draw list blends it; the result is opaque.</summary>
    internal static Color Over(Color top, Color bottom)
    {
        var amount = Math.Clamp(top.A, 0f, 1f);
        var rest = 1f - amount;
        return new Color(top.R * amount + bottom.R * rest, top.G * amount + bottom.G * rest, top.B * amount + bottom.B * rest);
    }

    /// <summary>The contrast ratio of <paramref name="ink"/> blended over the opaque <paramref name="behind"/>, against <paramref name="behind"/>.</summary>
    internal static float Ratio(Color ink, Color behind) => Color.ContrastRatio(Over(ink, behind), behind);

    /// <summary>
    /// The fill the panel material draws when it draws a solid one, as the backend's solid stand-in computes it: the
    /// card colour (at the glass stand-in's opacity for <see cref="MaterialKind.Glass"/>, the fill for clear glass)
    /// washed by the material's tint and adjusted by the accessibility switches. False when the panel draws glass or nothing.
    /// </summary>
    internal static bool TryPanelFill(Look look, out Color fill)
    {
        var material = look.PanelMaterial;
        var solid = material.Kind == MaterialKind.Solid || (material.IsGlass && look.IncreaseContrast);
        fill = material.Kind switch
        {
            MaterialKind.Solid or MaterialKind.Frosted => look.SecondaryBackground,
            MaterialKind.Glass => look.SecondaryBackground.MultiplyAlpha(GlassFallbackAlpha),
            MaterialKind.ClearGlass => look.Fill,
            _ => Color.Transparent,
        };
        if (!solid || !fill.IsVisible)
        {
            return false;
        }

        if (material.TintAmount > 0f)
        {
            fill = Color.Lerp(fill, material.Tint with { A = fill.A }, Math.Clamp(material.TintAmount, 0f, 1f));
        }

        if (look.IncreaseContrast)
        {
            fill = fill.WithAlpha(1f);
        }
        else if (look.ReduceTransparency)
        {
            fill = fill.WithAlpha(MathF.Max(fill.A, OpaqueSurfaceAlpha));
        }

        return true;
    }

    private static void AddLabels(ref CheckWriter writer, Look look, string background, Color behind)
    {
        writer.Add(nameof(Look.Label), look.Label, background, behind, TextMinimum);
        writer.Add(nameof(Look.SecondaryLabel), look.SecondaryLabel, background, behind, TextMinimum);
        writer.Add(nameof(Look.TertiaryLabel), look.TertiaryLabel, background, behind, LargeTextMinimum);
    }

    private ref struct CheckWriter
    {
        private readonly Span<ContrastCheck> results;

        public CheckWriter(Span<ContrastCheck> results)
        {
            this.results = results;
            Count = 0;
        }

        public int Count { get; private set; }

        public void Add(string foreground, Color ink, string background, Color behind, float required)
        {
            if (Count >= results.Length)
            {
                return;
            }

            results[Count] = new ContrastCheck(foreground, background, Ratio(ink, behind), required);
            Count++;
        }
    }
}
