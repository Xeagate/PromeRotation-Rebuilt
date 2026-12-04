namespace Glasswork;

/// <summary>The motion vocabulary every component shares: spring durations in seconds and press scales, so controls across a plugin move in step.</summary>
public static class Motion
{
    /// <summary>The spring duration of a control being pressed.</summary>
    public const float PressIn = 0.07f;

    /// <summary>The spring duration of a control springing back when released.</summary>
    public const float Release = 0.16f;

    /// <summary>The spring duration of a hover lift and of its return.</summary>
    public const float HoverLift = 0.12f;

    /// <summary>The spring duration of a page or panel settling into place.</summary>
    public const float PageSettle = 0.18f;

    /// <summary>The spring duration of a sheet sliding in or out.</summary>
    public const float Sheet = 0.22f;

    /// <summary>The spring duration of an element appearing.</summary>
    public const float Appear = 0.14f;

    /// <summary>The scale a pressed control shrinks to.</summary>
    public const float PressScaleControl = 0.93f;

    /// <summary>The scale a pressed card shrinks to.</summary>
    public const float PressScaleCard = 0.98f;

    /// <summary>The distance under which a spring counts as resting and snaps onto its target; motion never tests floating-point equality.</summary>
    public const float RestDistance = 0.001f;
}
