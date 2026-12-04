using System;
using System.Diagnostics.CodeAnalysis;
using Glasswork.Themes;

namespace Glasswork;

public sealed partial class Look
{
    private const float ImportedLabelContrast = 7f;
    private const float ImportedSecondaryContrast = 4.5f;
    private const float ImportedTertiaryContrast = 3f;
    private const float VisibleChildAlpha = 0.05f;

    /// <summary>
    /// A Look made from a Base16 or Base24 colour scheme (the YAML of the tinted-theming collection, or the original
    /// format with bare hex), on the Neutral shapes, sizes and motion of the scheme's appearance (its <c>variant</c>, or
    /// the lightness of <c>base00</c>): <c>base00</c> behind, <c>base01</c> cards and <c>base02</c> inputs and fills,
    /// <c>base05</c> text, <c>base04</c> secondary and <c>base03</c> tertiary text, <c>base0D</c> the accent through
    /// <see cref="WithAccent"/>, and <c>base08</c>, <c>base0A</c>, <c>base0B</c> and <c>base0C</c> the destructive,
    /// warning, success and info colours through <see cref="WithStatusColors"/>. The text is nudged in lightness until
    /// it holds 7:1, 4.5:1 and 3:1 on the background, the cards and the inputs, so a low contrast scheme still reads.
    /// The Look is named after the scheme. Loading allocates; call it once, not per frame.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="scheme"/> is null.</exception>
    /// <exception cref="FormatException">A colour of base00 to base0F is missing or is not six hex digits; the message names it.</exception>
    public static Look FromBase16(string scheme)
    {
        ArgumentNullException.ThrowIfNull(scheme);
        var read = Base16Reader.Read(scheme);
        var colors = read.Colors;
        var look = read.IsLight ? NeutralLight() : NeutralDark();
        look.Name = read.Name;
        look.Background = colors[0x0];
        look.SecondaryBackground = colors[0x1];
        look.TertiaryBackground = colors[0x2];
        look.Fill = colors[0x2].WithAlpha(0.7f);
        look.SecondaryFill = colors[0x2].WithAlpha(0.35f);
        look.Separator = colors[0x3].WithAlpha(0.6f);
        look.ToggleOff = colors[0x2];
        var darkest = colors[0x0].RelativeLuminance < colors[0x7].RelativeLuminance ? colors[0x0] : colors[0x7];
        var lightest = darkest == colors[0x0] ? colors[0x7] : colors[0x0];
        look.InkOverLight = darkest;
        look.InkOverDark = lightest;
        look.ReadableText(colors[0x5], colors[0x4], colors[0x3]);
        look.ApplyStatusColors(colors[0xB], colors[0xA], colors[0x8], colors[0xC]);
        return look.WithAccent(colors[0xD]);
    }

    /// <summary>Reads a Base16 or Base24 scheme as <see cref="FromBase16"/> does, reporting a failure instead of throwing.</summary>
    /// <exception cref="ArgumentNullException"><paramref name="scheme"/> is null.</exception>
    public static bool TryFromBase16(string scheme, [NotNullWhen(true)] out Look? look, [NotNullWhen(false)] out string? error)
    {
        ArgumentNullException.ThrowIfNull(scheme);
        try
        {
            look = FromBase16(scheme);
            error = null;
            return true;
        }
        catch (FormatException exception)
        {
            look = null;
            error = exception.Message;
            return false;
        }
    }

    /// <summary>
    /// A Look made from a Dalamud style string, the <c>DS1</c> text Dalamud's style editor copies, on the Neutral sizes
    /// and motion of the style's appearance (the lightness of its window background): <c>WindowBg</c> behind, the child
    /// window background (or the popup's, where children are clear) for cards, <c>FrameBg</c> over it for inputs,
    /// <c>Text</c> and <c>TextDisabled</c> for the text (the secondary text halfway between, each nudged to 7:1, 4.5:1 and
    /// 3:1), <c>Separator</c>, and <c>Border</c> as the panel frame when the style draws window borders. The accent is the
    /// most vivid of the style's check mark, slider grab, active button, header, title and tab colours
    /// (<see cref="AccentPalette.TryMostVivid"/>) through <see cref="WithAccent"/>; a style of greys keeps the Neutral
    /// accent. The corners are circular at the style's grab, frame and window roundings, and buttons take the frame's.
    /// The Look is named after the style. Loading allocates; call it once, not per frame.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="style"/> is null.</exception>
    /// <exception cref="FormatException">The text does not start with <c>DS1</c>, or its data is not base64 encoded gzip of a style.</exception>
    public static Look FromDalamudStyle(string style)
    {
        ArgumentNullException.ThrowIfNull(style);
        var read = DalamudStyleReader.Read(style);
        var neutral = NeutralDark();
        var background = read.ColorOr("WindowBg", neutral.Background).WithAlpha(1f);
        var light = background.RelativeLuminance > 0.5f;
        var look = light ? NeutralLight() : NeutralDark();
        look.Name = read.Name;
        look.Background = background;
        var child = read.ColorOr("ChildBg", Color.Transparent);
        var card = child.A > VisibleChildAlpha ? child : read.ColorOr("PopupBg", look.SecondaryBackground);
        look.SecondaryBackground = Color.Lerp(background, card.WithAlpha(1f), card.A);
        var frame = read.ColorOr("FrameBg", look.TertiaryBackground);
        look.TertiaryBackground = Color.Lerp(look.SecondaryBackground, frame.WithAlpha(1f), frame.A);
        look.Separator = read.ColorOr("Separator", look.Separator);
        look.PanelBorder = read.WindowBorderSize > 0f ? read.ColorOr("Border", look.PanelBorder) : Color.Transparent;
        var text = read.ColorOr("Text", look.Label);
        var disabled = read.ColorOr("TextDisabled", look.TertiaryLabel);
        look.ReadableText(text, Color.Lerp(text, disabled, 0.5f), disabled);
        look.CornerStyle = CornerStyle.Circular;
        look.RadiusSmall = read.GrabRounding;
        look.RadiusMedium = read.FrameRounding;
        look.RadiusLarge = MathF.Max(read.ChildRounding, read.FrameRounding);
        look.RadiusExtraLarge = MathF.Max(read.WindowRounding, MathF.Max(read.PopupRounding, look.RadiusLarge));
        look.ControlRadius = read.FrameRounding;
        Span<Color> candidates = stackalloc Color[DalamudStyleReader.AccentColorNames.Length];
        for (var index = 0; index < candidates.Length; index++)
        {
            candidates[index] = read.ColorOr(DalamudStyleReader.AccentColorNames[index], Color.Transparent);
        }

        return AccentPalette.TryMostVivid(candidates, out var accent) ? look.WithAccent(accent) : look;
    }

    /// <summary>Reads a Dalamud style string as <see cref="FromDalamudStyle"/> does, reporting a failure instead of throwing.</summary>
    /// <exception cref="ArgumentNullException"><paramref name="style"/> is null.</exception>
    public static bool TryFromDalamudStyle(string style, [NotNullWhen(true)] out Look? look, [NotNullWhen(false)] out string? error)
    {
        ArgumentNullException.ThrowIfNull(style);
        try
        {
            look = FromDalamudStyle(style);
            error = null;
            return true;
        }
        catch (FormatException exception)
        {
            look = null;
            error = exception.Message;
            return false;
        }
    }

    private void ReadableText(Color label, Color secondary, Color tertiary)
    {
        var background = Background.WithAlpha(1f);
        var card = Color.Lerp(background, SecondaryBackground.WithAlpha(1f), SecondaryBackground.A);
        var input = Color.Lerp(card, TertiaryBackground.WithAlpha(1f), TertiaryBackground.A);
        Label = Readable(label, ImportedLabelContrast, background, card, input);
        SecondaryLabel = Readable(secondary, ImportedSecondaryContrast, background, card, input);
        TertiaryLabel = Readable(tertiary, ImportedTertiaryContrast, background, card, input);
    }

    private static Color Readable(Color color, float target, Color background, Color card, Color input) =>
        AccentNudge.Readable(AccentNudge.Readable(color.WithAlpha(1f), 1f, target, background, card), 1f, target, background, input);
}
