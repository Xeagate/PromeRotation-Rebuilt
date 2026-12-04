namespace Glasswork.Surfaces;

/// <summary>What a measurer needs to know about a leaf: its text in <see cref="Surface.Chars"/>, its style and its limits.</summary>
public readonly struct LeafInfo
{
    internal LeafInfo(LeafKind kind, int textStart, int textLength, TextStyle style, TextAlign align, int maxLines, TextTruncation truncation, float iconSize)
    {
        Kind = kind;
        TextStart = textStart;
        TextLength = textLength;
        Style = style;
        Align = align;
        MaxLines = maxLines;
        Truncation = truncation;
        IconSize = iconSize;
    }

    /// <summary>Text, icon, or none for a node the layout sizes itself.</summary>
    public LeafKind Kind { get; }

    /// <summary>Where the text starts in <see cref="Surface.Chars"/>.</summary>
    public int TextStart { get; }

    /// <summary>How many characters the text spans.</summary>
    public int TextLength { get; }

    /// <summary>The text role and weight.</summary>
    public TextStyle Style { get; }

    /// <summary>The horizontal alignment inside the box.</summary>
    public TextAlign Align { get; }

    /// <summary>The line limit; 0 is unlimited.</summary>
    public int MaxLines { get; }

    /// <summary>How a line gives way when it does not fit.</summary>
    public TextTruncation Truncation { get; }

    /// <summary>The glyph size of an icon, logical.</summary>
    public float IconSize { get; }
}
