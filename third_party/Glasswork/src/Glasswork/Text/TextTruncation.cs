namespace Glasswork;

/// <summary>How a single line of text gives way when it has less room than it needs.</summary>
public enum TextTruncation
{
    /// <summary>The text is clipped by the box and nothing marks the cut.</summary>
    None = 0,

    /// <summary>The line ends in an ellipsis.</summary>
    End = 1,

    /// <summary>The middle is replaced by an ellipsis, so the end stays readable (file names, ids).</summary>
    Middle = 2,
}
