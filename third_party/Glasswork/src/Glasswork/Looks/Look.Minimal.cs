using System.Numerics;

namespace Glasswork;

public sealed partial class Look
{
    /// <summary>
    /// The dark Minimal Look: flat and quiet. Every material is a solid fill, cards sit a shade above the background
    /// inside a hairline frame, separators carry the structure, corners are small and motion is quick; the type scale
    /// is the Neutral one.
    /// </summary>
    public static Look Minimal() => OnMinimalShape(new()
    {
        Name = "Minimal",
        Accent = Color.FromHex(0x3D6FE0),
        Label = Color.FromHex(0xEDEDEF),
        SecondaryLabel = Color.FromHex(0xA1A1A8),
        TertiaryLabel = Color.FromHex(0x74747C),
        Background = Color.FromHex(0x0E0E10),
        SecondaryBackground = Color.FromHex(0x151517),
        TertiaryBackground = Color.FromHex(0x1C1C1F),
        Fill = Color.FromHex(0x46464E, 0.6f),
        SecondaryFill = Color.FromHex(0x3A3A41, 0.2f),
        Separator = Color.FromHex(0x4A4A52, 0.5f),
        Destructive = Color.FromHex(0xD93A3F),
        Success = Color.FromHex(0x3CC46A),
        Warning = Color.FromHex(0xE8A33C),
        Info = Color.FromHex(0x5AA9F0),
        Link = Color.FromHex(0x82A8FF),
        ShadowColor = Color.FromHex(0x000000, 0.25f),
        FocusRing = Color.FromHex(0x3D6FE0, 0.9f),
        ToggleOn = Color.FromHex(0x3D6FE0),
        ToggleOff = Color.FromHex(0x3A3A41),
        PanelBorder = Color.FromHex(0x26262A),
    });

    /// <summary>The light Minimal Look: white cards in a hairline frame on an off-white background, with near-black ink.</summary>
    public static Look MinimalLight() => OnMinimalShape(new()
    {
        Name = "Minimal Light",
        IsLight = true,
        Accent = Color.FromHex(0x2D5BD0),
        Label = Color.FromHex(0x18181B),
        SecondaryLabel = Color.FromHex(0x56565E),
        TertiaryLabel = Color.FromHex(0x84848C),
        Background = Color.FromHex(0xF7F7F8),
        SecondaryBackground = Color.FromHex(0xFFFFFF),
        TertiaryBackground = Color.FromHex(0xF0F0F2),
        Fill = Color.FromHex(0xD4D4DA, 0.7f),
        SecondaryFill = Color.FromHex(0xC4C4CC, 0.3f),
        Separator = Color.FromHex(0x8E8E96, 0.35f),
        Destructive = Color.FromHex(0xD03A3E),
        Success = Color.FromHex(0x1E8E4A),
        Warning = Color.FromHex(0xB86E00),
        Info = Color.FromHex(0x1F78C8),
        Link = Color.FromHex(0x2D5BD0),
        ShadowColor = Color.FromHex(0x000000, 0.16f),
        FocusRing = Color.FromHex(0x2D5BD0, 0.9f),
        ToggleOn = Color.FromHex(0x2D5BD0),
        ToggleOff = Color.FromHex(0xC4C4CC),
        PanelBorder = Color.FromHex(0xE2E2E6),
    });

    private static Look OnMinimalShape(Look palette)
    {
        palette.CornerStyle = CornerStyle.Circular;
        palette.RadiusSmall = 4f;
        palette.RadiusMedium = 5f;
        palette.RadiusLarge = 6f;
        palette.RadiusExtraLarge = 6f;
        palette.ControlRadius = palette.RadiusMedium;
        palette.SwitchSize = new Vector2(44f, 24f);
        palette.SliderThumbSize = 18f;
        palette.Spring = new SpringSpec(0.2f, 0f);
        palette.FastSpring = new SpringSpec(0.12f, 0f);
        palette.PressScaleControl = 0.98f;
        palette.PressScaleCard = 0.995f;
        palette.HoverLift = 0f;
        return palette;
    }
}
