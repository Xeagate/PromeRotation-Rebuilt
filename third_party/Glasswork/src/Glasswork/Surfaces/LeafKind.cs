namespace Glasswork.Surfaces;

/// <summary>The kinds of leaf a host's measurer is asked about.</summary>
public enum LeafKind
{
    /// <summary>Not a measured leaf: a container, a fixed box or an embedded item.</summary>
    None = 0,

    /// <summary>Text that wraps to the proposed width.</summary>
    Text = 1,

    /// <summary>A glyph at a size.</summary>
    Icon = 2,
}
