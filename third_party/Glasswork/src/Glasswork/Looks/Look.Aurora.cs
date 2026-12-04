using System.Numerics;

namespace Glasswork;

public sealed partial class Look
{
    /// <summary>
    /// The dark Aurora Look: a dark app shell in gold. Near-black warm surfaces, frosted panels that darken toward their
    /// foot with a faint light along their top edge and a bronze frame, gold capsule controls, compact rows, every text
    /// role in the medium weight and quick motion without bounce.
    /// </summary>
    public static Look Aurora() => OnAuroraShell(new()
    {
        Name = "Aurora",
        Accent = Color.FromHex(0xFAD86B),
        OnAccent = Color.FromHex(0x1E1608),
        Label = Color.FromHex(0xF8F4EA),
        SecondaryLabel = Color.FromHex(0xA39B8A),
        TertiaryLabel = Color.FromHex(0x817A69),
        Background = Color.FromHex(0x0F0D09),
        SecondaryBackground = Color.FromHex(0x1E1A12, 0.55f),
        TertiaryBackground = Color.FromHex(0x2E281C),
        Fill = Color.FromHex(0x282218),
        SecondaryFill = Color.FromHex(0x3A3222, 0.28f),
        Separator = Color.FromHex(0xFFFFFF, 0.05f),
        Destructive = Color.FromHex(0xF27D90),
        Success = Color.FromHex(0x75DBA8),
        Warning = Color.FromHex(0xF28540),
        Info = Color.FromHex(0x66ADFA),
        Link = Color.FromHex(0xFFEDB3),
        ShadowColor = Color.FromHex(0x000000, 0.45f),
        FocusRing = Color.FromHex(0xFFEDB3, 0.85f),
        ToggleOn = Color.FromHex(0xFAD86B),
        ToggleOff = Color.FromHex(0x3A3222),
        InkOverLight = Color.FromHex(0x1E1608),
        InkOverDark = Color.FromHex(0xF8F4EA),
        PanelBorder = Color.FromHex(0x4F4530, 0.5f),
    }, Color.FromHex(0x0F0D09, 0.5f), Color.FromHex(0xFFFFFF, 0.08f));

    /// <summary>The light Aurora Look: warm cream surfaces, dark brown ink, a deep amber accent and the same compact, medium weight shell.</summary>
    public static Look AuroraLight() => OnAuroraShell(new()
    {
        Name = "Aurora Light",
        IsLight = true,
        Accent = Color.FromHex(0x8A5F00),
        OnAccent = Color.White,
        Label = Color.FromHex(0x1E1608),
        SecondaryLabel = Color.FromHex(0x5C5240),
        TertiaryLabel = Color.FromHex(0x7E7462),
        Background = Color.FromHex(0xF4EFE4),
        SecondaryBackground = Color.FromHex(0xFFFDF8, 0.92f),
        TertiaryBackground = Color.FromHex(0xECE5D6),
        Fill = Color.FromHex(0xE2D5B8, 0.7f),
        SecondaryFill = Color.FromHex(0xE2D5B8, 0.4f),
        Separator = Color.FromHex(0x1E1608, 0.1f),
        Destructive = Color.FromHex(0xB3263E),
        Success = Color.FromHex(0x1F7A4D),
        Warning = Color.FromHex(0xA34A00),
        Info = Color.FromHex(0x1F5FB0),
        Link = Color.FromHex(0x7A5200),
        ShadowColor = Color.FromHex(0x1E1608, 0.15f),
        FocusRing = Color.FromHex(0x8A5F00, 0.85f),
        ToggleOn = Color.FromHex(0x8A5F00),
        ToggleOff = Color.FromHex(0xD8CBAE),
        InkOverLight = Color.FromHex(0x1E1608),
        InkOverDark = Color.White,
        PanelBorder = Color.FromHex(0xC8B88F, 0.7f),
    }, Color.FromHex(0xE6DCC6, 0.4f), Color.FromHex(0xFFFFFF, 0.7f));

    private static Look OnAuroraShell(Look palette, Color shade, Color sheen)
    {
        palette.CornerStyle = CornerStyle.Circular;
        palette.RadiusSmall = 6f;
        palette.RadiusMedium = 8f;
        palette.RadiusLarge = 10f;
        palette.RadiusExtraLarge = 14f;
        palette.SpaceLarge = 14f;
        palette.SpaceExtraLarge = 18f;
        palette.ControlHeightSmall = 28f;
        palette.ControlHeight = 32f;
        palette.ControlHeightLarge = 40f;
        palette.RowHeight = 40f;
        palette.MinHit = 32f;
        palette.SwitchSize = new Vector2(40f, 22f);
        palette.SwitchKnobInset = 3f;
        palette.SliderTrackHeight = 6f;
        palette.SliderThumbSize = 16f;
        palette.TooltipDelay = 0.15f;
        palette.Spring = new SpringSpec(0.3f, 0f);
        palette.FastSpring = new SpringSpec(0.2f, 0f);
        palette.PressScaleControl = 0.985f;
        palette.PressScaleCard = 1f;
        palette.HoverLift = 0.01f;
        for (var role = TextRole.LargeTitle; role <= TextRole.Caption2; role++)
        {
            palette.Type.Set(role, palette.Type.Size(role), FontWeight.Medium);
        }

        var pane = MaterialSpec.Frosted with { Tint = palette.SecondaryBackground, TintAmount = 0.65f, Intensity = 0.5f, Shade = shade, Sheen = sheen };
        palette.PanelMaterial = pane;
        palette.BarMaterial = pane;
        palette.GlassAmount = 0.65f;
        return palette;
    }
}
