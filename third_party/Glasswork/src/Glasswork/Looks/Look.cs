using System;
using System.Numerics;

namespace Glasswork;

/// <summary>
/// Every design token a component reads: colours, shape, spacing, control sizes, type, motion, materials and the
/// accessibility switches. Components never hold a literal of their own, so a plugin restyles everything by swapping
/// or editing one Look. Lengths are logical units; the host scales them.
/// </summary>
public sealed partial class Look
{
    private const float ContrastFocusRingThickness = 3f;

    private float focusRingThickness = 2f;

    /// <summary>The Look's name, for a settings picker.</summary>
    public string Name = "Neutral";

    /// <summary>True for a light appearance: dark ink, light fills, the light glass tuning.</summary>
    public bool IsLight;

    /// <summary>The interactive colour: prominent buttons, selection, links.</summary>
    public Color Accent = Color.FromHex(0x4C8DFF);

    /// <summary>Ink on top of the accent.</summary>
    public Color OnAccent = Color.White;

    /// <summary>Primary text.</summary>
    public Color Label = Color.FromHex(0xF2F2F7);

    /// <summary>Secondary text: subtitles, values, hints.</summary>
    public Color SecondaryLabel = Color.FromHex(0xEBEBF5, 0.6f);

    /// <summary>Tertiary text: placeholders, disabled labels.</summary>
    public Color TertiaryLabel = Color.FromHex(0xEBEBF5, 0.3f);

    /// <summary>The screen or window background.</summary>
    public Color Background = Color.FromHex(0x121216);

    /// <summary>Cards and grouped sections on the background.</summary>
    public Color SecondaryBackground = Color.FromHex(0x1C1C21);

    /// <summary>Surfaces on top of cards: inputs, nested cards.</summary>
    public Color TertiaryBackground = Color.FromHex(0x26262D);

    /// <summary>The fill of a resting control.</summary>
    public Color Fill = Color.FromHex(0x787880, 0.32f);

    /// <summary>A quieter fill: tracks, washes.</summary>
    public Color SecondaryFill = Color.FromHex(0x787880, 0.2f);

    /// <summary>Hairlines between rows.</summary>
    public Color Separator = Color.FromHex(0x545458, 0.6f);

    /// <summary>Destructive actions.</summary>
    public Color Destructive = Color.FromHex(0xFF4D4F);

    /// <summary>Success states and the on state of a switch.</summary>
    public Color Success = Color.FromHex(0x34C759);

    /// <summary>Warnings.</summary>
    public Color Warning = Color.FromHex(0xFF9F0A);

    /// <summary>Informational accents.</summary>
    public Color Info = Color.FromHex(0x5AC8FA);

    /// <summary>Links and inline actions.</summary>
    public Color Link = Color.FromHex(0x4C8DFF);

    /// <summary>The shadow colour under cards and popovers.</summary>
    public Color ShadowColor = Color.FromHex(0x000000, 0.3f);

    /// <summary>The keyboard focus ring.</summary>
    public Color FocusRing = Color.FromHex(0x4C8DFF, 0.85f);

    /// <summary>A switch's track when on.</summary>
    public Color ToggleOn = Color.FromHex(0x34C759);

    /// <summary>A switch's track when off.</summary>
    public Color ToggleOff = Color.FromHex(0x787880, 0.32f);

    /// <summary>Ink for content over a light backdrop.</summary>
    public Color InkOverLight = Color.FromHex(0x111114);

    /// <summary>Ink for content over a dark backdrop.</summary>
    public Color InkOverDark = Color.White;

    /// <summary>The corner curve every rounded shape uses unless it chooses its own.</summary>
    public CornerStyle CornerStyle = CornerStyle.Continuous;

    /// <summary>Radius of small controls and chips.</summary>
    public float RadiusSmall = 8f;

    /// <summary>
    /// Radius of fields (text, combo box, keybind and form fields) and of popup and tooltip cards; buttons and the
    /// controls shaped like them take <see cref="ControlRadius"/> instead.
    /// </summary>
    public float RadiusMedium = 12f;

    /// <summary>Radius of cards and sections.</summary>
    public float RadiusLarge = 20f;

    /// <summary>Radius of sheets and panels.</summary>
    public float RadiusExtraLarge = 28f;

    /// <summary>
    /// Every control body takes a radius of half its height: fields, combo boxes and keybind fields instead of
    /// <see cref="RadiusMedium"/>, and the controls <see cref="ControlRadius"/> shapes whatever it says.
    /// </summary>
    public bool CapsuleControls;

    /// <summary>
    /// Radius of buttons, icon buttons, steppers, segmented tracks, badges, the colour field, switch tracks and slider
    /// and progress tracks, never past half their height; null, the default, makes them capsules (half their height).
    /// The switch knob and the segmented pill sit concentric inside them, and their focus rings follow their corners.
    /// </summary>
    public float? ControlRadius;

    /// <summary>Spacing step: inside tight controls.</summary>
    public float SpaceExtraSmall = 4f;

    /// <summary>Spacing step: between related items.</summary>
    public float SpaceSmall = 8f;

    /// <summary>Spacing step: control padding.</summary>
    public float SpaceMedium = 12f;

    /// <summary>Spacing step: card padding and gaps between groups.</summary>
    public float SpaceLarge = 16f;

    /// <summary>Spacing step: between sections.</summary>
    public float SpaceExtraLarge = 24f;

    /// <summary>Height of a small control.</summary>
    public float ControlHeightSmall = 26f;

    /// <summary>Height of a regular control.</summary>
    public float ControlHeight = 34f;

    /// <summary>Height of a large control.</summary>
    public float ControlHeightLarge = 44f;

    /// <summary>Height of a list row.</summary>
    public float RowHeight = 48f;

    /// <summary>The smallest hit height: a shorter control draws centred in a hit rect this tall and as wide as it draws.</summary>
    public float MinHit = 44f;

    /// <summary>Size of a switch.</summary>
    public Vector2 SwitchSize = new(51f, 31f);

    /// <summary>Inset of the switch knob inside its track.</summary>
    public float SwitchKnobInset = 2f;

    /// <summary>Height of a slider track.</summary>
    public float SliderTrackHeight = 4f;

    /// <summary>Diameter of a slider thumb.</summary>
    public float SliderThumbSize = 24f;

    /// <summary>Thickness of the keyboard focus ring: 2 by default, and at least 3 while <see cref="IncreaseContrast"/> is on.</summary>
    public float FocusRingThickness
    {
        get => IncreaseContrast ? MathF.Max(focusRingThickness, ContrastFocusRingThickness) : focusRingThickness;
        set => focusRingThickness = value;
    }

    /// <summary>Delay before a tooltip shows, in seconds.</summary>
    public float TooltipDelay = 0.45f;

    /// <summary>The widest a tooltip's text runs before it wraps onto another line, in logical units.</summary>
    public float TooltipMaxWidth = 320f;

    /// <summary>Sizes and weights per text role.</summary>
    public TypeScale Type = new();

    /// <summary>The spring most motion uses.</summary>
    public SpringSpec Spring = SpringSpec.Smooth;

    /// <summary>The spring for presses and other immediate feedback.</summary>
    public SpringSpec FastSpring = SpringSpec.Snappy;

    /// <summary>How far a control dips while pressed.</summary>
    public float PressScaleControl = 0.96f;

    /// <summary>How far a card dips while pressed.</summary>
    public float PressScaleCard = 0.985f;

    /// <summary>How much a control lifts while hovered, as a fraction of its size.</summary>
    public float HoverLift = 0.02f;

    /// <summary>The material behind cards and sections.</summary>
    public MaterialSpec PanelMaterial = MaterialSpec.Solid;

    /// <summary>
    /// The outline sections, cards and the tooltip card stroke on top of their material, inside their edge: transparent
    /// by default, which draws none; the Eorzea Looks frame their panels in their bronze.
    /// </summary>
    public Color PanelBorder = Color.Transparent;

    /// <summary>The thickness of <see cref="PanelBorder"/>, in logical units.</summary>
    public float PanelBorderWidth = 1f;

    /// <summary>The material behind controls that have one (glass buttons, segmented pills).</summary>
    public MaterialSpec ControlMaterial = MaterialSpec.Solid;

    /// <summary>The material behind bars: toolbars, tab bars, headers.</summary>
    public MaterialSpec BarMaterial = MaterialSpec.Solid;

    /// <summary>The material of the switch knob and the slider thumb: solid on the Neutral Looks, a clear lens on Liquid.</summary>
    public MaterialSpec KnobMaterial = MaterialSpec.Solid;

    /// <summary>The glass amount every glass material takes unless it carries its own: 0 clear, 0.5 default, 1 tinted.</summary>
    public float GlassAmount = 0.5f;

    /// <summary>
    /// The Look's adjustments to every glass material it draws (panels, controls, bars, knobs and the window body the
    /// host draws), on top of the preset each one starts from. Zero by default, which leaves the presets as they are.
    /// </summary>
    public GlassStyle Glass;

    /// <summary>Snap every spring and keep lights still.</summary>
    public bool ReduceMotion;

    /// <summary>Frostier glass with an opacity floor, little refraction.</summary>
    public bool ReduceTransparency;

    /// <summary>Solid fills with borders instead of glass; stronger separators.</summary>
    public bool IncreaseContrast;

    /// <summary>
    /// The colour vision the Look's colours are chosen for: <see cref="ColorVision.Typical"/> by default.
    /// <see cref="ForColorVision"/> sets it and moves the status colours; the game kit reads it and gives roles and jobs
    /// hues that stay apart for that vision. Setting it alone changes only the game kit.
    /// </summary>
    public ColorVision ColorVision;

    /// <summary>The dark Neutral Look: a quiet dark palette that sits well next to other plugins and the game.</summary>
    public static Look NeutralDark() => new();

    /// <summary>The light Neutral Look.</summary>
    public static Look NeutralLight() => new()
    {
        Name = "Neutral Light",
        IsLight = true,
        Accent = Color.FromHex(0x3478F6),
        Label = Color.FromHex(0x1C1C1E),
        SecondaryLabel = Color.FromHex(0x3C3C43, 0.75f),
        TertiaryLabel = Color.FromHex(0x3C3C43, 0.3f),
        Background = Color.FromHex(0xF2F2F7),
        SecondaryBackground = Color.FromHex(0xFFFFFF),
        TertiaryBackground = Color.FromHex(0xE5E5EA),
        Fill = Color.FromHex(0x787880, 0.2f),
        SecondaryFill = Color.FromHex(0x787880, 0.16f),
        Separator = Color.FromHex(0x3C3C43, 0.29f),
        Destructive = Color.FromHex(0xFF3B30),
        Success = Color.FromHex(0x34C759),
        Warning = Color.FromHex(0xFF9500),
        Info = Color.FromHex(0x32ADE6),
        Link = Color.FromHex(0x3478F6),
        ShadowColor = Color.FromHex(0x000000, 0.14f),
        FocusRing = Color.FromHex(0x3478F6, 0.85f),
        ToggleOff = Color.FromHex(0x787880, 0.2f),
    };

    /// <summary>The dark Liquid Look: a glass panel with capsule controls and lens knobs, tuned for light ink over dark glass.</summary>
    public static Look Liquid() => OnLiquidGlass(new()
    {
        Name = "Liquid",
        Accent = Color.FromHex(0x0A84FF),
        Label = Color.White,
        SecondaryLabel = Color.FromHex(0xEBEBF5, 0.6f),
        TertiaryLabel = Color.FromHex(0xEBEBF5, 0.3f),
        Background = Color.FromHex(0x0B0B0F),
        SecondaryBackground = Color.FromHex(0x1C1C1E, 0.92f),
        TertiaryBackground = Color.FromHex(0x2C2C2E),
        Fill = Color.FromHex(0x787880, 0.36f),
        SecondaryFill = Color.FromHex(0x787880, 0.24f),
        Separator = Color.FromHex(0x545458, 0.65f),
        Destructive = Color.FromHex(0xFF453A),
        Success = Color.FromHex(0x30D158),
        Warning = Color.FromHex(0xFF9F0A),
        Info = Color.FromHex(0x64D2FF),
        Link = Color.FromHex(0x0A84FF),
        ShadowColor = Color.FromHex(0x000000, 0.35f),
        FocusRing = Color.FromHex(0x0A84FF, 0.85f),
        ToggleOn = Color.FromHex(0x30D158),
        ToggleOff = Color.FromHex(0x787880, 0.36f),
    });

    /// <summary>The light Liquid Look: dark ink over milky glass.</summary>
    public static Look LiquidLight() => OnLiquidGlass(new()
    {
        Name = "Liquid Light",
        IsLight = true,
        Accent = Color.FromHex(0x007AFF),
        Label = Color.FromHex(0x000000),
        SecondaryLabel = Color.FromHex(0x3C3C43, 0.75f),
        TertiaryLabel = Color.FromHex(0x3C3C43, 0.3f),
        Background = Color.FromHex(0xF2F2F7),
        SecondaryBackground = Color.FromHex(0xFFFFFF, 0.85f),
        TertiaryBackground = Color.FromHex(0xE5E5EA),
        Fill = Color.FromHex(0x787880, 0.2f),
        SecondaryFill = Color.FromHex(0x787880, 0.16f),
        Separator = Color.FromHex(0x3C3C43, 0.36f),
        Destructive = Color.FromHex(0xFF3B30),
        Success = Color.FromHex(0x34C759),
        Warning = Color.FromHex(0xFF9500),
        Info = Color.FromHex(0x32ADE6),
        Link = Color.FromHex(0x007AFF),
        ShadowColor = Color.FromHex(0x000000, 0.18f),
        FocusRing = Color.FromHex(0x007AFF, 0.85f),
        ToggleOn = Color.FromHex(0x34C759),
        ToggleOff = Color.FromHex(0x787880, 0.2f),
    });

    /// <summary>
    /// The dark Eorzea Look: the game's dark window style. A near-black pane with a blue cast, warm off-white text,
    /// bronze hairlines and gold accents on plain rounded controls, so a plugin sits next to the game's own windows
    /// without looking foreign.
    /// </summary>
    public static Look Eorzea() => OnEorzeaPane(new()
    {
        Name = "Eorzea",
        Accent = Color.FromHex(0xD4B35E),
        OnAccent = Color.FromHex(0x1B160B),
        Label = Color.FromHex(0xEDE8DC),
        SecondaryLabel = Color.FromHex(0xB8B1A3),
        TertiaryLabel = Color.FromHex(0x7F7A70),
        Background = Color.FromHex(0x0E1117),
        SecondaryBackground = Color.FromHex(0x161A22, 0.92f),
        TertiaryBackground = Color.FromHex(0x1F242E),
        Fill = Color.FromHex(0x3A3F4B, 0.7f),
        SecondaryFill = Color.FromHex(0x3A3F4B, 0.45f),
        Separator = Color.FromHex(0x6B5F42, 0.6f),
        Destructive = Color.FromHex(0xE05A52),
        Success = Color.FromHex(0x8FC75A),
        Warning = Color.FromHex(0xE0A83A),
        Info = Color.FromHex(0x78B4F0),
        Link = Color.FromHex(0x8FB8E8),
        ShadowColor = Color.FromHex(0x000000, 0.55f),
        FocusRing = Color.FromHex(0xD4B35E, 0.9f),
        ToggleOn = Color.FromHex(0xD4B35E),
        ToggleOff = Color.FromHex(0x3A3F4B),
    });

    /// <summary>The light Eorzea Look: the game's light window style, parchment panes with bronze hairlines and a deeper gold.</summary>
    public static Look EorzeaLight() => OnEorzeaPane(new()
    {
        Name = "Eorzea Light",
        IsLight = true,
        Accent = Color.FromHex(0x8A6E2E),
        OnAccent = Color.White,
        Label = Color.FromHex(0x2B261F),
        SecondaryLabel = Color.FromHex(0x5C554A),
        TertiaryLabel = Color.FromHex(0x8A8377),
        Background = Color.FromHex(0xE7E3DA),
        SecondaryBackground = Color.FromHex(0xF3F0E9, 0.95f),
        TertiaryBackground = Color.FromHex(0xDAD5CA),
        Fill = Color.FromHex(0x8A8377, 0.24f),
        SecondaryFill = Color.FromHex(0x8A8377, 0.16f),
        Separator = Color.FromHex(0x8A7A54, 0.55f),
        Destructive = Color.FromHex(0xC9423B),
        Success = Color.FromHex(0x5E9A2E),
        Warning = Color.FromHex(0xB07A1E),
        Info = Color.FromHex(0x2F6FB0),
        Link = Color.FromHex(0x2F5E96),
        ShadowColor = Color.FromHex(0x000000, 0.22f),
        FocusRing = Color.FromHex(0x8A6E2E, 0.9f),
        ToggleOn = Color.FromHex(0x8A6E2E),
        ToggleOff = Color.FromHex(0x8A8377, 0.24f),
    });

    /// <summary>A copy of every token, with its own type scale.</summary>
    public Look Clone()
    {
        var copy = (Look)MemberwiseClone();
        copy.Type = Type.Clone();
        return copy;
    }

    private static Look OnLiquidGlass(Look palette)
    {
        palette.RadiusSmall = 10f;
        palette.RadiusMedium = 14f;
        palette.RadiusLarge = 26f;
        palette.RadiusExtraLarge = 34f;
        palette.CapsuleControls = true;
        palette.SliderThumbSize = 26f;
        palette.PressScaleControl = 0.95f;
        palette.HoverLift = 0.03f;
        palette.PanelMaterial = MaterialSpec.Glass;
        palette.ControlMaterial = MaterialSpec.Glass with { Intensity = 0.75f };
        palette.BarMaterial = MaterialSpec.Glass;
        palette.KnobMaterial = MaterialSpec.ClearLens();
        return palette;
    }

    private static Look OnEorzeaPane(Look palette)
    {
        palette.CornerStyle = CornerStyle.Circular;
        palette.RadiusSmall = 4f;
        palette.RadiusMedium = 6f;
        palette.RadiusLarge = 10f;
        palette.RadiusExtraLarge = 14f;
        palette.SwitchSize = new Vector2(46f, 26f);
        palette.SliderTrackHeight = 6f;
        palette.SliderThumbSize = 18f;
        palette.PressScaleControl = 0.97f;
        palette.PressScaleCard = 0.99f;
        palette.HoverLift = 0f;
        var pane = MaterialSpec.Frosted with { Tint = palette.SecondaryBackground, TintAmount = 0.55f, Intensity = 0.5f };
        palette.PanelMaterial = pane;
        palette.PanelBorder = palette.Separator.WithAlpha(1f);
        palette.BarMaterial = pane;
        palette.GlassAmount = 0.7f;
        return palette;
    }
}
