using Glasswork.Layout;

namespace Glasswork.Surfaces;

/// <summary>
/// What a debugging tool, such as the backend's inspector, reads about one node a surface resolved: its identity, its
/// kind, where it was painted, the layout it asked for and the colours it declared. Read through
/// <see cref="Surface.DebugNode"/> after <see cref="Surface.End"/>; nothing here is used to draw.
/// </summary>
public readonly struct SurfaceDebugNode
{
    internal SurfaceDebugNode(ulong key, string kind, int parent, Rect rect, Rect clip, in LayoutStyle layout, Color fill, in MaterialSpec background, Color border, Color ink, float opacity)
    {
        Key = key;
        Kind = kind;
        Parent = parent;
        Rect = rect;
        Clip = clip;
        Layout = layout;
        Fill = fill;
        Background = background;
        Border = border;
        Ink = ink;
        Opacity = opacity;
    }

    /// <summary>The node's stable key, the one <see cref="Surface.KeyOf"/> returns for it.</summary>
    public ulong Key { get; }

    /// <summary>What the node was declared as: Root, Box, Overlay, Scroll, Pressable, Decoration, Spacer, Text, Icon, Image, Arc, Embed or Value.</summary>
    public string Kind { get; }

    /// <summary>The index of the node's parent for <see cref="Surface.DebugNode"/>, or -1 for the root; a parent always comes before its children.</summary>
    public int Parent { get; }

    /// <summary>Where the node was painted, in surface pixels, after its motion and transitions.</summary>
    public Rect Rect { get; }

    /// <summary>The clip the node was painted under, in surface pixels.</summary>
    public Rect Clip { get; }

    /// <summary>The layout the node declared: axis, alignment, spacing, padding and dimensions, in logical units.</summary>
    public LayoutStyle Layout { get; }

    /// <summary>The node's flat fill, transparent when it declared none.</summary>
    public Color Fill { get; }

    /// <summary>The material drawn behind the node's children; <see cref="MaterialKind.None"/> when it declared none.</summary>
    public MaterialSpec Background { get; }

    /// <summary>The border colour, transparent when nothing is stroked.</summary>
    public Color Border { get; }

    /// <summary>The colour of a Text, Icon, Image or Arc leaf's content; transparent for every other kind.</summary>
    public Color Ink { get; }

    /// <summary>The opacity the node was painted at, its ancestors' and its transition's included.</summary>
    public float Opacity { get; }
}
