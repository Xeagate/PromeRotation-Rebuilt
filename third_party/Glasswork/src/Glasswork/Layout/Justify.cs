namespace Glasswork.Layout;

/// <summary>How a container spreads its children along the main axis when none of them fills and there is room left over. With a Fill child the children start at the beginning, since the fill takes the room.</summary>
public enum Justify
{
    /// <summary>Packed against the start; the free space trails.</summary>
    Start = 0,

    /// <summary>Packed in the middle; overflow spills equally on both sides.</summary>
    Center,

    /// <summary>Packed against the end; the free space leads.</summary>
    End,

    /// <summary>The first child at the start, the last at the end, the free space split into equal gaps between them; a single child or overflow falls back to <see cref="Start"/>.</summary>
    SpaceBetween,

    /// <summary>Every child gets an equal share of the free space, half of it on each side, so the gaps between children are twice the space at the edges; overflow falls back to <see cref="Center"/>.</summary>
    SpaceAround,

    /// <summary>Equal space before, between and after every child; overflow falls back to <see cref="Center"/>.</summary>
    SpaceEvenly,
}
