namespace Glasswork.Layout;

/// <summary>What a <see cref="Dimension"/> means on its axis.</summary>
public enum DimensionKind
{
    /// <summary>The node fits its content: a leaf's measured size, a container's children plus padding.</summary>
    Auto = 0,

    /// <summary>A logical length, scaled to pixels when solving; it wins over the content.</summary>
    Pixels,

    /// <summary>A weighted share of what the parent has left on its main axis once the other children are measured; on any other axis it takes the whole proposal.</summary>
    Fill,

    /// <summary>A fraction, 0 to 1, of the parent's inner length on that axis.</summary>
    Fraction,
}
