using Glasswork.Layout;
using Glasswork.Surfaces;

namespace Glasswork.Components;

internal static class AbsoluteStyles
{
    public static BoxStyle At(Anchor anchor)
    {
        var layout = LayoutStyle.Default;
        layout.Absolute = true;
        layout.Anchor = anchor;
        var style = default(BoxStyle);
        style.Layout = layout;
        return style;
    }

    public static BoxStyle Filling(Anchor anchor)
    {
        var style = At(anchor);
        style.Width = Dimension.Fill();
        style.Height = Dimension.Fill();
        return style;
    }

    public static BoxStyle Scrim()
    {
        var style = Filling(Anchor.TopLeading);
        style.Focusable = false;
        return style;
    }
}
