namespace Glasswork.Layout;

/// <summary>Where a container places its children on the cross axis, the axis it does not stack along.</summary>
public enum Align
{
    /// <summary>Against the leading or top edge of the inner box.</summary>
    Start = 0,

    /// <summary>Centred in the inner box.</summary>
    Center,

    /// <summary>Against the trailing or bottom edge of the inner box.</summary>
    End,

    /// <summary>Children whose cross dimension is Auto or Fill take the whole inner cross length; Pixels and Fraction children keep their own and sit at the start.</summary>
    Stretch,
}
