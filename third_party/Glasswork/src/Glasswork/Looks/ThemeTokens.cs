using System;

namespace Glasswork;

internal readonly record struct ThemeToken<T>(string Key, Func<Look, T> Get, Action<Look, T> Set);

internal static class ThemeTokens
{
    public const int Schema = 1;
    public const string RootPath = "theme";
    public const string SchemaKey = "schema";
    public const string NameKey = "name";
    public const string BaseKey = "base";
    public const string IsLightKey = "isLight";
    public const string ColorsKey = "colors";
    public const string ShapeKey = "shape";
    public const string CornerStyleKey = "cornerStyle";
    public const string ControlRadiusKey = "controlRadius";
    public const string SpacingKey = "spacing";
    public const string ControlsKey = "controls";
    public const string SwitchSizeKey = "switchSize";
    public const string TypeKey = "type";
    public const string SizeKey = "size";
    public const string WeightKey = "weight";
    public const string FaceKey = "face";
    public const string MotionKey = "motion";
    public const string DurationKey = "duration";
    public const string BounceKey = "bounce";
    public const string MaterialsKey = "materials";
    public const string KindKey = "kind";
    public const string TintKey = "tint";
    public const string TintAmountKey = "tintAmount";
    public const string IntensityKey = "intensity";
    public const string AmountKey = "amount";
    public const string AppearanceKey = "appearance";
    public const string LayeredKey = "layered";
    public const string LensKey = "lens";
    public const string ShadeKey = "shade";
    public const string SheenKey = "sheen";
    public const string GlassKey = "glass";
    public const string GlassAmountKey = "glassAmount";
    public const string AccessibilityKey = "accessibility";
    public const int VariantsPerFamily = 2;


    public static readonly string[] LegacyLightBaseNames = ["neutralLight", "liquidLight", "eorzeaLight"];

    public const string ExpectedBase = "expected a Look's name, as neutral or retro-light";

    public static readonly string[] CornerStyleNames = ["circular", "continuous"];

    public static readonly string[] WeightNames = ["regular", "medium", "semibold", "bold"];

    public static readonly string[] KindNames = ["none", "solid", "frosted", "glass", "clearGlass"];

    public static readonly string[] AppearanceNames = ["auto", "light", "dark"];

    public const string ColorVisionKey = "colorVision";

    public static readonly string[] ColorVisionNames = ["typical", "protanopia", "deuteranopia", "tritanopia"];

    public static readonly string[] RoleNames =
    [
        "largeTitle", "title", "title2", "headline", "body", "callout", "subheadline", "footnote", "caption", "caption2", "mono", "icon",
    ];

    public static readonly ThemeToken<Color>[] Colors =
    [
        new("accent", static look => look.Accent, static (look, value) => look.Accent = value),
        new("onAccent", static look => look.OnAccent, static (look, value) => look.OnAccent = value),
        new("label", static look => look.Label, static (look, value) => look.Label = value),
        new("secondaryLabel", static look => look.SecondaryLabel, static (look, value) => look.SecondaryLabel = value),
        new("tertiaryLabel", static look => look.TertiaryLabel, static (look, value) => look.TertiaryLabel = value),
        new("background", static look => look.Background, static (look, value) => look.Background = value),
        new("secondaryBackground", static look => look.SecondaryBackground, static (look, value) => look.SecondaryBackground = value),
        new("tertiaryBackground", static look => look.TertiaryBackground, static (look, value) => look.TertiaryBackground = value),
        new("fill", static look => look.Fill, static (look, value) => look.Fill = value),
        new("secondaryFill", static look => look.SecondaryFill, static (look, value) => look.SecondaryFill = value),
        new("separator", static look => look.Separator, static (look, value) => look.Separator = value),
        new("destructive", static look => look.Destructive, static (look, value) => look.Destructive = value),
        new("success", static look => look.Success, static (look, value) => look.Success = value),
        new("warning", static look => look.Warning, static (look, value) => look.Warning = value),
        new("info", static look => look.Info, static (look, value) => look.Info = value),
        new("link", static look => look.Link, static (look, value) => look.Link = value),
        new("shadowColor", static look => look.ShadowColor, static (look, value) => look.ShadowColor = value),
        new("focusRing", static look => look.FocusRing, static (look, value) => look.FocusRing = value),
        new("toggleOn", static look => look.ToggleOn, static (look, value) => look.ToggleOn = value),
        new("toggleOff", static look => look.ToggleOff, static (look, value) => look.ToggleOff = value),
        new("inkOverLight", static look => look.InkOverLight, static (look, value) => look.InkOverLight = value),
        new("inkOverDark", static look => look.InkOverDark, static (look, value) => look.InkOverDark = value),
        new("panelBorder", static look => look.PanelBorder, static (look, value) => look.PanelBorder = value),
    ];

    public static readonly ThemeToken<float>[] Shape =
    [
        new("radiusSmall", static look => look.RadiusSmall, static (look, value) => look.RadiusSmall = value),
        new("radiusMedium", static look => look.RadiusMedium, static (look, value) => look.RadiusMedium = value),
        new("radiusLarge", static look => look.RadiusLarge, static (look, value) => look.RadiusLarge = value),
        new("radiusExtraLarge", static look => look.RadiusExtraLarge, static (look, value) => look.RadiusExtraLarge = value),
        new("panelBorderWidth", static look => look.PanelBorderWidth, static (look, value) => look.PanelBorderWidth = value),
    ];

    public static readonly ThemeToken<bool>[] ShapeSwitches =
    [
        new("capsuleControls", static look => look.CapsuleControls, static (look, value) => look.CapsuleControls = value),
    ];

    public static readonly ThemeToken<float>[] Spacing =
    [
        new("spaceExtraSmall", static look => look.SpaceExtraSmall, static (look, value) => look.SpaceExtraSmall = value),
        new("spaceSmall", static look => look.SpaceSmall, static (look, value) => look.SpaceSmall = value),
        new("spaceMedium", static look => look.SpaceMedium, static (look, value) => look.SpaceMedium = value),
        new("spaceLarge", static look => look.SpaceLarge, static (look, value) => look.SpaceLarge = value),
        new("spaceExtraLarge", static look => look.SpaceExtraLarge, static (look, value) => look.SpaceExtraLarge = value),
    ];

    public static readonly ThemeToken<float>[] Controls =
    [
        new("controlHeightSmall", static look => look.ControlHeightSmall, static (look, value) => look.ControlHeightSmall = value),
        new("controlHeight", static look => look.ControlHeight, static (look, value) => look.ControlHeight = value),
        new("controlHeightLarge", static look => look.ControlHeightLarge, static (look, value) => look.ControlHeightLarge = value),
        new("rowHeight", static look => look.RowHeight, static (look, value) => look.RowHeight = value),
        new("minHit", static look => look.MinHit, static (look, value) => look.MinHit = value),
        new("switchKnobInset", static look => look.SwitchKnobInset, static (look, value) => look.SwitchKnobInset = value),
        new("sliderTrackHeight", static look => look.SliderTrackHeight, static (look, value) => look.SliderTrackHeight = value),
        new("sliderThumbSize", static look => look.SliderThumbSize, static (look, value) => look.SliderThumbSize = value),
        new("focusRingThickness", static look => look.FocusRingThicknessSetting, static (look, value) => look.FocusRingThickness = value),
        new("tooltipDelay", static look => look.TooltipDelay, static (look, value) => look.TooltipDelay = value),
        new("tooltipMaxWidth", static look => look.TooltipMaxWidth, static (look, value) => look.TooltipMaxWidth = value),
    ];

    public static readonly ThemeToken<float>[] Type =
    [
        new("textScale", static look => look.Type.TextScale, static (look, value) => look.Type.TextScale = value),
        new("lineHeightFactor", static look => look.Type.LineHeightFactor, static (look, value) => look.Type.LineHeightFactor = value),
    ];

    public static readonly ThemeToken<SpringSpec>[] Springs =
    [
        new("spring", static look => look.Spring, static (look, value) => look.Spring = value),
        new("fastSpring", static look => look.FastSpring, static (look, value) => look.FastSpring = value),
    ];

    public static readonly ThemeToken<float>[] Motion =
    [
        new("pressScaleControl", static look => look.PressScaleControl, static (look, value) => look.PressScaleControl = value),
        new("pressScaleCard", static look => look.PressScaleCard, static (look, value) => look.PressScaleCard = value),
        new("hoverLift", static look => look.HoverLift, static (look, value) => look.HoverLift = value),
    ];

    public static readonly ThemeToken<MaterialSpec>[] Materials =
    [
        new("panel", static look => look.PanelMaterial, static (look, value) => look.PanelMaterial = value),
        new("control", static look => look.ControlMaterial, static (look, value) => look.ControlMaterial = value),
        new("bar", static look => look.BarMaterial, static (look, value) => look.BarMaterial = value),
        new("knob", static look => look.KnobMaterial, static (look, value) => look.KnobMaterial = value),
    ];

    public static readonly ThemeToken<float>[] Glass =
    [
        new("edgeLight", static look => look.Glass.EdgeLight, static (look, value) => look.Glass = look.Glass with { EdgeLight = value }),
        new("highlight", static look => look.Glass.Highlight, static (look, value) => look.Glass = look.Glass with { Highlight = value }),
        new("refraction", static look => look.Glass.Refraction, static (look, value) => look.Glass = look.Glass with { Refraction = value }),
        new("dispersion", static look => look.Glass.Dispersion, static (look, value) => look.Glass = look.Glass with { Dispersion = value }),
        new("frost", static look => look.Glass.Frost, static (look, value) => look.Glass = look.Glass with { Frost = value }),
        new("lift", static look => look.Glass.Lift, static (look, value) => look.Glass = look.Glass with { Lift = value }),
        new("saturation", static look => look.Glass.Saturation, static (look, value) => look.Glass = look.Glass with { Saturation = value }),
        new("shadow", static look => look.Glass.Shadow, static (look, value) => look.Glass = look.Glass with { Shadow = value }),
        new("tint", static look => look.Glass.Tint, static (look, value) => look.Glass = look.Glass with { Tint = value }),
    ];

    public static readonly ThemeToken<bool>[] Accessibility =
    [
        new("reduceMotion", static look => look.ReduceMotion, static (look, value) => look.ReduceMotion = value),
        new("reduceTransparency", static look => look.ReduceTransparency, static (look, value) => look.ReduceTransparency = value),
        new("increaseContrast", static look => look.IncreaseContrast, static (look, value) => look.IncreaseContrast = value),
    ];

    public static int BaseOf(Look look)
    {
        var light = look.IsLight ? 1 : 0;
        for (var family = Look.FamilyNameTable.Length - 1; family > 0; family--)
        {
            if (look.Name.StartsWith(Look.FamilyNameTable[family], StringComparison.Ordinal))
            {
                return family * VariantsPerFamily + light;
            }
        }

        return light;
    }

    public static int BaseIndex(ReadOnlySpan<char> name)
    {
        var index = Look.BuiltInIndex(name);
        if (index >= 0)
        {
            return index;
        }

        for (var family = 0; family < LegacyLightBaseNames.Length; family++)
        {
            if (name.Equals(LegacyLightBaseNames[family], StringComparison.OrdinalIgnoreCase))
            {
                return family * VariantsPerFamily + 1;
            }
        }

        return -1;
    }
}
