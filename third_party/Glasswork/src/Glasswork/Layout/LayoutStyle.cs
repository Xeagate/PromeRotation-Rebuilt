using System.Numerics;

namespace Glasswork.Layout;

/// <summary>The layout half of a node: how it stacks its children, how it sizes itself and where it sits. Every length is logical and is multiplied by the scale when solving. A <c>default</c> style is not a usable one, since a struct's field initialisers do not run for it: start from <see cref="Default"/>.</summary>
public struct LayoutStyle
{
    /// <summary>The documented defaults: a vertical stack that stretches its children and packs them at the start with no spacing or padding, sizes itself to its content with no minimum and no maximum, is not absolute, anchors at the top-leading corner with no offset, and does not scroll.</summary>
    public static readonly LayoutStyle Default = new()
    {
        Axis = Axis.Vertical,
        Align = Align.Stretch,
        Justify = Justify.Start,
        MaxWidth = float.PositiveInfinity,
        MaxHeight = float.PositiveInfinity,
    };

    /// <summary>The axis a container stacks its children along; Vertical by default.</summary>
    public Axis Axis;

    /// <summary>Where children sit on the cross axis; Stretch by default.</summary>
    public Align Align;

    /// <summary>How children spread along the main axis when none of them fills; Start by default.</summary>
    public Justify Justify;

    /// <summary>The gap between consecutive in-flow children.</summary>
    public float Spacing;

    /// <summary>The space between the node's edges and its children.</summary>
    public Insets Padding;

    /// <summary>How the node sizes itself horizontally; Auto by default.</summary>
    public Dimension Width;

    /// <summary>How the node sizes itself vertically; Auto by default.</summary>
    public Dimension Height;

    /// <summary>The least width the node may have; 0 by default. The minimum wins when it exceeds the maximum.</summary>
    public float MinWidth;

    /// <summary>The most width the node may have; positive infinity by default. It also caps what the node proposes to its content, so text wraps inside it.</summary>
    public float MaxWidth;

    /// <summary>The least height the node may have; 0 by default. The minimum wins when it exceeds the maximum.</summary>
    public float MinHeight;

    /// <summary>The most height the node may have; positive infinity by default. It also caps what the node proposes to its content.</summary>
    public float MaxHeight;

    /// <summary>True for a child that takes no space in its parent's flow: it is measured against the parent's padding box, hugs its content on any Auto axis, and is placed by <see cref="Anchor"/> and <see cref="Offset"/>.</summary>
    public bool Absolute;

    /// <summary>Where an absolute child sits over its parent's padding box; TopLeading by default.</summary>
    public Anchor Anchor;

    /// <summary>A translation of the node and its subtree after layout, logical; siblings do not move.</summary>
    public Vector2 Offset;

    /// <summary>Set on a scroll container: its in-flow children are proposed no limit on this axis and are placed shifted by minus the scroll offset, and the solver reports their full extent as the content size.</summary>
    public Axis? ScrollAxis;
}
