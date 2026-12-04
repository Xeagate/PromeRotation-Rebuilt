namespace Glasswork;

public sealed partial class Look
{
    /// <summary>
    /// The dark Nord Look, after the Nord palette (MIT, Sven Greb): Polar Night surfaces (nord0 behind, nord1 cards, nord2
    /// inputs), Snow Storm ink, a Frost nord8 accent and the Aurora colours for the statuses, the red lightened to read on
    /// the dark surfaces, on the Neutral shapes and solid materials.
    /// </summary>
    public static Look Nord() => new()
    {
        Name = "Nord",
        Accent = Color.FromHex(0x88C0D0),
        OnAccent = Color.FromHex(0x2E3440),
        Label = Color.FromHex(0xECEFF4),
        SecondaryLabel = Color.FromHex(0xD8DEE9),
        TertiaryLabel = Color.FromHex(0x9AA5B9),
        Background = Color.FromHex(0x2E3440),
        SecondaryBackground = Color.FromHex(0x3B4252),
        TertiaryBackground = Color.FromHex(0x434C5E),
        Fill = Color.FromHex(0x4C566A, 0.7f),
        SecondaryFill = Color.FromHex(0x4C566A, 0.28f),
        Separator = Color.FromHex(0x4C566A),
        Destructive = Color.FromHex(0xD97F87),
        Success = Color.FromHex(0xA3BE8C),
        Warning = Color.FromHex(0xEBCB8B),
        Info = Color.FromHex(0x81A1C1),
        Link = Color.FromHex(0x88C0D0),
        ShadowColor = Color.FromHex(0x242933, 0.5f),
        FocusRing = Color.FromHex(0x88C0D0, 0.9f),
        ToggleOn = Color.FromHex(0x88C0D0),
        ToggleOff = Color.FromHex(0x4C566A),
        InkOverLight = Color.FromHex(0x242933),
        InkOverDark = Color.FromHex(0xECEFF4),
    };

    /// <summary>
    /// The light Nord Look, Nord's bright ambiance: nord6 behind, white cards and nord5 inputs, Polar Night ink and a
    /// Frost blue accent. The accent, the links and the green, yellow and red are darkened from the palette just enough
    /// to reach Glasswork's contrast bars.
    /// </summary>
    public static Look NordLight() => new()
    {
        Name = "Nord Light",
        IsLight = true,
        Accent = Color.FromHex(0x4C6E98),
        OnAccent = Color.White,
        Label = Color.FromHex(0x2E3440),
        SecondaryLabel = Color.FromHex(0x4C566A),
        TertiaryLabel = Color.FromHex(0x6B778C),
        Background = Color.FromHex(0xECEFF4),
        SecondaryBackground = Color.White,
        TertiaryBackground = Color.FromHex(0xE5E9F0),
        Fill = Color.FromHex(0xD8DEE9, 0.8f),
        SecondaryFill = Color.FromHex(0xD8DEE9, 0.28f),
        Separator = Color.FromHex(0xD8DEE9),
        Destructive = Color.FromHex(0xB3545E),
        Success = Color.FromHex(0x769060),
        Warning = Color.FromHex(0xA28445),
        Info = Color.FromHex(0x5E81AC),
        Link = Color.FromHex(0x4C6E98),
        ShadowColor = Color.FromHex(0x2E3440, 0.14f),
        FocusRing = Color.FromHex(0x4C6E98, 0.9f),
        ToggleOn = Color.FromHex(0x4C6E98),
        ToggleOff = Color.FromHex(0xD8DEE9),
        InkOverLight = Color.FromHex(0x2E3440),
        InkOverDark = Color.White,
    };
}
