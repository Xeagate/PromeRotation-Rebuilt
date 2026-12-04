namespace Glasswork.Backend;

/// <summary>What a recorded colour was painted as, which decides the contrast it needs and what it may sit on.</summary>
internal enum InspectorRole : byte
{
    /// <summary>A solid fill: a control's body, a wash, a disc.</summary>
    Fill,

    /// <summary>A glass material drawn through the layer, recorded as the solid colour that stands in for it.</summary>
    Glass,

    /// <summary>An outline: a border, a stroke, a focus ring.</summary>
    Border,

    /// <summary>A hairline or a glyph bar.</summary>
    Line,

    /// <summary>A soft shadow under a shape.</summary>
    Shadow,

    /// <summary>Text or an icon glyph.</summary>
    Ink,
}
