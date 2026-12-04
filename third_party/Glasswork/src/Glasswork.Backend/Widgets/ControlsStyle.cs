namespace Glasswork.Backend;

/// <summary>How a button reads: its fill, ink and material.</summary>
public enum ButtonStyle
{
    /// <summary>The Look's control fill with label ink: the everyday button.</summary>
    Default = 0,

    /// <summary>Filled with the accent (or the tint) for the one action that matters on a screen.</summary>
    Prominent = 1,

    /// <summary>A wash of the accent (or the tint) with accent ink.</summary>
    Tinted = 2,

    /// <summary>No fill: accent ink on nothing, a wash on hover.</summary>
    Plain = 3,

    /// <summary>Filled with the destructive colour.</summary>
    Destructive = 4,

    /// <summary>The Look's control material behind label ink: glass when the Look and the frame have it.</summary>
    Glass = 5,
}

/// <summary>The height ladder of a button, from the Look's control heights.</summary>
public enum ButtonSize
{
    /// <summary>The small control height, for toolbars and dense rows.</summary>
    Small = 0,

    /// <summary>The regular control height.</summary>
    Regular = 1,

    /// <summary>The large control height, for primary actions.</summary>
    Large = 2,
}

internal static class ControlsStyle
{
    public static float Height(Look look, ButtonSize size) => size switch
    {
        ButtonSize.Small => look.ControlHeightSmall,
        ButtonSize.Large => look.ControlHeightLarge,
        _ => look.ControlHeight,
    };

    public static float PaddingX(Look look, ButtonSize size) =>
        size == ButtonSize.Small ? look.SpaceMedium : look.SpaceLarge;

    public static TextStyle LabelStyle(ButtonSize size) =>
        size == ButtonSize.Small ? new TextStyle(TextRole.Footnote, FontWeight.Semibold) : TextRole.Headline;
}
