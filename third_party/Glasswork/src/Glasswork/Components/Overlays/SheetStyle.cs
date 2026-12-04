namespace Glasswork.Components;

/// <summary>How a <see cref="Sheet"/> looks and dismisses. A default style has everything on: a grabber, a dimmed backdrop and dismissal by a tap outside.</summary>
public struct SheetStyle
{
    private bool noGrabber;
    private bool noDim;
    private bool noTapDismiss;

    /// <summary>Show the grabber capsule at the top of the panel; true by default.</summary>
    public bool Grabber
    {
        readonly get => !noGrabber;
        set => noGrabber = !value;
    }

    /// <summary>Dim everything behind the panel in step with its progress; true by default.</summary>
    public bool DimBackdrop
    {
        readonly get => !noDim;
        set => noDim = !value;
    }

    /// <summary>A tap outside the panel dismisses the sheet; true by default.</summary>
    public bool TapOutsideDismisses
    {
        readonly get => !noTapDismiss;
        set => noTapDismiss = !value;
    }

    /// <summary>The panel's material, or null for the Look's <see cref="Look.PanelMaterial"/>.</summary>
    public MaterialSpec? Material;

    /// <summary>The radius of the panel's top corners, or null for the Look's <see cref="Look.RadiusExtraLarge"/>.</summary>
    public float? CornerRadius;
}
