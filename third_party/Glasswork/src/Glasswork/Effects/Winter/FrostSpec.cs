namespace Glasswork.Effects;

/// <summary>
/// How frost grows over a pane: how far in from the edges, how fast, how fine its grid is, how opaque, how wide a
/// wipe is, how bright its fern veins stand against the haze, and its colour. Zero in a field takes its default, so
/// <c>new FrostSpec()</c> is a complete spec; <see cref="WinterPresets.Frost"/> sets the colour from a Look.
/// </summary>
public struct FrostSpec
{
    /// <summary>How far frost reaches in from the edges, as a share of half the pane's shorter side; 0 takes 0.6, and 1 or more frosts the middle too.</summary>
    public float Reach;

    /// <summary>Seconds a spot of the grid takes to frost over once the frost behind it has; 0 takes 1.2. The front creeps one cell per about 0.7 of this.</summary>
    public float GrowSeconds;

    /// <summary>Logical units between the grid's nodes; 0 takes 8. Finer grids show finer veins and cost more vertices.</summary>
    public float CellSize;

    /// <summary>The opacity of fully frosted glass at a vein, 0 to 1; 0 takes 0.6.</summary>
    public float Opacity;

    /// <summary>The radius a wipe clears, in logical units; 0 takes 28.</summary>
    public float WipeRadius;

    /// <summary>The haze between the veins as a share of a vein's opacity, 0 to 1; 0 takes 0.22.</summary>
    public float Haze;

    /// <summary>The frost's colour, its alpha multiplying the opacity; transparent takes a cool white.</summary>
    public Color Color;

    /// <summary>0 to 1, how much of its frost a pane holds when it first appears: 0 starts clear and creeps in, 1 starts frozen over.</summary>
    public float InitialCover;
}
