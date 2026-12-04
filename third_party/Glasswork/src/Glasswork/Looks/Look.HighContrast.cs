namespace Glasswork;

public sealed partial class Look
{
    /// <summary>
    /// The dark High contrast Look: white text at 7:1 or more on black, a yellow accent and cyan links, opaque fills,
    /// a frame around every control and panel and a thick focus ring, with <see cref="IncreaseContrast"/> and
    /// <see cref="ReduceTransparency"/> on.
    /// </summary>
    public static Look HighContrast() => OnHighContrastShape(new()
    {
        Name = "High contrast",
        Accent = Color.FromHex(0xFFD60A),
        OnAccent = Color.Black,
        Label = Color.White,
        SecondaryLabel = Color.FromHex(0xE0E0E0),
        TertiaryLabel = Color.FromHex(0xA3A3A3),
        Background = Color.Black,
        SecondaryBackground = Color.FromHex(0x0A0A0A),
        TertiaryBackground = Color.FromHex(0x161616),
        Fill = Color.FromHex(0x2B2B2B),
        SecondaryFill = Color.FromHex(0x3D3D3D, 0.3f),
        Separator = Color.FromHex(0xB3B3B3),
        Destructive = Color.FromHex(0xFF7B72),
        Success = Color.FromHex(0x5BE37D),
        Warning = Color.FromHex(0xFFB340),
        Info = Color.FromHex(0x6FD3FF),
        Link = Color.FromHex(0x5CE1FF),
        ShadowColor = Color.FromHex(0x000000, 0.6f),
        FocusRing = Color.FromHex(0xFFD60A),
        ToggleOn = Color.FromHex(0xFFD60A),
        ToggleOff = Color.FromHex(0x6B6B6B),
        InkOverLight = Color.Black,
        PanelBorder = Color.FromHex(0xD9D9D9),
    });

    /// <summary>The light High contrast Look: black text on white with a deep blue accent, under the same frames, opaque fills and switches.</summary>
    public static Look HighContrastLight() => OnHighContrastShape(new()
    {
        Name = "High contrast Light",
        IsLight = true,
        Accent = Color.FromHex(0x0035B0),
        Label = Color.Black,
        SecondaryLabel = Color.FromHex(0x262626),
        TertiaryLabel = Color.FromHex(0x575757),
        Background = Color.White,
        SecondaryBackground = Color.White,
        TertiaryBackground = Color.FromHex(0xF0F0F0),
        Fill = Color.FromHex(0xE3E3E3),
        SecondaryFill = Color.FromHex(0xC2C2C2, 0.3f),
        Separator = Color.FromHex(0x4D4D4D),
        Destructive = Color.FromHex(0xB3001B),
        Success = Color.FromHex(0x00692C),
        Warning = Color.FromHex(0x8A5300),
        Info = Color.FromHex(0x005A8C),
        Link = Color.FromHex(0x0035B0),
        ShadowColor = Color.FromHex(0x000000, 0.1f),
        FocusRing = Color.FromHex(0x0035B0),
        ToggleOn = Color.FromHex(0x0035B0),
        ToggleOff = Color.FromHex(0x6B6B6B),
        InkOverLight = Color.Black,
        PanelBorder = Color.Black,
    });

    private static Look OnHighContrastShape(Look palette)
    {
        palette.CornerStyle = CornerStyle.Circular;
        palette.RadiusSmall = 6f;
        palette.RadiusMedium = 8f;
        palette.RadiusLarge = 12f;
        palette.RadiusExtraLarge = 16f;
        palette.PanelBorderWidth = 2f;
        palette.SliderTrackHeight = 6f;
        palette.FocusRingThickness = 4f;
        palette.ReduceTransparency = true;
        palette.IncreaseContrast = true;
        return palette;
    }
}
