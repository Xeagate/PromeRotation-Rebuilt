namespace Glasswork;

/// <summary>The role a piece of text plays. A <see cref="TypeScale"/> maps each role to a size and a weight, so screens never pick sizes by hand.</summary>
public enum TextRole
{
    /// <summary>A screen's large title.</summary>
    LargeTitle = 0,

    /// <summary>A section or window title.</summary>
    Title = 1,

    /// <summary>A smaller title.</summary>
    Title2 = 2,

    /// <summary>Emphasised body text: row titles, button labels.</summary>
    Headline = 3,

    /// <summary>The default reading size.</summary>
    Body = 4,

    /// <summary>Slightly smaller than body: dense rows.</summary>
    Callout = 5,

    /// <summary>Secondary text under a title.</summary>
    Subheadline = 6,

    /// <summary>Footers, hints and status lines; the practical floor for standalone text.</summary>
    Footnote = 7,

    /// <summary>Small labels inside controls.</summary>
    Caption = 8,

    /// <summary>The smallest label, for badges and counters.</summary>
    Caption2 = 9,

    /// <summary>Monospace: numbers that must not jitter, code, ids.</summary>
    Mono = 10,

    /// <summary>An icon glyph from the icon font.</summary>
    Icon = 11,
}
