namespace Glasswork;

/// <summary>The curve a rounded corner follows.</summary>
public enum CornerStyle
{
    /// <summary>A quarter circle, the curve Dear ImGui draws.</summary>
    Circular = 0,

    /// <summary>A quarter superellipse (a squircle), which meets the straight edges without a visible kink.</summary>
    Continuous = 1,
}
