using System.Numerics;

namespace Glasswork;

public sealed partial class Look
{
    /// <summary>
    /// The dark Retro Look: a phosphor terminal. Amber ink on near black, square corners and controls, labels, rows and
    /// body text in the monospace face (every role from <see cref="TextRole.Headline"/> to
    /// <see cref="TextRole.Caption2"/>; titles keep the text face), a faint amber frame around panels and flat solid
    /// surfaces with no glass and no scanlines; prominent controls read as inverse video, and shadows glow faintly amber
    /// the way phosphor blooms, which also rings the dark slider thumb.
    /// </summary>
    public static Look Retro() => OnRetroShape(new()
    {
        Name = "Retro",
        Accent = Color.FromHex(0xFFB000),
        OnAccent = Color.FromHex(0x0D0B06),
        Label = Color.FromHex(0xFFB000),
        SecondaryLabel = Color.FromHex(0xCC8F1A),
        TertiaryLabel = Color.FromHex(0x8F6A22),
        Background = Color.FromHex(0x0D0B06),
        SecondaryBackground = Color.FromHex(0x14110A),
        TertiaryBackground = Color.FromHex(0x1C170D),
        Fill = Color.FromHex(0x4A3712, 0.8f),
        SecondaryFill = Color.FromHex(0x4A3712, 0.24f),
        Separator = Color.FromHex(0xFFB000, 0.22f),
        Destructive = Color.FromHex(0xFF7F5C),
        Success = Color.FromHex(0x7CE38B),
        Warning = Color.FromHex(0xFFD966),
        Info = Color.FromHex(0x7FD0F0),
        Link = Color.FromHex(0xFFD27F),
        ShadowColor = Color.FromHex(0xFFB000, 0.24f),
        FocusRing = Color.FromHex(0xFFD27F, 0.9f),
        ToggleOn = Color.FromHex(0xFFB000),
        ToggleOff = Color.FromHex(0x4A3712),
        InkOverLight = Color.FromHex(0x0D0B06),
        InkOverDark = Color.FromHex(0xFFF4DC),
        PanelBorder = Color.FromHex(0xFFB000, 0.35f),
    });

    /// <summary>The light Retro Look: warm paper with dark brown ink, a rust accent and the same square, flat shapes and monospace labels.</summary>
    public static Look RetroLight() => OnRetroShape(new()
    {
        Name = "Retro Light",
        IsLight = true,
        Accent = Color.FromHex(0x9C3D12),
        Label = Color.FromHex(0x2B2117),
        SecondaryLabel = Color.FromHex(0x5C4B37),
        TertiaryLabel = Color.FromHex(0x857158),
        Background = Color.FromHex(0xF3EAD3),
        SecondaryBackground = Color.FromHex(0xFAF4E4),
        TertiaryBackground = Color.FromHex(0xEDE2C7),
        Fill = Color.FromHex(0xC9BB98, 0.55f),
        SecondaryFill = Color.FromHex(0xB8A782, 0.26f),
        Separator = Color.FromHex(0x8C7A5C, 0.45f),
        Destructive = Color.FromHex(0xB02A1E),
        Success = Color.FromHex(0x3F7A1F),
        Warning = Color.FromHex(0x9A6400),
        Info = Color.FromHex(0x2C6390),
        Link = Color.FromHex(0x9C3D12),
        ShadowColor = Color.FromHex(0x2B2117, 0.2f),
        FocusRing = Color.FromHex(0x9C3D12, 0.9f),
        ToggleOn = Color.FromHex(0x9C3D12),
        ToggleOff = Color.FromHex(0xB8A782, 0.6f),
        InkOverLight = Color.FromHex(0x2B2117),
        PanelBorder = Color.FromHex(0x8C7A5C, 0.55f),
    });

    private static Look OnRetroShape(Look palette)
    {
        palette.CornerStyle = CornerStyle.Circular;
        palette.RadiusSmall = 0f;
        palette.RadiusMedium = 0f;
        palette.RadiusLarge = 2f;
        palette.RadiusExtraLarge = 2f;
        palette.ControlRadius = palette.RadiusMedium;
        palette.SwitchSize = new Vector2(44f, 24f);
        palette.SliderThumbSize = 16f;
        palette.Spring = new SpringSpec(0.18f, 0f);
        palette.FastSpring = new SpringSpec(0.1f, 0f);
        palette.PressScaleControl = 0.98f;
        palette.PressScaleCard = 0.995f;
        palette.HoverLift = 0f;
        for (var role = TextRole.Headline; role <= TextRole.Caption2; role++)
        {
            palette.Type.SetFace(role, TextRole.Mono);
        }

        return palette;
    }
}
