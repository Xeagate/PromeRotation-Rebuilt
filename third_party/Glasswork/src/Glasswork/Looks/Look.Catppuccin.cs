namespace Glasswork;

public sealed partial class Look
{
    /// <summary>
    /// The dark Catppuccin Look, the Mocha flavour of the Catppuccin palette (MIT, Copyright (c) 2021 Catppuccin): Base
    /// behind, Mantle cards and Surface0 inputs, Text and Subtext1 ink, a Mauve accent, Blue links, a Lavender focus ring
    /// and the palette's Red, Green, Yellow and Sky for the statuses, on the Neutral shapes and solid materials.
    /// </summary>
    public static Look Catppuccin() => new()
    {
        Name = "Catppuccin",
        Accent = Color.FromHex(0xCBA6F7),
        OnAccent = Color.FromHex(0x1E1E2E),
        Label = Color.FromHex(0xCDD6F4),
        SecondaryLabel = Color.FromHex(0xBAC2DE),
        TertiaryLabel = Color.FromHex(0x7F849C),
        Background = Color.FromHex(0x1E1E2E),
        SecondaryBackground = Color.FromHex(0x181825),
        TertiaryBackground = Color.FromHex(0x313244),
        Fill = Color.FromHex(0x45475A, 0.7f),
        SecondaryFill = Color.FromHex(0x45475A, 0.28f),
        Separator = Color.FromHex(0x45475A),
        Destructive = Color.FromHex(0xF38BA8),
        Success = Color.FromHex(0xA6E3A1),
        Warning = Color.FromHex(0xF9E2AF),
        Info = Color.FromHex(0x89DCEB),
        Link = Color.FromHex(0x89B4FA),
        ShadowColor = Color.FromHex(0x11111B, 0.5f),
        FocusRing = Color.FromHex(0xB4BEFE, 0.9f),
        ToggleOn = Color.FromHex(0xCBA6F7),
        ToggleOff = Color.FromHex(0x45475A),
        InkOverLight = Color.FromHex(0x1E1E2E),
        InkOverDark = Color.FromHex(0xCDD6F4),
    };

    /// <summary>
    /// The light Catppuccin Look, the Latte flavour: Base behind, white cards and Mantle inputs, a Mauve accent and Blue
    /// links. The text, the links, the focus ring and the statuses are darkened from the palette just enough to reach
    /// Glasswork's contrast bars on every surface.
    /// </summary>
    public static Look CatppuccinLight() => new()
    {
        Name = "Catppuccin Light",
        IsLight = true,
        Accent = Color.FromHex(0x8839EF),
        OnAccent = Color.White,
        Label = Color.FromHex(0x474A63),
        SecondaryLabel = Color.FromHex(0x5C5F77),
        TertiaryLabel = Color.FromHex(0x808395),
        Background = Color.FromHex(0xEFF1F5),
        SecondaryBackground = Color.White,
        TertiaryBackground = Color.FromHex(0xE6E9EF),
        Fill = Color.FromHex(0xBCC0CC, 0.6f),
        SecondaryFill = Color.FromHex(0xBCC0CC, 0.28f),
        Separator = Color.FromHex(0xBCC0CC),
        Destructive = Color.FromHex(0xD20F39),
        Success = Color.FromHex(0x3D9D28),
        Warning = Color.FromHex(0xC67600),
        Info = Color.FromHex(0x0092D1),
        Link = Color.FromHex(0x1A62F1),
        ShadowColor = Color.FromHex(0x4C4F69, 0.15f),
        FocusRing = Color.FromHex(0x6275EA, 0.9f),
        ToggleOn = Color.FromHex(0x8839EF),
        ToggleOff = Color.FromHex(0xBCC0CC),
        InkOverLight = Color.FromHex(0x4C4F69),
        InkOverDark = Color.White,
    };
}
