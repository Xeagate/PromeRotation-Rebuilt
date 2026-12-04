using System;

namespace Glasswork.Surfaces;

/// <summary>The navigation keys a host latched for a frame; several may arrive together.</summary>
[Flags]
public enum NavKeys
{
    /// <summary>No key went down.</summary>
    None = 0,

    /// <summary>Move focus to the next focusable node (Tab).</summary>
    Next = 1,

    /// <summary>Move focus to the previous focusable node (Shift and Tab).</summary>
    Previous = 2,

    /// <summary>The up arrow; acts as <see cref="Previous"/>.</summary>
    Up = 4,

    /// <summary>The down arrow; acts as <see cref="Next"/>.</summary>
    Down = 8,

    /// <summary>The left arrow; acts as <see cref="Previous"/>.</summary>
    Left = 16,

    /// <summary>The right arrow; acts as <see cref="Next"/>.</summary>
    Right = 32,

    /// <summary>Click the focused node (Enter, Space).</summary>
    Activate = 64,

    /// <summary>Clear focus, or ask the host to go back when nothing was focused (Escape).</summary>
    Back = 128,

    /// <summary>Move the focused item up its list (Alt and the up arrow): a reorderable list's focused row moves up one place, keeping focus; focus itself does not move.</summary>
    MoveUp = 256,

    /// <summary>Move the focused item down its list (Alt and the down arrow), as <see cref="MoveUp"/> does the other way.</summary>
    MoveDown = 512,
}
