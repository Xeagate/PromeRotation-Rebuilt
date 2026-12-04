using System.Numerics;

namespace Glasswork;

public sealed partial class Look
{
    /// <summary>
    /// The dark Clear Blue Look, after the game's Clear Blue theme: frosted navy glass that brightens toward its foot,
    /// a one unit blue frame, white text, gold accents, a warm taupe selection and square corners.
    /// </summary>
    public static Look ClearBlue() => OnClearPane(new()
    {
        Name = "Clear Blue",
        Accent = Color.FromHex(0xD9C48C),
        OnAccent = Color.FromHex(0x142142),
        Label = Color.White,
        SecondaryLabel = Color.FromHex(0xC9D2E3),
        TertiaryLabel = Color.FromHex(0x8E9BB8),
        Background = Color.FromHex(0x142142),
        SecondaryBackground = Color.FromHex(0x19284D, 0.88f),
        TertiaryBackground = Color.FromHex(0x0F1A36),
        Fill = Color.FromHex(0x7A6858, 0.55f),
        SecondaryFill = Color.FromHex(0x7A6858, 0.28f),
        Separator = Color.FromHex(0x3458A2, 0.8f),
        Destructive = Color.FromHex(0xFF7A6E),
        Success = Color.FromHex(0x8FD16A),
        Warning = Color.FromHex(0xF0B54A),
        Info = Color.FromHex(0x7FC4FF),
        Link = Color.FromHex(0x9CC4FF),
        ShadowColor = Color.FromHex(0x000000, 0.45f),
        FocusRing = Color.FromHex(0xD9C48C, 0.9f),
        ToggleOn = Color.FromHex(0xD9C48C),
        ToggleOff = Color.FromHex(0x3A4A70),
        InkOverLight = Color.FromHex(0x142142),
        InkOverDark = Color.White,
        PanelBorder = Color.FromHex(0x3458A2),
    }, Color.FromHex(0x234785, 0.6f));

    /// <summary>The light Clear Blue Look: pale blue frosted glass in a soft blue frame, navy ink and a blue accent, in the same square shapes.</summary>
    public static Look ClearBlueLight() => OnClearPane(new()
    {
        Name = "Clear Blue Light",
        IsLight = true,
        Accent = Color.FromHex(0x1E5BB8),
        OnAccent = Color.White,
        Label = Color.FromHex(0x10203C),
        SecondaryLabel = Color.FromHex(0x33445F),
        TertiaryLabel = Color.FromHex(0x5E6E88),
        Background = Color.FromHex(0xD6E2F3),
        SecondaryBackground = Color.FromHex(0xE8F0FB, 0.9f),
        TertiaryBackground = Color.FromHex(0xCBD9EE),
        Fill = Color.FromHex(0xB4C8E6, 0.65f),
        SecondaryFill = Color.FromHex(0xB4C8E6, 0.35f),
        Separator = Color.FromHex(0x7FA0D0, 0.8f),
        Destructive = Color.FromHex(0xB3261E),
        Success = Color.FromHex(0x2E7D32),
        Warning = Color.FromHex(0x8F5B00),
        Info = Color.FromHex(0x1A5FB4),
        Link = Color.FromHex(0x1A50A4),
        ShadowColor = Color.FromHex(0x000000, 0.18f),
        FocusRing = Color.FromHex(0x1E5BB8, 0.9f),
        ToggleOn = Color.FromHex(0x1E5BB8),
        ToggleOff = Color.FromHex(0xB4C8E6),
        InkOverLight = Color.FromHex(0x10203C),
        InkOverDark = Color.White,
        PanelBorder = Color.FromHex(0x7FA0D0),
    }, Color.FromHex(0xB4CBEA, 0.6f));

    /// <summary>The dark Clear Grey Look, after the game's Clear Grey theme: frosted charcoal glass that lightens toward its foot, white text and gold accents.</summary>
    public static Look ClearGrey() => OnClearPane(new()
    {
        Name = "Clear Grey",
        Accent = Color.FromHex(0xD9C48C),
        OnAccent = Color.FromHex(0x22262A),
        Label = Color.White,
        SecondaryLabel = Color.FromHex(0xCDD0D4),
        TertiaryLabel = Color.FromHex(0x949AA1),
        Background = Color.FromHex(0x2A2E33),
        SecondaryBackground = Color.FromHex(0x33383E, 0.88f),
        TertiaryBackground = Color.FromHex(0x22262A),
        Fill = Color.FromHex(0x7A6858, 0.55f),
        SecondaryFill = Color.FromHex(0x7A6858, 0.28f),
        Separator = Color.FromHex(0x5E636B, 0.8f),
        Destructive = Color.FromHex(0xFF8073),
        Success = Color.FromHex(0x93D46E),
        Warning = Color.FromHex(0xF0B54A),
        Info = Color.FromHex(0x86C5F5),
        Link = Color.FromHex(0xA9C8F0),
        ShadowColor = Color.FromHex(0x000000, 0.45f),
        FocusRing = Color.FromHex(0xD9C48C, 0.9f),
        ToggleOn = Color.FromHex(0xD9C48C),
        ToggleOff = Color.FromHex(0x4A4F57),
        InkOverLight = Color.FromHex(0x22262A),
        InkOverDark = Color.White,
        PanelBorder = Color.FromHex(0x5E636B),
    }, Color.FromHex(0x484B50, 0.6f));

    /// <summary>The light Clear Grey Look, after the game's Clear White theme: silver frosted glass, dark brown ink and a bronze accent.</summary>
    public static Look ClearGreyLight() => OnClearPane(new()
    {
        Name = "Clear Grey Light",
        IsLight = true,
        Accent = Color.FromHex(0x7A5A1E),
        OnAccent = Color.White,
        Label = Color.FromHex(0x22180F),
        SecondaryLabel = Color.FromHex(0x4A3E33),
        TertiaryLabel = Color.FromHex(0x6A5F55),
        Background = Color.FromHex(0xCFD0D4),
        SecondaryBackground = Color.FromHex(0xDCDDE1, 0.9f),
        TertiaryBackground = Color.FromHex(0xC4C5CA),
        Fill = Color.FromHex(0xB0B1B8, 0.65f),
        SecondaryFill = Color.FromHex(0xB0B1B8, 0.25f),
        Separator = Color.FromHex(0x8E8F96, 0.8f),
        Destructive = Color.FromHex(0xA3221B),
        Success = Color.FromHex(0x2D6A1F),
        Warning = Color.FromHex(0x7F5200),
        Info = Color.FromHex(0x1F5594),
        Link = Color.FromHex(0x6A4C14),
        ShadowColor = Color.FromHex(0x000000, 0.18f),
        FocusRing = Color.FromHex(0x7A5A1E, 0.9f),
        ToggleOn = Color.FromHex(0x7A5A1E),
        ToggleOff = Color.FromHex(0xB0B1B8),
        InkOverLight = Color.FromHex(0x22180F),
        InkOverDark = Color.White,
        PanelBorder = Color.FromHex(0x8E8F96),
    }, Color.FromHex(0xECEBEF, 0.6f));

    /// <summary>The dark Clear Green Look, after the game's Clear Green theme: frosted forest glass that brightens toward its foot, white text and gold accents.</summary>
    public static Look ClearGreen() => OnClearPane(new()
    {
        Name = "Clear Green",
        Accent = Color.FromHex(0xE2CD8F),
        OnAccent = Color.FromHex(0x16300C),
        Label = Color.White,
        SecondaryLabel = Color.FromHex(0xD6E5CB),
        TertiaryLabel = Color.FromHex(0x9DB58E),
        Background = Color.FromHex(0x1C3910),
        SecondaryBackground = Color.FromHex(0x2A5317, 0.88f),
        TertiaryBackground = Color.FromHex(0x16300C),
        Fill = Color.FromHex(0x7A6858, 0.55f),
        SecondaryFill = Color.FromHex(0x7A6858, 0.28f),
        Separator = Color.FromHex(0x4E8A33, 0.8f),
        Destructive = Color.FromHex(0xFF9A8C),
        Success = Color.FromHex(0xB6F28A),
        Warning = Color.FromHex(0xF5C75C),
        Info = Color.FromHex(0x9FD3FF),
        Link = Color.FromHex(0xBDE0FF),
        ShadowColor = Color.FromHex(0x000000, 0.45f),
        FocusRing = Color.FromHex(0xE2CD8F, 0.9f),
        ToggleOn = Color.FromHex(0xE2CD8F),
        ToggleOff = Color.FromHex(0x3B5A2C),
        InkOverLight = Color.FromHex(0x16300C),
        InkOverDark = Color.White,
        PanelBorder = Color.FromHex(0x4E8A33),
    }, Color.FromHex(0x3C761F, 0.45f));

    /// <summary>The light Clear Green Look: pale green frosted glass, dark green ink and a leaf green accent.</summary>
    public static Look ClearGreenLight() => OnClearPane(new()
    {
        Name = "Clear Green Light",
        IsLight = true,
        Accent = Color.FromHex(0x3A721D),
        OnAccent = Color.White,
        Label = Color.FromHex(0x16220E),
        SecondaryLabel = Color.FromHex(0x3A4D2E),
        TertiaryLabel = Color.FromHex(0x5F7252),
        Background = Color.FromHex(0xD7E8CC),
        SecondaryBackground = Color.FromHex(0xE8F3E1, 0.9f),
        TertiaryBackground = Color.FromHex(0xCBE0BE),
        Fill = Color.FromHex(0xB7D3A5, 0.65f),
        SecondaryFill = Color.FromHex(0xB7D3A5, 0.35f),
        Separator = Color.FromHex(0x7FAE66, 0.8f),
        Destructive = Color.FromHex(0xAD2A20),
        Success = Color.FromHex(0x2D6A1F),
        Warning = Color.FromHex(0x8A5800),
        Info = Color.FromHex(0x1F5594),
        Link = Color.FromHex(0x2F6118),
        ShadowColor = Color.FromHex(0x000000, 0.18f),
        FocusRing = Color.FromHex(0x3A721D, 0.9f),
        ToggleOn = Color.FromHex(0x3A721D),
        ToggleOff = Color.FromHex(0xB7D3A5),
        InkOverLight = Color.FromHex(0x16220E),
        InkOverDark = Color.White,
        PanelBorder = Color.FromHex(0x7FAE66),
    }, Color.FromHex(0xC3DFB2, 0.6f));

    /// <summary>The dark Clear Pink Look: frosted plum glass that brightens toward its foot, white text and a pink accent.</summary>
    public static Look ClearPink() => OnClearPane(new()
    {
        Name = "Clear Pink",
        Accent = Color.FromHex(0xF2A8D8),
        OnAccent = Color.FromHex(0x2E1428),
        Label = Color.White,
        SecondaryLabel = Color.FromHex(0xEBCFE2),
        TertiaryLabel = Color.FromHex(0xB391A9),
        Background = Color.FromHex(0x3A1A33),
        SecondaryBackground = Color.FromHex(0x4A2242, 0.88f),
        TertiaryBackground = Color.FromHex(0x2E1428),
        Fill = Color.FromHex(0x7A6858, 0.55f),
        SecondaryFill = Color.FromHex(0x7A6858, 0.28f),
        Separator = Color.FromHex(0x7A3A6C, 0.8f),
        Destructive = Color.FromHex(0xFF9A8C),
        Success = Color.FromHex(0xA9E38A),
        Warning = Color.FromHex(0xF5C75C),
        Info = Color.FromHex(0x9FD3FF),
        Link = Color.FromHex(0xC9C2FF),
        ShadowColor = Color.FromHex(0x000000, 0.45f),
        FocusRing = Color.FromHex(0xF2A8D8, 0.9f),
        ToggleOn = Color.FromHex(0xF2A8D8),
        ToggleOff = Color.FromHex(0x5E3456),
        InkOverLight = Color.FromHex(0x2E1428),
        InkOverDark = Color.White,
        PanelBorder = Color.FromHex(0x7A3A6C),
    }, Color.FromHex(0x6A2E5E, 0.6f));

    /// <summary>The light Clear Pink Look, after the game's Clear Pink theme: rose frosted glass, dark plum ink and a deep plum accent.</summary>
    public static Look ClearPinkLight() => OnClearPane(new()
    {
        Name = "Clear Pink Light",
        IsLight = true,
        Accent = Color.FromHex(0x7E2862),
        OnAccent = Color.White,
        Label = Color.FromHex(0x2A1018),
        SecondaryLabel = Color.FromHex(0x4E2A3A),
        TertiaryLabel = Color.FromHex(0x6E4258),
        Background = Color.FromHex(0xDDA0CB),
        SecondaryBackground = Color.FromHex(0xE8B1D8, 0.9f),
        TertiaryBackground = Color.FromHex(0xD597C3),
        Fill = Color.FromHex(0xEDC4E1, 0.65f),
        SecondaryFill = Color.FromHex(0xEDC4E1, 0.25f),
        Separator = Color.FromHex(0xB86A9E, 0.8f),
        Destructive = Color.FromHex(0x8E1424),
        Success = Color.FromHex(0x245A18),
        Warning = Color.FromHex(0x704600),
        Info = Color.FromHex(0x1C478A),
        Link = Color.FromHex(0x6A1E52),
        ShadowColor = Color.FromHex(0x000000, 0.18f),
        FocusRing = Color.FromHex(0x7E2862, 0.9f),
        ToggleOn = Color.FromHex(0x7E2862),
        ToggleOff = Color.FromHex(0xEDC4E1),
        InkOverLight = Color.FromHex(0x2A1018),
        InkOverDark = Color.White,
        PanelBorder = Color.FromHex(0xB86A9E),
    }, Color.FromHex(0xF0BEE2, 0.6f));

    private static Look OnClearPane(Look palette, Color shade)
    {
        palette.CornerStyle = CornerStyle.Circular;
        palette.RadiusSmall = 0f;
        palette.RadiusMedium = 0f;
        palette.RadiusLarge = 2f;
        palette.RadiusExtraLarge = 2f;
        palette.ControlRadius = 2f;
        palette.SwitchSize = new Vector2(46f, 26f);
        palette.SliderTrackHeight = 6f;
        palette.SliderThumbSize = 18f;
        palette.PressScaleControl = 0.97f;
        palette.PressScaleCard = 0.99f;
        palette.HoverLift = 0f;
        var pane = MaterialSpec.Frosted with { Tint = palette.SecondaryBackground, TintAmount = 0.6f, Intensity = 0.5f, Shade = shade };
        palette.PanelMaterial = pane;
        palette.BarMaterial = pane;
        palette.GlassAmount = 0.45f;
        return palette;
    }
}
