namespace Glasswork;

/// <summary>The colour vision a Look's colours are chosen for (<see cref="Look.ColorVision"/>, <see cref="Look.ForColorVision"/>).</summary>
public enum ColorVision
{
    /// <summary>Typical colour vision: the Look's own colours.</summary>
    Typical = 0,

    /// <summary>Protanopia, red-blind: red and green are hard to tell apart and red reads dark.</summary>
    Protanopia = 1,

    /// <summary>Deuteranopia, green-blind: red and green are hard to tell apart.</summary>
    Deuteranopia = 2,

    /// <summary>Tritanopia, blue-blind: blue and green, and yellow and pink, are hard to tell apart.</summary>
    Tritanopia = 3,
}
