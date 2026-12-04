namespace Glasswork;

public sealed partial class Look
{
    /// <summary>
    /// The dark Classic Look, after the game's classic theme: flat royal blue windows in a light grey frame two units
    /// wide, white text with light blue secondary text, a light cyan accent and small rounded corners. Every material is
    /// solid; nothing is glass.
    /// </summary>
    public static Look Classic() => OnClassicWindow(new()
    {
        Name = "Classic",
        Accent = Color.FromHex(0x9ADFFF),
        OnAccent = Color.FromHex(0x140870),
        Label = Color.White,
        SecondaryLabel = Color.FromHex(0xA9CBE0),
        TertiaryLabel = Color.FromHex(0x8F95D6),
        Background = Color.FromHex(0x1C0C88),
        SecondaryBackground = Color.FromHex(0x2A16A6),
        TertiaryBackground = Color.FromHex(0x140870),
        Fill = Color.FromHex(0x5A64B8, 0.55f),
        SecondaryFill = Color.FromHex(0x5A64B8, 0.28f),
        Separator = Color.FromHex(0xDADADA, 0.3f),
        Destructive = Color.FromHex(0xFF8A80),
        Success = Color.FromHex(0x8BE08B),
        Warning = Color.FromHex(0xFFD27A),
        Info = Color.FromHex(0x9ADFFF),
        Link = Color.FromHex(0xBFE6FF),
        ShadowColor = Color.FromHex(0x000000, 0.5f),
        FocusRing = Color.FromHex(0x9ADFFF, 0.9f),
        ToggleOn = Color.FromHex(0x9ADFFF),
        ToggleOff = Color.FromHex(0x3A2CA8),
        InkOverLight = Color.FromHex(0x140870),
        InkOverDark = Color.White,
        PanelBorder = Color.FromHex(0xDADADA),
    });

    /// <summary>The light Classic Look: pale periwinkle windows framed in the classic blue, navy ink and a royal blue accent, in the same flat, framed shapes.</summary>
    public static Look ClassicLight() => OnClassicWindow(new()
    {
        Name = "Classic Light",
        IsLight = true,
        Accent = Color.FromHex(0x2F1FC0),
        OnAccent = Color.White,
        Label = Color.FromHex(0x140A55),
        SecondaryLabel = Color.FromHex(0x3A3778),
        TertiaryLabel = Color.FromHex(0x6C6AA0),
        Background = Color.FromHex(0xE6E7FA),
        SecondaryBackground = Color.FromHex(0xF6F6FF),
        TertiaryBackground = Color.FromHex(0xDADBF4),
        Fill = Color.FromHex(0xC9CAF0, 0.7f),
        SecondaryFill = Color.FromHex(0xC9CAF0, 0.4f),
        Separator = Color.FromHex(0x22009C, 0.25f),
        Destructive = Color.FromHex(0xC0322B),
        Success = Color.FromHex(0x2E7D32),
        Warning = Color.FromHex(0x9A6400),
        Info = Color.FromHex(0x1F5FAF),
        Link = Color.FromHex(0x2A1AB0),
        ShadowColor = Color.FromHex(0x000000, 0.18f),
        FocusRing = Color.FromHex(0x2F1FC0, 0.9f),
        ToggleOn = Color.FromHex(0x2F1FC0),
        ToggleOff = Color.FromHex(0xC9CAF0),
        InkOverLight = Color.FromHex(0x140A55),
        InkOverDark = Color.White,
        PanelBorder = Color.FromHex(0x22009C, 0.55f),
    });

    private static Look OnClassicWindow(Look palette)
    {
        palette.CornerStyle = CornerStyle.Circular;
        palette.RadiusSmall = 4f;
        palette.RadiusMedium = 6f;
        palette.RadiusLarge = 8f;
        palette.RadiusExtraLarge = 10f;
        palette.ControlRadius = palette.RadiusMedium;
        palette.PanelBorderWidth = 2f;
        palette.PressScaleControl = 0.97f;
        palette.PressScaleCard = 0.99f;
        palette.HoverLift = 0f;
        return palette;
    }
}
