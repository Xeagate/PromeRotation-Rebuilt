using System;

namespace Glasswork.Surfaces;

/// <summary>How a node enters when first declared and leaves when no longer declared. The flags combine, so a panel may fade while it slides; <see cref="TransitionMath"/> turns a kind and a progress into an opacity, an offset and a scale.</summary>
[Flags]
public enum TransitionKind
{
    /// <summary>Appears and disappears at once.</summary>
    None = 0,

    /// <summary>Opacity runs from 0 to 1 on entry and back down on exit.</summary>
    Fade = 1,

    /// <summary>Grows from <see cref="TransitionMath.ScaleFrom"/> to full size on entry and shrinks back on exit.</summary>
    Scale = 2,

    /// <summary>Enters rising from below its resting place and exits sinking back down.</summary>
    SlideUp = 4,

    /// <summary>Enters descending from above its resting place and exits rising back up.</summary>
    SlideDown = 8,

    /// <summary>Enters from the leading edge, moving toward the trailing side, and exits the way it came.</summary>
    SlideLeading = 16,

    /// <summary>Enters from the trailing edge, moving toward the leading side, and exits the way it came.</summary>
    SlideTrailing = 32,
}
