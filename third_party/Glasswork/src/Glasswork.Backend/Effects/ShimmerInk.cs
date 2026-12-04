namespace Glasswork.Backend.Effects;

internal static class ShimmerInk
{
    // Tuned by eye on the six shipped Looks: the band reads on SecondaryFill without turning into a stripe.
    private const float DarkHighlightAlpha = 0.11f;
    private const float LightHighlightAlpha = 0.06f;

    // How far shimmering text's highlight leans from the Label: toward white over dark, toward the accent over light.
    private const float DarkTextLift = 0.6f;
    private const float LightTextLift = 0.65f;

    public static Color Base(Look look) => Accessible.SecondaryFill(look);

    public static Color Highlight(Look look) => look.Label.MultiplyAlpha(look.IsLight ? LightHighlightAlpha : DarkHighlightAlpha);

    public static Color TextBase(Look look) => look.SecondaryLabel;

    public static Color TextHighlight(Look look) =>
        look.IsLight ? Color.Lerp(look.Label, look.Accent, LightTextLift) : look.Label.Lighten(DarkTextLift);
}
