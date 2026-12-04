using System;

namespace Glasswork.Surfaces;

public sealed partial class Surface
{
    private static readonly string[] KindNames =
    [
        "Root", "Box", "Overlay", "Scroll", "Pressable", "Decoration", "Spacer", "Text", "Icon", "Image", "Arc", "Embed", "Value",
    ];

    /// <summary>
    /// How many nodes the last <see cref="End"/> resolved, for a debugging tool such as the backend's inspector; zero
    /// while a frame is open. Nodes that are still exiting are not counted.
    /// </summary>
    public int DebugNodeCount => open ? 0 : nodeCount;

    /// <summary>
    /// What the last <see cref="End"/> resolved for the node at <paramref name="index"/>, 0 being the root and every
    /// parent coming before its children: its key, kind, painted rect and clip, the layout it declared and its colours.
    /// Read it after <see cref="End"/> and before the next <see cref="Begin"/>.
    /// </summary>
    public SurfaceDebugNode DebugNode(int index)
    {
        if ((uint)index >= (uint)DebugNodeCount)
        {
            throw new ArgumentOutOfRangeException(nameof(index), index, "The node was not resolved by the last End.");
        }

        ref readonly var style = ref styles[index];
        var kind = kinds[index];
        var ink = kind is NodeKind.Text or NodeKind.Icon or NodeKind.Image or NodeKind.Arc ? leaves[index].Color : Color.Transparent;
        var border = style.BorderWidth > 0f ? style.Border : Color.Transparent;
        return new SurfaceDebugNode(nodeKeys[index], KindNames[(int)kind], parents[index], finalRects[index], clips[index], in layoutStyles[index], style.Fill,
            in style.Background, border, ink, transforms[index].Opacity);
    }
}
